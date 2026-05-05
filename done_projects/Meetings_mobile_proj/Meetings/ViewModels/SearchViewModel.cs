using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using Meetings.ViewModels;
using System.Diagnostics;

namespace Meetings.ViewModels
{
    public class SearchViewModel : BaseViewModel
    {
        private readonly ISearchService _searchService;
        private readonly IDatabaseService _databaseService;
        private readonly IAuthService _authService;

        // ✅ Genders collection
        private ObservableCollection<string> _genders;
        public ObservableCollection<string> Genders
        {
            get => _genders;
            set => SetProperty(ref _genders, value);
        }

        private string _selectedGender = "";
        public string SelectedGender
        {
            get => _selectedGender;
            set => SetProperty(ref _selectedGender, value);
        }

        private string _searchName = "";
        public string SearchName
        {
            get => _searchName;
            set => SetProperty(ref _searchName, value);
        }

        private int _ageMin = 18;
        public int AgeMin
        {
            get => _ageMin;
            set => SetProperty(ref _ageMin, value);
        }

        private int _ageMax = 100;
        public int AgeMax
        {
            get => _ageMax;
            set => SetProperty(ref _ageMax, value);
        }

        private ObservableCollection<InterestItem> _availableInterests;
        public ObservableCollection<InterestItem> AvailableInterests
        {
            get => _availableInterests;
            set => SetProperty(ref _availableInterests, value);
        }

        private ObservableCollection<User> _searchResults;
        public ObservableCollection<User> SearchResults
        {
            get => _searchResults;
            set => SetProperty(ref _searchResults, value);
        }

        private bool _isFiltersExpanded = true;
        public bool IsFiltersExpanded
        {
            get => _isFiltersExpanded;
            set => SetProperty(ref _isFiltersExpanded, value);
        }

        private bool _isInterestsPopupVisible;
        public bool IsInterestsPopupVisible
        {
            get => _isInterestsPopupVisible;
            set => SetProperty(ref _isInterestsPopupVisible, value);
        }

        public ICommand ToggleFiltersCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand LikeCommand { get; }
        public ICommand DislikeCommand { get; }
        public ICommand ViewProfileCommand { get; }
        public ICommand ShowInterestsCommand { get; }
        public ICommand ApplyInterestsCommand { get; }

        public SearchViewModel(ISearchService searchService, IDatabaseService databaseService, IAuthService authService)
        {
            _searchService = searchService;
            _databaseService = databaseService;
            _authService = authService;

            // ✅ Инициализируем Genders
            Genders = new ObservableCollection<string>
            {
                "",
                "Мужской",
                "Женский"
            };

            AvailableInterests = new ObservableCollection<InterestItem>();
            SearchResults = new ObservableCollection<User>();

            ToggleFiltersCommand = CreateCommand(() => IsFiltersExpanded = !IsFiltersExpanded);
            SearchCommand = CreateAsyncCommand(SearchAsync);
            ClearFiltersCommand = CreateCommand(ClearFilters);
            LikeCommand = CreateAsyncCommand<int>(LikeUserAsync);
            DislikeCommand = CreateAsyncCommand<int>(DislikeUserAsync);
            ViewProfileCommand = CreateAsyncCommand<int>(ViewProfileAsync);
            ShowInterestsCommand = CreateCommand(ShowInterests);
            ApplyInterestsCommand = CreateCommand(ApplyInterests);
            InitializeInterests();

            Debug.WriteLine("✅ SearchViewModel: создана");
        }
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

                // Удаляем из результатов поиска
                var userToRemove = SearchResults.FirstOrDefault(u => u.ID == userId);
                if (userToRemove != null)
                {
                    SearchResults.Remove(userToRemove);
                }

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

        // ✅ Отправка сообщения о лайке (для SearchViewModel)
        private void ShowInterests()
        {
            IsInterestsPopupVisible = true;
            Debug.WriteLine("🎯 Показать интересы");
        }

