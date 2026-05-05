using System.Globalization;

namespace DBapp.Converters
{
    public class AvailableToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isAvailable)
            {
                return isAvailable ? Color.FromArgb("#27ae60") : Color.FromArgb("#e74c3c");
            }
            return Color.FromArgb("#95a5a6");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}