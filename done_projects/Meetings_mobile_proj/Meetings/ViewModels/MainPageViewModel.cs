using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.ViewModels
{
    public class MainPageViewModel : BaseViewModel
    {
        private readonly IRecommendationService _recommendationService;
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;


        private ObservableCollection<User> _users;
        public ObservableCollection<User> Users
        {
            get => _users;
            set => SetProperty(ref _users, value);
        }

        private bool _isNoMoreCards = false;
        public bool IsNoMoreCards
        {
            get => _isNoMoreCards;
            set => SetProperty(ref _isNoMoreCards, value);
        }

        public ICommand LikeCommand { get; }
        public ICommand DislikeCommand { get; }
        public ICommand ViewProfileCommand { get; }
        public ICommand CardChangedCommand { get; }

        public MainPageViewModel(
            IRecommendationService recommendationService,
            IDatabaseService databaseService,
            IAuthService authService)
        {
            _recommendationService = recommendationService;
            _databaseService = databaseService;
            _authService = authService;


            Users = new ObservableCollection<User>();

            LikeCommand = CreateAsyncCommand<int>(LikeUserAsync);
            DislikeCommand = CreateAsyncCommand<int>(DislikeUserAsync);
            ViewProfileCommand = CreateAsyncCommand<int>(ViewProfileAsync);
            CardChangedCommand = CreateCommand(OnCardChanged);


            Debug.WriteLine("✅ MainPageViewModel: создана");
        }

        // ✅ Загрузка рекомендаций при открытии
        public async Task LoadRecommendationsAsync()
        {
            try
            {
                Debug.WriteLine("📋 LoadRecommendationsAsync: начало");
                IsBusy = true;

                int userId = _authService.GetCurrentUserId();
                var recommendations = await _recommendationService.GetRecommendationsAsync(userId);

                Debug.WriteLine($"📋 Получено рекомендаций: {recommendations.Count}");

                Users.Clear();
                foreach (var user in recommendations)
                {
                    var userProfile = await _databaseService.GetUserProfileAsync(user.ID);
                    user.PhotoPath = userProfile.PhotoPath;
                    Users.Add(user);
                }

                IsNoMoreCards = Users.Count == 0;
                IsBusy = false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ LoadRecommendationsAsync ошибка: {ex.Message}");
                IsBusy = false;
            }
        }

        // ✅ Лайк пользователя
        private async Task LikeUserAsync(int userId)
        {
            IsBusy = true;
            try
            {
                int currentUserId = _authService.GetCurrentUserId();
                var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);
                var viewedUser = await _databaseService.GetUserByIdAsync(userId);

                if (currentUser == null || viewedUser == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не найден", "OK");
                    return;
                }

                // Проверяем, не поставили ли мы уже лайк
                var existingLike = await _databaseService.GetLikeAsync(currentUserId, userId);
                if (existingLike != null)
                {
                    await Shell.Current.DisplayAlert("Информация", "Вы уже поставили лайк этому пользователю", "OK");
                    return;
                }

                // 1. Добавляем лайк в БД
                var like = new Like
                {
                    FromUserID = currentUserId,
                    ToUserID = userId,
                    LikedAt = DateTime.Now
                };

                await _databaseService.AddLikeAsync(like);
                Debug.WriteLine($"✅ Лайк добавлен: {currentUserId} → {userId}");

                // 2. Отправляем сообщение в чат о лайке
                await SendLikeMessageAsync(currentUser, viewedUser);

                // 3. Проверяем на взаимный лайк и создаем матч если нужно
                await CheckAndCreateMatchAsync(currentUser, viewedUser, like);

                // Удаляем карточку из списка
                var userToRemove = Users.FirstOrDefault(u => u.ID == userId);
                if (userToRemove != null)
                {
                    Users.Remove(userToRemove);
                }

                IsNoMoreCards = Users.Count == 0;

                await Shell.Current.DisplayAlert("Успех", "Вам понравился профиль!", "OK");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка LikeUserAsync: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SendLikeMessageAsync(User fromUser, User toUser)
        {
            try
            {
                var message = new Message
                {
                    FromUserID = fromUser.ID,
                    ToUserID = toUser.ID,
                    MessageText = $"❤️ {fromUser.Name} поставил(а) вам лайк!",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                await _databaseService.AddMessageAsync(message);
                Debug.WriteLine($"✅ Сообщение о лайке отправлено: {fromUser.Name} → {toUser.Name}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка отправки сообщения о лайке: {ex.Message}");
            }
        }

        private async Task CheckAndCreateMatchAsync(User currentUser, User viewedUser, Like myLike)
        {
            try
            {
                // Проверяем, есть ли лайк от просматриваемого пользователя к нам
                var theirLike = await _databaseService.GetLikeAsync(viewedUser.ID, currentUser.ID);

                if (theirLike != null)
                {
                    // ВЗАИМНЫЙ ЛАЙК - создаем матч!
                    myLike.IsMatch = true;
                    theirLike.IsMatch = true;

                    await _databaseService.UpdateLikeAsync(myLike);
                    await _databaseService.UpdateLikeAsync(theirLike);

                    Debug.WriteLine($"🎉 Создан матч между {currentUser.Name} и {viewedUser.Name}");

                    // Отправляем сообщения о матче
                    await SendMatchMessagesAsync(currentUser, viewedUser);
                }
                else
                {
                    Debug.WriteLine($"ℹ️ Лайк не взаимный. Ждем ответа от {viewedUser.Name}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка проверки матча: {ex.Message}");
            }
        }

        private async Task SendMatchMessagesAsync(User user1, User user2)
        {
            try
            {
                // Сообщение для первого пользователя
                var message1 = new Message
                {
                    FromUserID = user2.ID,
                    ToUserID = user1.ID,
                    MessageText = $"🎉 У вас взаимная симпатия с {user2.Name}! Теперь вы можете общаться.",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                // Сообщение для второго пользователя
                var message2 = new Message
                {
                    FromUserID = user1.ID,
                    ToUserID = user2.ID,
                    MessageText = $"🎉 У вас взаимная симпатия с {user1.Name}! Теперь вы можете общаться.",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                await _databaseService.AddMessageAsync(message1);
                await _databaseService.AddMessageAsync(message2);

                Debug.WriteLine($"✅ Сообщения о матче отправлены обоим пользователям");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка отправки сообщений о матче: {ex.Message}");
            }
        }

        // ✅ Дизлайк пользователя
        private async Task DislikeUserAsync(int userId)
        {
            try
            {
                Debug.WriteLine($"👎 DislikeUserAsync: userId={userId}");

                int currentUserId = _authService.GetCurrentUserId();

                // Сохраняем дизлайк в БД
                var dislike = new Dislike
                {
                    FromUserID = currentUserId,
                    ToUserID = userId,
                    DislikedAt = DateTime.Now
                };
                await _databaseService.AddDislikeAsync(dislike);

                // Удаляем карточку из списка
                var userToRemove = Users.FirstOrDefault(u => u.ID == userId);
                if (userToRemove != null)
                {
                    Users.Remove(userToRemove);
                }

                IsNoMoreCards = Users.Count == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ DislikeUserAsync ошибка: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        // ✅ Просмотр полного профиля
        private async Task ViewProfileAsync(int userId)
        {
            try
            {
                Debug.WriteLine($"👁️ ViewProfileAsync: userId={userId}");
                // ВАЖНО: имя маршрута + параметр userId
                string currentRoute = Shell.Current.CurrentState.Location.OriginalString;
                Debug.WriteLine($"📍 Текущий маршрут: {currentRoute}");
                await Shell.Current.GoToAsync($"userprofile?userId={userId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ ViewProfileAsync ошибка: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        // ✅ Смена карточки (для отслеживания текущей)
        private void OnCardChanged()
        {
            Debug.WriteLine("📋 OnCardChanged");
        }
    }

}
