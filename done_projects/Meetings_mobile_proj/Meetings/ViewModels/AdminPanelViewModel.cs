// ============================================
// 📁 ViewModels/AdminPanelViewModel.cs
// ============================================
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;

namespace Meetings.ViewModels
{
    public class AdminPanelViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;

        // Вкладки
        private string _selectedTab = "Moderators"; // Moderators, Database
        public string SelectedTab
        {
            get => _selectedTab;
            set => SetProperty(ref _selectedTab, value);
        }

        // Модераторы
        private ObservableCollection<User> _moderators;
        public ObservableCollection<User> Moderators
        {
            get => _moderators;
            set => SetProperty(ref _moderators, value);
        }

        // Все пользователи (для назначения модератором)
        private ObservableCollection<User> _allUsers;
        public ObservableCollection<User> AllUsers
        {
            get => _allUsers;
            set => SetProperty(ref _allUsers, value);
        }

        private ObservableCollection<User> _regularUsers;
        public ObservableCollection<User> RegularUsers
        {
            get => _regularUsers;
            set => SetProperty(ref _regularUsers, value);
        }

        private string _databaseInfo = "";
        public string DatabaseInfo
        {
            get => _databaseInfo;
            set => SetProperty(ref _databaseInfo, value);
        }
        public ICommand TabModeratorsCommand { get; }
        public ICommand TabDatabaseCommand { get; }
        public ICommand MakeModeratorCommand { get; }
        public ICommand RemoveModeratorCommand { get; }
        public ICommand ViewDatabaseInfoCommand { get; }
        public ICommand BackupDatabaseCommand { get; }
        public ICommand RestoreDatabaseCommand { get; }
        public ICommand ClearDatabaseCommand { get; }

