// ============================================
// 📁 ViewModels/ModeratorPanelViewModel.cs
// ============================================
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;

namespace Meetings.ViewModels
{
    public class ModeratorPanelViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;

        // ===== ВКЛАДКИ =====
        private int _selectedTab = 0; // 0 = Заявки, 1 = Жалобы, 2 = Пользователи
        public int SelectedTab
        {
            get => _selectedTab;
            set => SetProperty(ref _selectedTab, value);
        }

        // ===== ДАННЫЕ =====
        private ObservableCollection<ProfileChangeRequest> _pendingRequests;
        public ObservableCollection<ProfileChangeRequest> PendingRequests
        {
            get => _pendingRequests;
            set => SetProperty(ref _pendingRequests, value);
        }

        private ObservableCollection<ProfileChangeRequestWithUser> _pendingRequestsWithUser;
        public ObservableCollection<ProfileChangeRequestWithUser> PendingRequestsWithUser
        {
            get => _pendingRequestsWithUser;
            set => SetProperty(ref _pendingRequestsWithUser, value);
        }

        private ObservableCollection<Complaint> _openComplaints;
        public ObservableCollection<Complaint> OpenComplaints
        {
            get => _openComplaints;
            set => SetProperty(ref _openComplaints, value);
        }

        private ObservableCollection<User> _allUsers;
        public ObservableCollection<User> AllUsers
        {
            get => _allUsers;
            set => SetProperty(ref _allUsers, value);
        }

        private string _searchEmail;
        public string SearchEmail
        {
            get => _searchEmail;
            set => SetProperty(ref _searchEmail, value);
        }

        private User _searchedUser;
        public User SearchedUser
        {
            get => _searchedUser;
            set => SetProperty(ref _searchedUser, value);
        }

        private bool _isUserFound = false;
        public bool IsUserFound
        {
            get => _isUserFound;
            set => SetProperty(ref _isUserFound, value);
        }



        // ===== КОМАНДЫ =====
        public ICommand TabRequestsCommand { get; }
        public ICommand TabComplaintsCommand { get; }
        public ICommand TabUsersCommand { get; }
        public ICommand ViewUserProfileCommand { get; }
        public ICommand StartChatWithUserCommand { get; }
        public ICommand GiveWarningCommand { get; }
        public ICommand BlockUserCommand { get; }
        public ICommand ResolveComplaintCommand { get; }
        public ICommand SearchUserCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand StartChatWithSearchedUserCommand { get; }

        public ICommand BlockOrUnblockCommand { get; }
        public ICommand UnblockUserCommand { get; }

