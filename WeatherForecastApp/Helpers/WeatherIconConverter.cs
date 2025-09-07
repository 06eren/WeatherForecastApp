using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;

namespace WeatherForecastApp.Helpers
{
    /// <summary>
    /// OpenWeatherMap ikon kodunu yerel resim dosyası yoluna dönüştüren Converter
    /// </summary>
    public class WeatherIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string iconCode || string.IsNullOrEmpty(iconCode))
            {
                return "pack://application:,,,/WeatherForecastApp;component/Assets/WeatherIcons/unknown.png";
            }

            var iconPath = $"pack://application:,,,/WeatherForecastApp;component/Assets/WeatherIcons/{iconCode}.png";

            // Dosyanın varlığını kontrol etmek iyi bir uygulamadır, ancak WPF kaynak yolları için zor olabilir.
            // Bu nedenle, varsayılan bir ikon döndürmek daha pratiktir.
            return iconPath;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Tek yönlü dönüşüm
            throw new NotImplementedException();
        }
    }
}