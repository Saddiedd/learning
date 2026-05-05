using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.ViewModels
{
    public class ProfileEditViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;
        private readonly IDatabaseService _databaseService;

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

        private string _name = "";
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        // ✅ НОВОЕ: Возраст
        public ObservableCollection<int> Ages { get; }

        private int _selectedAge = 18;
        public int SelectedAge
        {
            get => _selectedAge;
            set => SetProperty(ref _selectedAge, value);
        }

        // ✅ НОВОЕ: Пол
        public ObservableCollection<string> Genders { get; }

        private string _selectedGender = "Мужской";
        public string SelectedGender
        {
            get => _selectedGender;
            set => SetProperty(ref _selectedGender, value);
        }

        private string _bio = "";
        public string Bio
        {
            get => _bio;
            set => SetProperty(ref _bio, value);
        }

        private ObservableCollection<InterestItem> _interests;
        public ObservableCollection<InterestItem> Interests
        {
            get => _interests;
            set => SetProperty(ref _interests, value);
        }

        private string _photoPath = "";
        public string PhotoPath
        {
            get => _photoPath;
            set => SetProperty(ref _photoPath, value);
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }  // ✅ НОВОЕ
        public ICommand PickPhotoCommand { get; }

        public ProfileEditViewModel(IAuthService authService, IDatabaseService databaseService)
        {
            _authService = authService;
            _databaseService = databaseService;
            SaveCommand = CreateAsyncCommand(SaveProfileAsync);
            CancelCommand = CreateAsyncCommand(CancelAsync);  // ✅ НОВОЕ
            PickPhotoCommand = CreateAsyncCommand(PickPhotoAsync);

            // ✅ Инициализируем возрасты
            Ages = new ObservableCollection<int>();
            for (int i = 18; i <= 60; i++)
            {
                Ages.Add(i);
            }

            // ✅ Инициализируем полы
            Genders = new ObservableCollection<string>
            {
                "Мужской",
                "Женский"
            };
        }

        // ✅ НОВОЕ: Метод для перезагрузки профиля
        public async Task ReloadProfileAsync()
        {
            await LoadProfileAsync();
        }

        private async Task LoadProfileAsync()
        {
            try
            {
                Debug.WriteLine("📋 LoadProfileAsync: начало");

                int userId = _authService.GetCurrentUserId();
                CurrentUser = await _databaseService.GetUserByIdAsync(userId);
                UserProfile = await _databaseService.GetUserProfileAsync(userId);

                // ✅ ОЧИЩАЕМ и загружаем данные
                Name = CurrentUser?.Name ?? "";
                SelectedAge = CurrentUser?.Age ?? 18;
                SelectedGender = CurrentUser?.Gender == "Male" ? "Мужской" : "Женский";
                Bio = UserProfile?.Bio ?? "";
                PhotoPath = UserProfile?.PhotoPath ?? "";

                // ✅ Загружаем интересы
                Interests = new ObservableCollection<InterestItem>();
                var selectedInterests = UserProfile?.Interests?.Split(',').ToList() ?? new List<string>();

                foreach (var interest in Meetings.Models.InterestsList.AllInterests)
                {
                    Interests.Add(new InterestItem
                    {
                        Name = interest,
                        IsSelected = selectedInterests.Contains(interest)
                    });
                }

                Debug.WriteLine("✅ LoadProfileAsync: завершена");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ LoadProfileAsync ошибка: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки профиля: {ex.Message}", "OK");
            }
        }

        private async Task SaveProfileAsync()
        {
            IsBusy = true;
            try
            {
                Debug.WriteLine("💾 SaveProfileAsync: начало");

                // ✅ Проверяем что пользователь вообще существует
                if (CurrentUser == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не найден", "OK");
                    return;
                }

                // ✅ Проверяем профиль и создаём если его нет
                if (UserProfile == null)
                {
                    Debug.WriteLine("⚠️ UserProfile не найден, создаём новый");
                    UserProfile = new UserProfile
                    {
                        UserID = CurrentUser.ID,
                        PhotoPath = "",
                        Bio = "",
                        Interests = "",
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now,
                        ProfileChangeStatus = "Approved"
                    };
                }

                // ✅ Проверяем какие поля изменились и создаём заявки модератору
                if (!string.IsNullOrEmpty(Name) && Name != CurrentUser.Name)
                {
                    Debug.WriteLine($"📋 Заявка на изменение имени: {CurrentUser.Name} -> {Name}");
                    var request = new ProfileChangeRequest
                    {
                        UserID = CurrentUser.ID,
                        FieldName = "Name",
                        OldValue = CurrentUser.Name,
                        NewValue = Name,
                        Status = "Pending",
                        RequestedAt = DateTime.Now
                    };
                    await _databaseService.AddProfileChangeRequestAsync(request);
                }

                // ✅ Возраст (сохраняем сразу)
                if (SelectedAge != CurrentUser.Age)
                {
                    Debug.WriteLine($"📋 Изменение возраста: {CurrentUser.Age} -> {SelectedAge}");
                    CurrentUser.Age = SelectedAge;
                }

                // ✅ Пол (сохраняем сразу)
                string newGender = SelectedGender == "Мужской" ? "Male" : "Female";
                if (newGender != CurrentUser.Gender)
                {
                    Debug.WriteLine($"📋 Изменение пола: {CurrentUser.Gender} -> {newGender}");
                    CurrentUser.Gender = newGender;
                }

                // ✅ Обновляем пользователя в БД
                await _databaseService.UpdateUserAsync(CurrentUser);

                // ✅ Обновляем профиль (Bio, Interests, Photo)
                var selectedInterests = Interests
                    .Where(i => i.IsSelected)
                    .Select(i => i.Name)
                    .ToList();

                // ✅ ТЕПЕРЬ UserProfile точно не null
                UserProfile.Bio = Bio;
                UserProfile.Interests = string.Join(",", selectedInterests);
                UserProfile.PhotoPath = PhotoPath;
                UserProfile.UpdatedAt = DateTime.Now;

                // ✅ Если это новый профиль, добавляем его, иначе обновляем
                if (UserProfile.ID == 0)
                {
                    Debug.WriteLine("📋 Добавление нового профиля в БД");
                    await _databaseService.AddUserProfileAsync(UserProfile);
                }
                else
                {
                    Debug.WriteLine("📋 Обновление профиля в БД");
                    await _databaseService.UpdateUserProfileAsync(UserProfile);
                }

                Debug.WriteLine("✅ SaveProfileAsync: завершена");
                await Shell.Current.DisplayAlert("Успех", "Профиль сохранён!\nЗаявки на изменение имени ждут одобрения модератора.", "OK");

                // ✅ Возвращаемся на просмотр профиля
                await Shell.Current.GoToAsync("//profileview");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ SaveProfileAsync ошибка: {ex.Message}\n{ex.StackTrace}");
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ✅ НОВОЕ: Отмена редактирования
        private async Task CancelAsync()
        {
            try
            {
                Debug.WriteLine("❌ CancelAsync: отмена редактирования");
                await Shell.Current.GoToAsync("//profileview");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ CancelAsync ошибка: {ex.Message}");
            }
        }

        private async Task PickPhotoAsync()
        {
            try
            {
                Debug.WriteLine("📸 PickPhotoAsync: выбор фото");

                // ✅ Запрашиваем разрешение
                var status = await Permissions.CheckStatusAsync<Permissions.Photos>();
                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.Photos>();
                }

                if (status != PermissionStatus.Granted)
                {
                    await Shell.Current.DisplayAlert("Разрешение", "Разрешите доступ к фотографиям", "OK");
                    return;
                }

                // ✅ Выбираем фото
                var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
                {
                    Title = "Выберите фото"
                });

                if (result != null)
                {
                    string localPath = Path.Combine(FileSystem.CacheDirectory, result.FileName);

                    using (var stream = await result.OpenReadAsync())
                    {
                        using (var newStream = File.Create(localPath))
                        {
                            await stream.CopyToAsync(newStream);
                        }
                    }

                    PhotoPath = localPath;
                    Debug.WriteLine($"✅ Фото загружено: {localPath}");
                    await Shell.Current.DisplayAlert("Успех", "Фото загружено!", "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ PickPhotoAsync ошибка: {ex.Message}");
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки фото: {ex.Message}", "OK");
            }
        }
    }

    public class InterestItem : INotifyPropertyChanged
    {
        private string _name;
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
