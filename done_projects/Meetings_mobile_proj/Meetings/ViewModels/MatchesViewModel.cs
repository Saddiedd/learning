using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.ViewModels
{
    public class MatchesViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;

        private ObservableCollection<UserMatch> _matches;
        public ObservableCollection<UserMatch> Matches
        {
            get => _matches;
            set => SetProperty(ref _matches, value);
        }

        public ICommand OpenChatCommand { get; }
        public ICommand ViewProfileCommand { get; }
        public ICommand RefreshCommand { get; }

        public MatchesViewModel(IDatabaseService databaseService, IAuthService authService)
        {
            _databaseService = databaseService;
            _authService = authService;

            Matches = new ObservableCollection<UserMatch>();

            OpenChatCommand = CreateAsyncCommand<int>(OpenChatAsync);
            ViewProfileCommand = CreateAsyncCommand<int>(ViewProfileAsync);
            RefreshCommand = CreateAsyncCommand(LoadMatchesAsync);
        }

        public async Task LoadMatchesAsync()
        {
            try
            {
                IsBusy = true;
                int currentUserId = _authService.GetCurrentUserId();

                Debug.WriteLine($"🔍 Загрузка матчей для пользователя {currentUserId}");

                // 1. Получаем ВСЕ лайки из базы данных
                var allLikes = await _databaseService.GetAllLikesAsync();
                Debug.WriteLine($"✅ Всего лайков в базе: {allLikes.Count}");

                // 2. Создаем словарь для быстрого поиска взаимных лайков
                var mutualMatches = new Dictionary<int, LikePair>();

                // 3. Ищем пары взаимных лайков
                foreach (var like1 in allLikes)
                {
                    // Ищем взаимный лайк
                    var like2 = allLikes.FirstOrDefault(l =>
                        l.FromUserID == like1.ToUserID &&
                        l.ToUserID == like1.FromUserID);

                    if (like2 != null)
                    {
                        // Нашли пару взаимных лайков
                        int user1Id = Math.Min(like1.FromUserID, like2.FromUserID);
                        int user2Id = Math.Max(like1.FromUserID, like2.FromUserID);
                        int pairKey = user1Id * 10000 + user2Id; // Уникальный ключ для пары

                        if (!mutualMatches.ContainsKey(pairKey))
                        {
                            mutualMatches[pairKey] = new LikePair
                            {
                                Like1 = like1,
                                Like2 = like2
                            };
                        }
                    }
                }

                Debug.WriteLine($"✅ Найдено {mutualMatches.Count} пар взаимных лайков");

                // 4. Фильтруем только те, где участвует текущий пользователь
                Matches.Clear();
                var processedUserIds = new HashSet<int>();

                foreach (var pair in mutualMatches.Values)
                {
                    // Определяем, кто из пары не является текущим пользователем
                    int otherUserId = pair.Like1.FromUserID == currentUserId ?
                        pair.Like1.ToUserID :
                        (pair.Like2.FromUserID == currentUserId ?
                            pair.Like2.ToUserID : -1);

                    if (otherUserId == -1 || otherUserId == currentUserId)
                        continue; // Это не наш матч

                    // Проверяем, не обрабатывали ли уже этого пользователя
                    if (processedUserIds.Contains(otherUserId))
                    {
                        Debug.WriteLine($"⚠️ Пользователь {otherUserId} уже в списке, пропускаем");
                        continue;
                    }

                    // Проверяем дизлайки
                    bool hasDislike = await _databaseService.HasDislikeAsync(currentUserId, otherUserId);
                    bool hasTheirDislike = await _databaseService.HasDislikeAsync(otherUserId, currentUserId);

                    if (hasDislike || hasTheirDislike)
                    {
                        Debug.WriteLine($"⚠️ Пропускаем пользователя {otherUserId} из-за дизлайка");
                        continue;
                    }

                    // Получаем информацию о пользователе
                    var user = await _databaseService.GetUserByIdAsync(otherUserId);
                    if (user == null || user.IsBlocked)
                    {
                        Debug.WriteLine($"⚠️ Пользователь {otherUserId} не найден или заблокирован");
                        continue;
                    }

                    // Получаем профиль
                    var userProfile = await _databaseService.GetUserProfileAsync(otherUserId);

                    // Создаем объект для отображения
                    var userMatch = new UserMatch
                    {
                        User = user,
                        Age = user?.Age ?? 0,
                        Gender = user?.Gender ?? "Не указано",
                        ProfilePhotoPath = userProfile?.PhotoPath,
                        MatchDate = pair.Like1.LikedAt > pair.Like2.LikedAt ?
                            pair.Like1.LikedAt : pair.Like2.LikedAt
                    };

                    Matches.Add(userMatch);
                    processedUserIds.Add(otherUserId);

                    Debug.WriteLine($"✅ Добавлен матч: {user.Name} (ID: {user.ID})");

                    // Обновляем флаг IsMatch если он не установлен
                    if (!pair.Like1.IsMatch || !pair.Like2.IsMatch)
                    {
                        pair.Like1.IsMatch = true;
                        pair.Like2.IsMatch = true;

                        await _databaseService.UpdateLikeAsync(pair.Like1);
                        await _databaseService.UpdateLikeAsync(pair.Like2);

                        Debug.WriteLine($"✅ Флаги IsMatch обновлены для пары {currentUserId}-{otherUserId}");
                    }
                }

                Debug.WriteLine($"✅ Итого матчей: {Matches.Count}");

                // Сортируем по дате матча (новые сначала)
                var sortedMatches = Matches.OrderByDescending(m => m.MatchDate).ToList();
                Matches.Clear();
                foreach (var match in sortedMatches)
                {
                    Matches.Add(match);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка загрузки матчей: {ex.Message}\n{ex.StackTrace}");
                await Shell.Current.DisplayAlert("Ошибка", $"Не удалось загрузить матчи: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task OpenChatAsync(int userId)
        {
            try
            {
                Debug.WriteLine($"💬 Открытие чата с пользователем ID: {userId}");
                await Shell.Current.GoToAsync($"chat?userId={userId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка открытия чата: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", $"Не удалось открыть чат: {ex.Message}", "OK");
            }
        }

        private async Task ViewProfileAsync(int userId)
        {
            try
            {
                Debug.WriteLine($"👤 Открытие профиля пользователя ID: {userId}");
                await Shell.Current.GoToAsync($"userprofile?userId={userId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка открытия профиля: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", $"Не удалось открыть профиль: {ex.Message}", "OK");
            }
        }

        // Метод для удаления пользователя из списка матчей
        public void RemoveMatch(int userId)
        {
            var matchToRemove = Matches.FirstOrDefault(m => m.User.ID == userId);
            if (matchToRemove != null)
            {
                Matches.Remove(matchToRemove);
                Debug.WriteLine($"🗑️ Пользователь ID: {userId} удален из матчей");
            }
        }

        // Вспомогательные классы
        private class LikePair
        {
            public Like Like1 { get; set; }
            public Like Like2 { get; set; }
        }
    }

    // Класс для отображения матча с дополнительной информацией
    public class UserMatch
    {
        public User User { get; set; }
        public int Age { get; set; }
        public string Gender { get; set; }
        public string ProfilePhotoPath { get; set; }
        public DateTime MatchDate { get; set; }

        // Свойства для удобства привязки
        public int ID => User?.ID ?? 0;
        public string Name => User?.Name ?? "Неизвестно";
    }
}