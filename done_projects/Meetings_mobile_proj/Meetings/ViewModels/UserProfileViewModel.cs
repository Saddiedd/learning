// ============================================
// 📁 ViewModels/UserProfileViewModel.cs
// ============================================
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;
using Meetings.Views;
namespace Meetings.ViewModels
{
    public class UserProfileViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;
       

        private User _currentUser;
        public User CurrentUser
        {
            get => _currentUser;
            set => SetProperty(ref _currentUser, value);
        }

        private UserProfile _userProfile;
        public UserProfile UserProfile
        {
            get => _userProfile;
            set => SetProperty(ref _userProfile, value);
        }

        private ObservableCollection<string> _interestsList;
        public ObservableCollection<string> InterestsList
        {
            get => _interestsList;
            set => SetProperty(ref _interestsList, value);
        }

        public ICommand LikeCommand { get; }
        public ICommand DislikeCommand { get; }
        public ICommand ChatCommand { get; }
        public ICommand ComplainCommand { get; }

        private int _viewedUserId;

        public UserProfileViewModel(IDatabaseService databaseService, IAuthService authService)
        {
            _databaseService = databaseService;
            _authService = authService;
            InterestsList = new();

            LikeCommand = CreateAsyncCommand(LikeAsync);
            DislikeCommand = CreateAsyncCommand(DislikeAsync);
            ChatCommand = CreateAsyncCommand(ChatAsync);
            ComplainCommand = CreateAsyncCommand(ComplainAsync);
        }