        private async void ApplyInterests()
        {
            IsInterestsPopupVisible = false;
            Debug.WriteLine("✅ Применить интересы");

            // ✅ Автоматически запускаем поиск после применения интересов
            await SearchAsync();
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

        // ✅ Проверка на взаимный лайк (для SearchViewModel)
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

        // ✅ Отправка сообщений о матче (для SearchViewModel)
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

        private async Task DislikeUserAsync(int userId)
        {
            try
            {
                int currentUserId = _authService.GetCurrentUserId();
                var dislike = new Dislike
                {
                    FromUserID = currentUserId,
                    ToUserID = userId,
                    DislikedAt = DateTime.Now
                };
                await _databaseService.AddDislikeAsync(dislike);

                // Удаляем из результатов поиска
                var userToRemove = SearchResults.FirstOrDefault(u => u.ID == userId);
                if (userToRemove != null)
                    SearchResults.Remove(userToRemove);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ DislikeUserAsync ошибка: {ex.Message}");
            }
        }

        private async Task ViewProfileAsync(int userId)
        {
            try
            {
                await Shell.Current.GoToAsync($"userprofile?userId={userId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ ViewProfileAsync ошибка: {ex.Message}");
            }
        }
        private void InitializeInterests()
        {
            AvailableInterests.Clear();
            foreach (var interest in Meetings.Models.InterestsList.AllInterests)
            {
                AvailableInterests.Add(new InterestItem
                {
                    Name = interest,
                    IsSelected = false
                });
            }
            Debug.WriteLine($"✅ Интересы инициализированы: {AvailableInterests.Count}");
        }



        private async Task SearchAsync()
        {
            IsBusy = true;
            try
            {
                Debug.WriteLine("🔍 SearchAsync: начало поиска");

                int currentUserId = _authService.GetCurrentUserId();
                Debug.WriteLine($"🔍 currentUserId: {currentUserId}");

                // Получаем всех пользователей
                var allUsers = await _databaseService.GetAllUsersExceptAsync(currentUserId);
                Debug.WriteLine($"🔍 Всего пользователей: {allUsers.Count}");

                // ✅ Преобразуем пол из русского в английский для фильтрации
                string genderFilter = "";
                if (SelectedGender == "Мужской")
                    genderFilter = "Male";
                else if (SelectedGender == "Женский")
                    genderFilter = "Female";

                // ✅ Получаем выбранные интересы
                var selectedInterests = AvailableInterests
                    .Where(i => i.IsSelected)
                    .Select(i => i.Name)
                    .ToList();

                Debug.WriteLine($"🔍 Фильтры: пол={genderFilter}, имя={SearchName}, возраст={AgeMin}-{AgeMax}, интересы={selectedInterests.Count}");

                // ✅ Определяем, какие фильтры активны
                bool hasGenderFilter = !string.IsNullOrEmpty(genderFilter);
                bool hasNameFilter = !string.IsNullOrWhiteSpace(SearchName);
                bool hasAgeFilter = AgeMin != 18 || AgeMax != 100;
                bool hasInterestFilter = selectedInterests.Count > 0;

                // ✅ Список для результатов
                var filteredUsers = new List<User>();

                foreach (var user in allUsers)
                {
                    var userProfile = await _databaseService.GetUserProfileAsync(user.ID);
                    user.PhotoPath = userProfile?.PhotoPath;
                    bool passesFilters = true;

                    // ✅ 1. ЖЕСТКИЕ ФИЛЬТРЫ (если заданы, должны выполняться)
                    if (hasGenderFilter && user.Gender != genderFilter)
                    {
                        passesFilters = false;
                        continue;
                    }

                    if (hasNameFilter)
                    {
                        bool nameMatches = user.Name?.Contains(SearchName.Trim(), StringComparison.OrdinalIgnoreCase) ?? false;
                        if (!nameMatches)
                        {
                            passesFilters = false;
                            continue;
                        }
                    }

                    if (hasAgeFilter && (user.Age < AgeMin || user.Age > AgeMax))
                    {
                        passesFilters = false;
                        continue;
                    }

                    // ✅ 2. ФИЛЬТРАЦИЯ ПО ИНТЕРЕСАМ (если интересы выбраны)
                    if (hasInterestFilter)
                    {
                        // Получаем интересы пользователя из профиля
                        var userInterests = userProfile?.Interests?
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(i => i.Trim())
                            .ToList() ?? new List<string>();

                        // Проверяем, есть ли у пользователя хотя бы один из выбранных интересов
                        bool hasMatchingInterest = false;
                        foreach (var interest in selectedInterests)
                        {
                            if (userInterests.Contains(interest))
                            {
                                hasMatchingInterest = true;
                                break;
                            }
                        }

                        if (!hasMatchingInterest)
                        {
                            passesFilters = false;
                            continue;
                        }
                    }

                    // Если пользователь прошел все фильтры
                    if (passesFilters)
                    {
                        filteredUsers.Add(user);
                    }
                }

                Debug.WriteLine($"🔍 После всех фильтров осталось: {filteredUsers.Count}");

                // ✅ 3. СОРТИРОВКА ПО СОВПАДЕНИЯМ ИНТЕРЕСОВ (если интересы выбраны)
                if (hasInterestFilter && filteredUsers.Count > 0)
                {
                    // Сортируем по количеству совпадений интересов (по убыванию)
                    var usersWithScore = new List<(User User, int MatchCount)>();

                    foreach (var user in filteredUsers)
                    {
                        var userProfile = await _databaseService.GetUserProfileAsync(user.ID);
                        var userInterests = userProfile?.Interests?
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(i => i.Trim())
                            .ToList() ?? new List<string>();

                        // Считаем совпадения интересов
                        int interestMatches = 0;
                        foreach (var interest in selectedInterests)
                        {
                            if (userInterests.Contains(interest))
                                interestMatches++;
                        }

                        usersWithScore.Add((user, interestMatches));
                    }

                    // Сортируем по количеству совпадений, затем по имени
                    filteredUsers = usersWithScore
                        .OrderByDescending(x => x.MatchCount)
                        .ThenBy(x => x.User.Name)
                        .Select(x => x.User)
                        .ToList();

                    Debug.WriteLine($"🔍 Сортировка по интересам применена");
                }
                else
                {
                    // Если интересов нет - сортируем по имени
                    filteredUsers = filteredUsers
                        .OrderBy(u => u.Name)
                        .ToList();
                }

                // ✅ 4. Показываем результаты
                SearchResults.Clear();
                foreach (var user in filteredUsers)
                {
                    SearchResults.Add(user);
                }

                Debug.WriteLine($"✅ Результаты поиска: {SearchResults.Count} пользователей");

                if (SearchResults.Count == 0)
                {
                    string message = hasGenderFilter || hasNameFilter || hasAgeFilter || hasInterestFilter
                        ? "Не найдено пользователей по заданным критериям"
                        : "Нет других пользователей в системе";
                    await Shell.Current.DisplayAlert("Результаты", message, "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ SearchAsync ошибка: {ex.Message}\n{ex.StackTrace}");
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ClearFilters()
        {
            Debug.WriteLine("🗑️ ClearFilters");
            SelectedGender = "";
            SearchName = "";
            AgeMin = 18;
            AgeMax = 100;

            // ✅ Очищаем выбранные интересы
            foreach (var interest in AvailableInterests)
            {
                interest.IsSelected = false;
            }

            SearchResults.Clear();

            Debug.WriteLine("✅ Фильтры очищены, включая интересы");
        }
    }


    // ✅ AsyncCommand для работы с async методами
    
}
