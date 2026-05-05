using System.Collections.ObjectModel;
using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.ViewModels;

public class ChatViewModel : BaseViewModel
{
    private readonly IDatabaseService _databaseService;
    private readonly IAuthService _authService;

    private ObservableCollection<Message> _messages;
    public ObservableCollection<Message> Messages
    {
        get => _messages;
        set => SetProperty(ref _messages, value);
    }

    private string _messageText;
    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }

    private string _otherUserName;
    public string OtherUserName
    {
        get => _otherUserName;
        set => SetProperty(ref _otherUserName, value);
    }

    public ICommand SendMessageCommand { get; }
    public ICommand DeleteChatCommand { get; }

    private int _otherUserId;
    private int _currentUserId;

    public ChatViewModel(IDatabaseService databaseService, IAuthService authService)
    {
        _databaseService = databaseService;
        _authService = authService;
        Messages = new ObservableCollection<Message>();
        SendMessageCommand = CreateAsyncCommand(SendMessageAsync);
        DeleteChatCommand = CreateAsyncCommand(DeleteChatAsync);
        _currentUserId = _authService.GetCurrentUserId();
    }

    public IAuthService GetAuthService() => _authService;

    public async Task LoadChatAsync(int otherUserId)
    {
        try
        {
            _otherUserId = otherUserId;
            IsBusy = true;

            _currentUserId = _authService.GetCurrentUserId();
            Debug.WriteLine($"💬 LoadChatAsync: current={_currentUserId}, other={otherUserId}");

            // Загрузить информацию о собеседнике
            var otherUser = await _databaseService.GetUserByIdAsync(otherUserId);
            OtherUserName = otherUser?.Name ?? "Unknown User";

            // Загрузить сообщения
            var messages = await _databaseService.GetChatMessagesAsync(_currentUserId, otherUserId);

            Messages.Clear();
            foreach (var msg in messages.OrderBy(m => m.SentAt))
            {
                msg.IsMyMessage = msg.FromUserID == _currentUserId;
                Messages.Add(msg);
            }
            // Отметить все входящие сообщения как прочитанные
            foreach (var msg in messages.Where(m => m.ToUserID == _currentUserId && !m.IsRead))
            {
                await _databaseService.MarkMessageAsReadAsync(msg.ID);
            }

            Debug.WriteLine($"✅ Loaded {Messages.Count} messages");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ LoadChatAsync ошибка: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SendMessageAsync()
    {
        if (string.IsNullOrWhiteSpace(MessageText))
            return;

        try
        {
            int currentUserId = _authService.GetCurrentUserId();

            // Проверяем, есть ли взаимный лайк
            var currentUser = await _databaseService.GetUserByIdAsync(currentUserId);
            var otherUser = await _databaseService.GetUserByIdAsync(_otherUserId);

            // Модераторы могут писать без лайков
            bool isModerator = currentUser?.Role == "Moderator" || otherUser?.Role == "Moderator";

            if (!isModerator)
            {
                var myLike = await _databaseService.GetLikeAsync(currentUserId, _otherUserId);
                var theirLike = await _databaseService.GetLikeAsync(_otherUserId, currentUserId);

                bool isMatch = myLike?.IsMatch == true && theirLike?.IsMatch == true;

                if (!isMatch)
                {
                    // Автоматически ставим лайк при первом сообщении
                    if (myLike == null)
                    {
                        var autoLike = new Like
                        {
                            FromUserID = currentUserId,
                            ToUserID = _otherUserId
                        };
                        await _databaseService.AddLikeAsync(autoLike);

                        // Отправляем сообщение о лайке
                        var likeMessage = new Message
                        {
                            FromUserID = currentUserId,
                            ToUserID = _otherUserId,
                            MessageText = $"❤️ {currentUser?.Name ?? "Кто-то"} поставил(а) вам лайк!",
                            SentAt = DateTime.Now,
                            IsRead = false
                        };
                        await _databaseService.AddMessageAsync(likeMessage);

                        Debug.WriteLine($"✅ Автоматический лайк установлен");
                    }
                }
            }

            var message = new Message
            {
                FromUserID = currentUserId,
                ToUserID = _otherUserId,
                MessageText = MessageText.Trim(),
                SentAt = DateTime.Now,
                IsRead = false,
                IsMyMessage = true
            };

            await _databaseService.AddMessageAsync(message);
            Messages.Add(message);
            MessageText = string.Empty;

            Debug.WriteLine($"✅ Сообщение отправлено");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ SendMessageAsync ошибка: {ex.Message}");
            await Shell.Current.DisplayAlert("Ошибка", "Не удалось отправить сообщение", "OK");
        }
    }

    private async Task DeleteChatAsync()
    {
        try
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Удалить чат",
                "Вы уверены, что хотите удалить всю переписку с этим пользователем?",
                "Да",
                "Нет"
            );

            if (!confirm) return;

            

            // Удаляем все сообщения в этом чате
            var success = await _databaseService.DeleteChatAsync(_currentUserId, _otherUserId);

            if (success)
            {
                Messages.Clear();
                await Shell.Current.DisplayAlert("Успех", "Чат удален", "OK");
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await Shell.Current.DisplayAlert("Ошибка", "Не удалось удалить чат", "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
        }

    }
}