        public async Task LoadProfileAsync(int userId)
        {
            IsBusy = true;
            try
            {
                _viewedUserId = userId;
                CurrentUser = await _databaseService.GetUserByIdAsync(userId);
                UserProfile = await _databaseService.GetUserProfileAsync(userId);

                InterestsList.Clear();
                if (!string.IsNullOrEmpty(UserProfile?.Interests))
                {
                    var interests = UserProfile.Interests.Split(',').ToList();
                    foreach (var interest in interests)
                    {
                        InterestsList.Add(interest.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки профиля: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LikeAsync()
        {
            IsBusy = true;
            try
            {
                int currentUserId = _authService.GetCurrentUserId();
                var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);
                var viewedUser = await _databaseService.GetUserByIdAsync(_viewedUserId);

                if (currentUser == null || viewedUser == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не найден", "OK");
                    return;
                }

                // Проверяем, не поставили ли мы уже лайк
                var existingLike = await _databaseService.GetLikeAsync(currentUserId, _viewedUserId);
                if (existingLike != null)
                {
                    await Shell.Current.DisplayAlert("Информация", "Вы уже поставили лайк этому пользователю", "OK");
                    return;
                }

                // 1. Добавляем лайк в БД
                var like = new Like
                {
                    FromUserID = currentUserId,
                    ToUserID = _viewedUserId,
                    LikedAt = DateTime.Now
                };

                await _databaseService.AddLikeAsync(like);
                Debug.WriteLine($"✅ Лайк добавлен: {currentUserId} → {_viewedUserId}");

                // 2. Отправляем сообщение в чат о лайке
                await SendLikeMessageAsync(currentUser, viewedUser);

                // 3. Проверяем на взаимный лайк и создаем матч если нужно
                await CheckAndCreateMatchAsync(currentUser, viewedUser, like);

                await Shell.Current.DisplayAlert("Успех", "Вам понравился профиль!", "OK");
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка LikeAsync: {ex.Message}");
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
                // Не показываем ошибку пользователю - сообщение второстепенно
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

                    // Обновляем оба лайка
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

        private async Task SendLikeMessageAsync(User currentUser)
        {
            try
            {
                var message = new Message
                {
                    FromUserID = currentUser.ID,
                    ToUserID = _viewedUserId,
                    MessageText = $"❤️ {currentUser.Name} поставил(а) вам лайк!",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                await _databaseService.AddMessageAsync(message);

                Debug.WriteLine($"✅ Сообщение о лайке отправлено пользователю {_viewedUserId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка отправки сообщения о лайке: {ex.Message}");
            }
        }

        private async Task CheckForMatchAsync()
        {
            try
            {
                int currentUserId = _authService.GetCurrentUserId();

                // Проверяем, есть ли взаимный лайк
                var theirLike = await _databaseService.GetLikeAsync(_viewedUserId, currentUserId);
                var myLike = await _databaseService.GetLikeAsync(currentUserId, _viewedUserId);

                if (theirLike != null && myLike != null)
                {
                    // Создаем матч
                    theirLike.IsMatch = true;
                    myLike.IsMatch = true;

                    await _databaseService.UpdateLikeAsync(theirLike);
                    await _databaseService.UpdateLikeAsync(myLike);

                    // Отправляем сообщение о матче
                    await SendMatchMessageAsync();

                    Debug.WriteLine($"✅ Создан матч между {currentUserId} и {_viewedUserId}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка проверки матча: {ex.Message}");
            }
        }

        private async Task SendMatchMessageAsync()
        {
            try
            {
                int currentUserId = _authService.GetCurrentUserId();
                var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);
                var viewedUser = await _databaseService.GetUserByIdAsync(_viewedUserId);

                // Сообщение для текущего пользователя
                var messageToCurrentUser = new Message
                {
                    FromUserID = viewedUser.ID,
                    ToUserID = currentUserId,
                    MessageText = $"🎉 У вас взаимная симпатия с {viewedUser.Name}! Теперь вы можете общаться.",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                // Сообщение для просматриваемого пользователя
                var messageToViewedUser = new Message
                {
                    FromUserID = currentUserId,
                    ToUserID = _viewedUserId,
                    MessageText = $"🎉 У вас взаимная симпатия с {currentUser.Name}! Теперь вы можете общаться.",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                await _databaseService.AddMessageAsync(messageToCurrentUser);
                await _databaseService.AddMessageAsync(messageToViewedUser);

                Debug.WriteLine($"✅ Сообщения о матче отправлены");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка отправки сообщения о матче: {ex.Message}");
            }
        }

        private async Task DislikeAsync()
        {
            IsBusy = true;
            try
            {
                int currentUserId = _authService.GetCurrentUserId();

                // Проверяем, есть ли уже взаимный лайк (матч)
                var mutualLike = await _databaseService.GetLikeAsync(currentUserId, _viewedUserId);
                var theirLike = await _databaseService.GetLikeAsync(_viewedUserId, currentUserId);

                bool wasMatch = mutualLike != null && theirLike != null && mutualLike.IsMatch;

                // Добавляем дизлайк
                var dislike = new Dislike
                {
                    FromUserID = currentUserId,
                    ToUserID = _viewedUserId
                };
                await _databaseService.AddDislikeAsync(dislike);

                // Если был матч, удаляем из списка матчей
                if (wasMatch)
                {
                    // Находим страницу матчей и обновляем ее
                    await RemoveUserFromMatches(_viewedUserId);
                }

                await Shell.Current.DisplayAlert("Информация", "Профиль отклонен", "OK");
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RemoveUserFromMatches(int userId)
        {
            try
            {
                // Получаем все страницы в навигации
                var pages = Shell.Current.Navigation.NavigationStack;

                foreach (var page in pages)
                {
                    if (page is MatchesPage matchesPage && matchesPage.BindingContext is MatchesViewModel matchesVm)
                    {
                        matchesVm.RemoveMatch(userId);
                        break;
                    }
                }

            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка удаления из матчей: {ex.Message}");
            }
        }

        private async Task ChatAsync()
        {
            try
            {
                int currentUserId = _authService.GetCurrentUserId();
                var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);
                var viewedUser = await _databaseService.GetUserByIdAsync(_viewedUserId);

                // Пропускаем авто-лайк для модераторов
                if (currentUser?.Role != "Moderator" && viewedUser?.Role != "Moderator")
                {
                    // Автоматический лайк при начале чата
                    var existingLike = await _databaseService.GetLikeAsync(currentUserId, _viewedUserId);
                    if (existingLike == null)
                    {
                        var autoLike = new Like
                        {
                            FromUserID = currentUserId,
                            ToUserID = _viewedUserId
                        };
                        await _databaseService.AddLikeAsync(autoLike);
                        Debug.WriteLine($"✅ Автоматический лайк установлен при начале чата");
                    }
                }
                Debug.WriteLine("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAa");
                await Shell.Current.GoToAsync($"chat?userId={_viewedUserId}");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
            }
        }


        private async Task ComplainAsync()
        {
            try
            {
                string reason = await Shell.Current.DisplayPromptAsync(
                    "Пожаловаться",
                    "Причина жалобы:",
                    accept: "Отправить",
                    cancel: "Отмена"
                );

                if (string.IsNullOrWhiteSpace(reason))
                    return;

                int currentUserId = _authService.GetCurrentUserId();
                var complaint = new Complaint
                {
                    ComplaintFromUserID = currentUserId,
                    ComplaintAboutUserID = _viewedUserId,
                    Reason = reason,
                    Status = "Open",
                    CreatedAt = DateTime.Now
                };

                await _databaseService.AddComplaintAsync(currentUserId, _viewedUserId, reason);
                await Shell.Current.DisplayAlert("Спасибо", "Жалоба отправлена модератору", "OK");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
            }
        }
    }
}