        public AdminPanelViewModel(IDatabaseService databaseService, IAuthService authService)
        {
            _databaseService = databaseService;
            _authService = authService;

            Moderators = new ObservableCollection<User>();
            AllUsers = new ObservableCollection<User>();
            RegularUsers = new ObservableCollection<User>();
            TabModeratorsCommand = new Command(() => SelectedTab = "Moderators");
            TabDatabaseCommand = new Command(() => SelectedTab = "Database");
            MakeModeratorCommand = CreateAsyncCommand<int>(async userId => await MakeModeratorAsync(userId));
            RemoveModeratorCommand = CreateAsyncCommand<int>(async userId => await RemoveModeratorAsync(userId));
            ViewDatabaseInfoCommand = CreateAsyncCommand(async () => await ViewDatabaseInfoAsync());
            BackupDatabaseCommand = CreateAsyncCommand(async () => await BackupDatabaseAsync());
            ClearDatabaseCommand = CreateAsyncCommand(async () => await ClearDatabaseAsync());

            LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            IsBusy = true;
            try
            {
                await LoadModerators();
                await LoadAllUsers();
                await LoadRegularUsers();

                await UpdateDatabaseInfo();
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

        private async Task ViewDatabaseInfoAsync()
        {
            try
            {
                var info = await _databaseService.GetDatabaseInfoAsync();
                await Shell.Current.DisplayAlert("Информация о БД", info, "OK");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }
        private async Task LoadModerators()
        {
            try
            {
                Moderators.Clear();
                var users = await _databaseService.GetUsersAsync();
                var moderators = users.Where(u => u.Role == "Moderator").ToList();

                foreach (var mod in moderators)
                {
                    Moderators.Add(mod);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки модераторов: {ex.Message}", "OK");
            }
        }

        private async Task LoadAllUsers()
        {
            try
            {
                AllUsers.Clear();
                var users = await _databaseService.GetUsersAsync();
                foreach (var user in users)
                {
                    AllUsers.Add(user);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки всех пользователей: {ex.Message}", "OK");
            }
        }

        private async Task LoadRegularUsers()
        {
            try
            {
                RegularUsers.Clear();
                var users = await _databaseService.GetUsersAsync();
                foreach (var user in users.Where(u => u.Role == "User"))
                {
                    RegularUsers.Add(user);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки обычных пользователей: {ex.Message}", "OK");
            }
        }

        private async Task UpdateDatabaseInfo()
        {
            try
            {
                var users = await _databaseService.GetUsersAsync();
                var totalUsers = users.Count;
                var moderatorsCount = users.Count(u => u.Role == "Moderator");
                var adminsCount = users.Count(u => u.Role == "Admin");
                var blockedCount = users.Count(u => u.IsBlocked);

                DatabaseInfo = $"👥 Всего пользователей: {totalUsers}\n" +
                              $"👨‍💼 Модераторов: {moderatorsCount}\n" +
                              $"👑 Администраторов: {adminsCount}\n" +
                              $"🚫 Заблокированных: {blockedCount}\n" +
                              $"📅 Обновлено: {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                DatabaseInfo = $"Ошибка загрузки информации: {ex.Message}";
            }
        }

        private async Task MakeModeratorAsync(int userId)
        {
            try
            {
                // Находим пользователя
                var user = AllUsers.FirstOrDefault(u => u.ID == userId);
                if (user == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не найден", "OK");
                    return;
                }

                // Проверяем, не является ли уже модератором
                if (user.Role == "Moderator")
                {
                    await Shell.Current.DisplayAlert("Информация", "Пользователь уже является модератором", "OK");
                    return;
                }

                bool confirm = await Shell.Current.DisplayAlert(
                    "Назначить модератором",
                    $"Назначить пользователя {user.Name} ({user.Email}) модератором?",
                    "Да",
                    "Нет");

                if (!confirm) return;

                // Изменяем роль на "Moderator"
                user.Role = "Moderator";
                await _databaseService.UpdateUserAsync(user);

                await Shell.Current.DisplayAlert("Успех", "Пользователь назначен модератором", "OK");

                // Обновляем данные
                await LoadModerators();
                await LoadAllUsers();
                await LoadRegularUsers();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async Task RemoveModeratorAsync(int userId)
        {
            try
            {
                // Находим модератора
                var moderator = Moderators.FirstOrDefault(m => m.ID == userId);
                if (moderator == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Модератор не найден", "OK");
                    return;
                }

                // Нельзя снять с должности самого себя
                if (moderator.ID == _authService.GetCurrentUserId())
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Нельзя снять с должности самого себя", "OK");
                    return;
                }

                bool confirm = await Shell.Current.DisplayAlert(
                    "Снять с должности",
                    $"Снять пользователя {moderator.Name} ({moderator.Email}) с должности модератора?",
                    "Да",
                    "Нет");

                if (!confirm) return;

                // Изменяем роль на "User"
                moderator.Role = "User";
                await _databaseService.UpdateUserAsync(moderator);

                await Shell.Current.DisplayAlert("Успех", "Модератор снят с должности", "OK");

                // Обновляем данные
                await LoadModerators();
                await LoadAllUsers();
                await LoadRegularUsers();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async Task ClearDatabaseAsync()
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Подтверждение",
                "Вы уверены? ВСЕ данные будут удалены безвозвратно!",
                "Да, удалить всё",
                "Нет");

            if (!confirm) return;

            // Двойное подтверждение для опасной операции
            bool confirm2 = await Shell.Current.DisplayAlert(
                "Окончательное подтверждение",
                "Это действие НЕЛЬЗЯ отменить! Все пользователи, сообщения, лайки будут удалены.",
                "ДА, Я ПОНИМАЮ",
                "Отмена");

            if (!confirm2) return;

            try
            {
                DatabaseInfo = "База данных очищена! " + DateTime.Now.ToString("HH:mm:ss");

                await Shell.Current.DisplayAlert("Успех",
                    "База данных очищена (тестовый режим)",
                    "OK");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async Task BackupDatabaseAsync()
        {
            try
            {
                IsBusy = true;

                await Task.Delay(1000);

                DatabaseInfo = $"Резервная копия создана! {DateTime.Now:HH:mm:ss}";
                await _databaseService.BackupDatabaseAsync(Path.Combine(FileSystem.AppDataDirectory, "database.db3"));

                await Shell.Current.DisplayAlert("Успех",
                    "Резервная копия создана",
                    "OK");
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
    }
}
