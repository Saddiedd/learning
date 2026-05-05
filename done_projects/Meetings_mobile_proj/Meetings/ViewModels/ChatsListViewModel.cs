using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.ViewModels;

public class ChatsListViewModel : BaseViewModel
{
    private readonly IDatabaseService _databaseService;
    private readonly IAuthService _authService;

    private ObservableCollection<Conversation> _conversations;
    public ObservableCollection<Conversation> Conversations
    {
        get => _conversations;
        set => SetProperty(ref _conversations, value);
    }

    public ICommand OpenChatCommand { get; }
    public ICommand DeleteConversationCommand { get; }
    public ICommand RefreshCommand { get; }
    public ChatsListViewModel(IDatabaseService databaseService, IAuthService authService)
    {
        _databaseService = databaseService;
        _authService = authService;
        Conversations = new ObservableCollection<Conversation>();
        OpenChatCommand = CreateAsyncCommand<int>(OpenChatAsync);
        DeleteConversationCommand = CreateAsyncCommand<int>(DeleteConversationAsync);
        RefreshCommand = CreateAsyncCommand(LoadConversationsAsync);
    }

    public async Task LoadConversationsAsync()
    {
        try
        {
            IsBusy = true;
            int currentUserId = _authService.GetCurrentUserId();
            Debug.WriteLine($"📩 LoadConversationsAsync: userId={currentUserId}");

            var messages = await _databaseService.GetAllUserMessagesAsync(currentUserId);

            if (messages == null || !messages.Any())
            {
                Conversations.Clear();
                Debug.WriteLine($"ℹ️ Нет сообщений");
                return;
            }

            // Сгруппировать сообщения по собеседнику
            var conversationDict = new Dictionary<int, Conversation>();

            foreach (var msg in messages.OrderByDescending(m => m.SentAt))
            {
                int otherUserId = msg.FromUserID == currentUserId ? msg.ToUserID : msg.FromUserID;

                if (!conversationDict.ContainsKey(otherUserId))
                {
                    var otherUser = await _databaseService.GetUserByIdAsync(otherUserId);
                    var otherUserProfile = await _databaseService.GetUserProfileAsync(otherUserId);

                    conversationDict[otherUserId] = new Conversation
                    {
                        OtherUserId = otherUserId,
                        OtherUserName = otherUser?.Name ?? "Unknown",
                        OtherUserPhotoPath = otherUserProfile?.PhotoPath ?? "default_user.png",
                        LastMessage = msg.MessageText,
                        LastMessageTime = msg.SentAt,
                        UnreadCount = (msg.ToUserID == currentUserId && !msg.IsRead) ? 1 : 0,
                        IsActive = true
                    };
                }
                else
                {
                    // Обновляем счетчик непрочитанных
                    if (msg.ToUserID == currentUserId && !msg.IsRead)
                    {
                        conversationDict[otherUserId].UnreadCount++;
                    }

                    // Обновляем последнее сообщение если оно новее
                    if (msg.SentAt > conversationDict[otherUserId].LastMessageTime)
                    {
                        conversationDict[otherUserId].LastMessage = msg.MessageText.Length > 30
                            ? msg.MessageText.Substring(0, 30) + "..."
                            : msg.MessageText;
                        conversationDict[otherUserId].LastMessageTime = msg.SentAt;
                    }
                }
            }

            // Отсортировать по последнему сообщению (новые вверху)
            var sortedConversations = conversationDict.Values
                .OrderByDescending(c => c.LastMessageTime)
                .ToList();

            Conversations.Clear();
            foreach (var conv in sortedConversations)
            {
                if (conv.IsActive)
                    Conversations.Add(conv);
            }

            Debug.WriteLine($"✅ Loaded {Conversations.Count} active conversations");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ LoadConversationsAsync ошибка: {ex.Message}");
            await Shell.Current.DisplayAlert("Ошибка", "Не удалось загрузить чаты", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenChatAsync(int otherUserId)
    {
        try
        {
            Debug.WriteLine($"💬 OpenChatAsync: otherUserId={otherUserId}");
            await Shell.Current.GoToAsync($"chat?userId={otherUserId}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ OpenChatAsync ошибка: {ex.Message}");
            await Shell.Current.DisplayAlert("Ошибка", "Не удалось открыть чат", "OK");
        }
    }

    private async Task DeleteConversationAsync(int otherUserId)
    {
        try
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Удалить переписку",
                "Вы уверены, что хотите удалить всю переписку с этим пользователем?",
                "Да",
                "Нет"
            );

            if (!confirm) return;

            IsBusy = true;
            int currentUserId = _authService.GetCurrentUserId();

            // Удаляем сообщения из базы
            var success = await _databaseService.DeleteChatAsync(currentUserId, otherUserId);

            if (success)
            {
                // Удаляем из списка
                var conversationToRemove = Conversations.FirstOrDefault(c => c.OtherUserId == otherUserId);
                if (conversationToRemove != null)
                {
                    Conversations.Remove(conversationToRemove);
                }

                await Shell.Current.DisplayAlert("Успех", "Переписка удалена", "OK");
            }
            else
            {
                await Shell.Current.DisplayAlert("Ошибка", "Не удалось удалить переписку", "OK");
            }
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

    

}