        public ICommand ApproveRequestCommand { get; }
        public ICommand RejectRequestCommand { get; }
        public ModeratorPanelViewModel(IDatabaseService databaseService, IAuthService authService)
        {
            _databaseService = databaseService;
            _authService = authService;
  
            PendingRequests = new ObservableCollection<ProfileChangeRequest>();
            OpenComplaints = new ObservableCollection<Complaint>();
            PendingRequestsWithUser = new ObservableCollection<ProfileChangeRequestWithUser>();
            AllUsers = new ObservableCollection<User>();

            // Команды переключения вкладок
            TabRequestsCommand = CreateCommand(() => SelectedTab = 0);
            TabComplaintsCommand = CreateCommand(() => SelectedTab = 1);
            TabUsersCommand = CreateCommand(() => SelectedTab = 2);

            // Команды действий
            ViewUserProfileCommand = CreateCommand<int>(async userId => await ViewUserProfileAsync(userId));
            StartChatWithUserCommand = CreateCommand<int>(async userId => await StartChatWithUserAsync(userId));
            GiveWarningCommand = CreateCommand<int>(async userId => await GiveWarningAsync(userId));
            BlockUserCommand = CreateCommand<int>(async userId => await BlockUserAsync(userId));
            UnblockUserCommand = CreateAsyncCommand<int>(async userId => await UnblockUserAsync(userId));
            ResolveComplaintCommand = CreateCommand<int>(async complaintId => await ResolveComplaintAsync(complaintId));
            SearchUserCommand = CreateAsyncCommand(SearchUserByEmailAsync);
            ClearSearchCommand = CreateCommand(ClearSearch);
            StartChatWithSearchedUserCommand = CreateCommand<int>(async userId => await StartChatWithUserAsync(userId));
            BlockOrUnblockCommand = CreateAsyncCommand<int>(async userId => await BlockOrUnblockUserAsync(userId));
            ApproveRequestCommand = CreateAsyncCommand<int>(async requestId => await ApproveRequestAsync(requestId));
            RejectRequestCommand = CreateAsyncCommand<int>(async requestId => await RejectRequestAsync(requestId));
            LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            IsBusy = true;
            try
            {
                await LoadPendingRequests();
                await LoadOpenComplaints();
                await LoadAllUsers();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadPendingRequests()
        {
            try
            {
                var requests = await _databaseService.GetPendingProfileChangeRequestsAsync();

                // Создаем список с информацией о пользователях
                var requestsWithUser = new List<ProfileChangeRequestWithUser>();

                foreach (var request in requests)
                {
                    var user = await _databaseService.GetUserByIdAsync(request.UserID);

                    requestsWithUser.Add(new ProfileChangeRequestWithUser
                    {
                        Request = request,
                        UserEmail = user?.Email ?? "Неизвестно",
                        UserName = user?.Name ?? "Неизвестно"
                    });
                }

                PendingRequestsWithUser.Clear();
                foreach (var item in requestsWithUser)
                {
                    PendingRequestsWithUser.Add(item);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        // Метод одобрения заявки
        private async Task ApproveRequestAsync(int requestId)
        {
            try
            {
                bool confirm = await Shell.Current.DisplayAlert(
                    "Одобрить заявку",
                    "Вы уверены, что хотите одобрить эту заявку на изменение профиля?",
                    "Да",
                    "Нет"
                );

                if (!confirm) return;

                var success = await _databaseService.ApproveProfileChangeRequestAsync(requestId);

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Заявка одобрена", "OK");

                    // Удаляем заявку из списка
                    var requestToRemove = PendingRequestsWithUser
                        .FirstOrDefault(r => r.Request.ID == requestId);
                    if (requestToRemove != null)
                    {
                        PendingRequestsWithUser.Remove(requestToRemove);
                    }
                }
                else
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Не удалось одобрить заявку", "OK");
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        // Метод отклонения заявки
        private async Task RejectRequestAsync(int requestId)
        {
            try
            {
                bool confirm = await Shell.Current.DisplayAlert(
                    "Отклонить заявку",
                    "Вы уверены, что хотите отклонить эту заявку на изменение профиля?",
                    "Да",
                    "Нет"
                );

                if (!confirm) return;

                var success = await _databaseService.RejectProfileChangeRequestAsync(requestId);

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Заявка отклонена", "OK");

                    // Удаляем заявку из списка
                    var requestToRemove = PendingRequestsWithUser
                        .FirstOrDefault(r => r.Request.ID == requestId);
                    if (requestToRemove != null)
                    {
                        PendingRequestsWithUser.Remove(requestToRemove);
                    }
                }
                else
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Не удалось отклонить заявку", "OK");
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }
        private async Task BlockOrUnblockUserAsync(int userId)
        {
            var user = await _databaseService.GetUserByIdAsync(userId);
            if (user == null) return;

            if (user.IsBlocked)
            {
                // Если пользователь заблокирован - предлагаем разблокировать
                await UnblockUserAsync(userId);
            }
            else
            {
                // Если пользователь не заблокирован - предлагаем заблокировать
                await BlockUserAsync(userId);
            }
        }
        private async Task UnblockUserAsync(int userId)
        {
            var user = await _databaseService.GetUserByIdAsync(userId);
            if (user == null) return;

            if (!user.IsBlocked)
            {
                await Shell.Current.DisplayAlert("Информация", "Пользователь не заблокирован", "OK");
                return;
            }

            bool confirm = await Shell.Current.DisplayAlert(
                "Разблокировать пользователя",
                $"Вы уверены, что хотите разблокировать пользователя {user.Name}?",
                "Да",
                "Нет"
            );

            if (!confirm) return;

            try
            {
                var success = await _databaseService.UnblockUserAsync(
                    userId,
                    _authService.GetCurrentUserId()
                );

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Пользователь разблокирован", "OK");

                    // Обновляем данные
                    if (IsUserFound && SearchedUser?.ID == userId)
                    {
                        SearchedUser.IsBlocked = false;
                    }

                    await LoadAllUsers();
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }



        private async Task LoadOpenComplaints()
        {
            var complaints = await _databaseService.GetOpenComplaintsAsync();
            OpenComplaints.Clear();
            foreach (var complaint in complaints)
            {
                OpenComplaints.Add(complaint);
            }
        }

        private async Task LoadAllUsers()
        {
            try
            {
                var users = await _databaseService.GetRegularUsersAsync();
                AllUsers.Clear();
                foreach (var user in users)
                {
                    AllUsers.Add(user);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }
        private async Task ViewUserProfileAsync(int userId)
        {
            // Переход к профилю пользователя
            await Shell.Current.GoToAsync($"userprofile?userId={userId}");
        }

        private async Task StartChatWithUserAsync(int userId)
        {
            var currentUserId = _authService.GetCurrentUserId();

            // Получаем информацию о собеседнике для отображения имени
            var otherUser = await _databaseService.GetUserByIdAsync(userId);
            var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);

            // Проверяем, есть ли уже чат
            var messages = await _databaseService.GetChatMessagesAsync(currentUserId, userId);

            if (messages.Count == 0)
            {
                // Создаем первое сообщение от модератора с упоминанием имени
                var firstMessage = new Message
                {
                    FromUserID = currentUserId,
                    ToUserID = userId,
                    MessageText = $"Здравствуйте! Я {currentUser?.Name ?? "модератор"}. Чем могу помочь?",
                    SentAt = DateTime.Now,
                    IsRead = false
                };

                await _databaseService.AddMessageAsync(firstMessage);
            }

            // Переходим к чату с передачей имени пользователя
            await Shell.Current.GoToAsync($"chat?userId={userId}");
        }

        private async Task SearchUserByEmailAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchEmail))
            {
                await LoadAllUsers();
                return;
            }

            try
            {
                IsBusy = true;

                // Получаем всех пользователей
                var users = await _databaseService.GetAllUsersAsync();

                // Ищем пользователя по email (регистронезависимо)
                var foundUser = users.FirstOrDefault(u =>
                    u.Email != null &&
                    u.Email.Equals(SearchEmail, StringComparison.OrdinalIgnoreCase));

                if (foundUser != null)
                {
                    SearchedUser = foundUser;
                    IsUserFound = true;

                    // Очищаем список всех пользователей, показываем только найденного
                    AllUsers.Clear();

                    await Shell.Current.DisplayAlert(
                        "Найден пользователь",
                        $"ID: {foundUser.ID}\nИмя: {foundUser.Name}\nEmail: {foundUser.Email}\nРоль: {foundUser.Role}",
                        "OK");
                }
                else
                {
                    IsUserFound = false;
                    await Shell.Current.DisplayAlert(
                        "Пользователь не найден",
                        $"Пользователь с email '{SearchEmail}' не найден",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        // Метод для очистки поиска:
        public void ClearSearch()
        {
            SearchEmail = string.Empty;
            SearchedUser = null;
            IsUserFound = false;
            LoadAllUsers();
        }
        private async Task GiveWarningAsync(int userId)
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Выдать предупреждение",
                "Вы уверены, что хотите выдать предупреждение пользователю?",
                "Да",
                "Нет"
            );

            if (!confirm) return;

            string reason = await Shell.Current.DisplayPromptAsync(
                "Причина предупреждения",
                "Укажите причину предупреждения:",
                "OK",
                "Отмена",
                maxLength: 200
            );

            if (string.IsNullOrWhiteSpace(reason)) return;

            try
            {
                var success = await _databaseService.GiveWarningAsync(
                    userId,
                    _authService.GetCurrentUserId(),
                    reason
                );

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Предупреждение выдано", "OK");
                    await LoadAllUsers();
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async Task BlockUserAsync(int userId)
        {
            var user = await _databaseService.GetUserByIdAsync(userId);
            if (user == null) return;

            // Проверяем, не заблокирован ли уже пользователь
            if (user.IsBlocked)
            {
                await Shell.Current.DisplayAlert("Информация", "Пользователь уже заблокирован", "OK");
                return;
            }

            string reason = await Shell.Current.DisplayPromptAsync(
                "Блокировка пользователя",
                "Укажите причину блокировки:",
                "OK",
                "Отмена",
                maxLength: 200
            );

            if (string.IsNullOrWhiteSpace(reason)) return;

            // Выбор срока блокировки
            string[] options = { "1 день", "3 дня", "7 дней", "30 дней", "Бессрочно" };
            string selected = await Shell.Current.DisplayActionSheet(
                "Выберите срок блокировки:",
                "Отмена",
                null,
                options
            );

            if (selected == null || selected == "Отмена") return;

            DateTime? blockedUntil = null;

            switch (selected)
            {
                case "1 день": blockedUntil = DateTime.Now.AddDays(1); break;
                case "3 дня": blockedUntil = DateTime.Now.AddDays(3); break;
                case "7 дней": blockedUntil = DateTime.Now.AddDays(7); break;
                case "30 дней": blockedUntil = DateTime.Now.AddDays(30); break;
                case "Бессрочно": blockedUntil = null; break;
                default: return;
            }

            bool confirm = await Shell.Current.DisplayAlert(
                "Подтверждение",
                $"Заблокировать пользователя {user.Name} до {blockedUntil?.ToString("dd.MM.yyyy") ?? "бессрочно"}?",
                "Да",
                "Нет"
            );

            if (!confirm) return;

            try
            {
                var success = await _databaseService.BlockUserAsync(
                    userId,
                    _authService.GetCurrentUserId(),
                    blockedUntil,
                    reason
                );

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Пользователь заблокирован", "OK");

                    // Обновляем данные для найденного пользователя
                    if (IsUserFound && SearchedUser?.ID == userId)
                    {
                        SearchedUser.IsBlocked = true;
                        
                    }

                    await LoadAllUsers();
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async Task ResolveComplaintAsync(int complaintId)
        {
            var complaint = OpenComplaints.FirstOrDefault(c => c.ID == complaintId);
            if (complaint == null) return;

            string[] actions = { "Выдать предупреждение", "Заблокировать", "Отклонить жалобу" };
            string selected = await Shell.Current.DisplayActionSheet(
                "Выберите действие:",
                "Отмена",
                null,
                actions
            );

            if (selected == null || selected == "Отмена") return;

            try
            {
                string resolution = "";
                string status = "Resolved";

                switch (selected)
                {
                    case "Выдать предупреждение":
                        await GiveWarningAsync(complaint.ComplaintAboutUserID);
                        resolution = "Выдано предупреждение";
                        break;

                    case "Заблокировать":
                        await BlockUserAsync(complaint.ComplaintAboutUserID);
                        resolution = "Пользователь заблокирован";
                        break;

                    case "Отклонить жалобу":
                        resolution = "Жалоба признана необоснованной";
                        status = "Rejected";
                        break;

                    
                }

                var success = await _databaseService.ResolveComplaintAsync(
                    complaintId,
                    _authService.GetCurrentUserId(),
                    resolution,
                    status
                );

                if (success)
                {
                    await Shell.Current.DisplayAlert("Успех", "Жалоба рассмотрена", "OK");
                    var complaintToRemove = OpenComplaints.FirstOrDefault(c => c.ID == complaintId);
                    if (complaintToRemove != null)
                    {
                        OpenComplaints.Remove(complaintToRemove);
                    }
                    await LoadOpenComplaints();
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }
    }
}