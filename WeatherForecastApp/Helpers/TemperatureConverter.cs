using System;
using System.Globalization;
using System.Windows.Data;

namespace WeatherForecastApp.Helpers
{
    /// <summary>
    /// Double değeri sıcaklık birimine (Celsius/Fahrenheit) göre dönüştüren Converter
    /// </summary>
    public class TemperatureConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double temperature)
            {
                return "0";
            }

            // ViewModel'daki IsCelsius property'sini al
            if (parameter is not ViewModels.MainViewModel viewModel)
            {
                return $"{temperature:F0}°";
            }

            // Eğer birim Celsius ise, direkt değeri kullan
            if (viewModel.IsCelsius)
            {
                return $"{temperature:F0}°C";
            }
            else // Fahrenheit'a dönüştür
            {
                var fahrenheit = (temperature * 9 / 5) + 32;
                return $"{fahrenheit:F0}°F";
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Tek yönlü dönüşüm, geri dönüşüme gerek yok
            throw new NotImplementedException();
        }
    }
}