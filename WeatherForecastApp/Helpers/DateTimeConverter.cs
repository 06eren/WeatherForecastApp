using System;
using System.Globalization;
using System.Windows.Data;

namespace WeatherForecastApp.Helpers
{
    /// <summary>
    /// DateTime nesnesini string'e dönüştüren Converter
    /// </summary>
    public class DateTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not DateTime dateTime)
            {
                return string.Empty;
            }

            var format = parameter as string;

            if (string.IsNullOrEmpty(format))
            {
                // Varsayılan format
                return dateTime.ToString("dd.MM.yyyy HH:mm");
            }

            return dateTime.ToString(format, culture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Tek yönlü dönüşüm
            throw new NotImplementedException();
        }
    }
}