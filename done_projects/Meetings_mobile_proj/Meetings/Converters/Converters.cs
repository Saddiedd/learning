// ============================================
// 📁 Converters/Converters.cs (ДОПОЛНЕННЫЙ)
// ============================================
using System.Globalization;
using System.Diagnostics;
using Meetings.ViewModels;
namespace Meetings.Converters
{

    public class ChatMessageColorConverter : IValueConverter
    {
        // Цвета для сообщений в чате
        private static readonly Color MyMessageColor = Color.FromArgb("#007AFF");    // Синий (iOS style)
        private static readonly Color OtherMessageColor = Color.FromArgb("#F0F0F0"); // Светло-серый

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isMyMessage)
            {
                return isMyMessage ? MyMessageColor : OtherMessageColor;
            }
            return OtherMessageColor; // По умолчанию
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    

    public class MyMessageAlignmentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isMyMessage)
            {
                // Свои сообщения - справа, чужие - слева
                return isMyMessage ? LayoutOptions.End : LayoutOptions.Start;
            }
            return LayoutOptions.Start;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class MyMessageTextColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isMyMessage)
            {
                // Свои сообщения - белый текст, чужие - черный
                return isMyMessage ? Colors.White : Colors.Black;
            }
            return Colors.Black;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    public class MessageTextColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int fromUserId && parameter is int currentUserId)
            {
                // Цвет текста: для своих сообщений - белый, для чужих - черный
                return fromUserId == currentUserId ? Colors.White : Colors.Black;
            }
            return Colors.Black;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class MessageAlignmentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int fromUserId && parameter is int currentUserId)
            {
                // Свои сообщения справа, чужие слева
                return fromUserId == currentUserId ? LayoutOptions.End : LayoutOptions.Start;
            }
            return LayoutOptions.Start;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Конвертер для цвета кнопок вкладок (строковый вариант)
    public class TabButtonColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string selectedTab && parameter is string targetTab)
            {
                return selectedTab == targetTab ? Color.FromArgb("#2196F3") : Color.FromArgb("#E0E0E0");
            }
            return Color.FromArgb("#E0E0E0");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }


    public class StringToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !string.IsNullOrWhiteSpace(value as string);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class StringNotEmptyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var str = value as string;
            return !string.IsNullOrWhiteSpace(str);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(bool)value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(bool)value;
        }
    }

    public class StringEqualsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() == parameter?.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? parameter : null;
        }
    }

    // ===== НОВЫЕ CONVERTERS ДЛЯ МОДЕРАТОРА =====

    /// <summary>
    /// Преобразует индекс вкладки в цвет кнопки (синий если активна, серый если нет)
    /// Используется: SelectedTab=0 с ConverterParameter=0 → DodgerBlue
    /// </summary>


    /// <summary>
    /// Преобразует индекс вкладки в видимость элемента (true если совпадает с параметром)
    /// Используется: IsVisible="{Binding SelectedTab, Converter={StaticResource IntToVisibleConverter}, ConverterParameter=0}"
    /// </summary>
    public class IsOwnMessageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int fromUserId && Application.Current?.MainPage?.BindingContext is ChatViewModel vm)
            {
                var authService = vm.GetAuthService(); // Нужно будет добавить этот метод
                int currentUserId = authService.GetCurrentUserId();
                bool isOwn = fromUserId == currentUserId;

                // Если параметр "Inverse", инвертируем результат
                if (parameter?.ToString()?.ToLower() == "inverse")
                    return !isOwn;

                return isOwn;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    public class RequestStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = value?.ToString() ?? "Pending";

            return status switch
            {
                "Pending" => Color.FromArgb("#FFFFE0"), // LightYellow
                "Approved" => Color.FromArgb("#90EE90"), // LightGreen
                "Rejected" => Color.FromArgb("#D3D3D3"), // LightGray
                _ => Colors.White
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
    public class ComplaintStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = value?.ToString() ?? "Open";

            return status switch
            {
                "Open" => Color.FromArgb("#FFA07A"), // LightSalmon
                "Pending" => Color.FromArgb("#FFFFE0"), // LightYellow
                "Resolved" => Color.FromArgb("#90EE90"), // LightGreen
                "Rejected" => Color.FromArgb("#D3D3D3"), // LightGray
                _ => Colors.White
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }


    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isBlocked)
            {
                // Если пользователь заблокирован - зелёная кнопка "Разблокировать"
                // Если не заблокирован - красная кнопка "Заблокировать"
                return isBlocked ? Colors.Green : Colors.Red;
            }
            return Colors.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class TabVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value is string selectedTab && parameter is string targetTab)
                {
                    Debug.WriteLine($"TabVisibilityConverter: selectedTab='{selectedTab}', targetTab='{targetTab}', result={selectedTab == targetTab}");
                    return selectedTab == targetTab;
                }
                else if (value is int selectedTabInt && parameter is string targetTabStr)
                {
                    // Для совместимости с числовыми значениями
                    if (int.TryParse(targetTabStr, out int targetTabInt))
                    {
                        return selectedTabInt == targetTabInt;
                    }
                }

                Debug.WriteLine($"TabVisibilityConverter: Invalid parameters - value={value}, parameter={parameter}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TabVisibilityConverter error: {ex.Message}");
                return false;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class IntToVisibleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int selectedTab && parameter is string tabParam && int.TryParse(tabParam, out int tab))
            {
                return selectedTab == tab;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Преобразует bool в видимость (true → Visible, false → Collapsed)
    /// Используется: IsVisible="{Binding IsBlocked}"
    /// </summary>
    public class BoolToVisibleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool?)value ?? false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Преобразует строку статуса в цвет (для визуализации статуса жалобы/заявки)
    /// Open → Red, Approved → Green, Rejected → Gray
    /// Используется: TextColor="{Binding Status, Converter={StaticResource StatusColorConverter}}"
    /// </summary>
    public class StatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() switch
            {
                "Open" => Colors.Red,
                "Pending" => Colors.Orange,
                "Approved" => Colors.Green,
                "Rejected" => Colors.Gray,
                _ => Colors.Black
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Проверяет, больше ли значение нуля (для видимости бейджей с количеством)
    /// Используется: IsVisible="{Binding UnreadCount, Converter={StaticResource GreaterThanZeroConverter}}"
    /// </summary>
    /// 


    public class GreaterThanZeroConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count > 0;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Форматирует дату в строку "dd.MM.yyyy HH:mm"
    /// Используется: Text="{Binding CreatedAt, Converter={StaticResource DateTimeConverter}}"
    /// </summary>
    public class DateTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTime dt)
                return dt.ToString("dd.MM.yyyy HH:mm", culture);
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Преобразует bool в текст кнопки (true → "Разблокировать", false → "Заблокировать")
    /// Используется: Text="{Binding IsBlocked, Converter={StaticResource BlockStatusConverter}}"
    /// </summary>
    public class BlockStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isBlocked)
            {
                return isBlocked ? "🔓 Разблокировать" : "🔒 Заблокировать";
            }
            return "🔒 Заблокировать";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
