using System.Globalization;

namespace DBapp.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                return status.ToLower() switch
                {
                    "active" or "confirmed" => Color.FromArgb("#27ae60"), // Зеленый
                    "cancelled" => Color.FromArgb("#e74c3c"),             // Красный
                    "completed" => Color.FromArgb("#3498db"),             // Синий
                    _ => Color.FromArgb("#95a5a6")                        // Серый
                };
            }
            return Color.FromArgb("#95a5a6");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}