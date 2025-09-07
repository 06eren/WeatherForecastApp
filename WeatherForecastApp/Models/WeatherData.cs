using System.ComponentModel.DataAnnotations;

namespace WeatherForecastApp.Models;

/// <summary>
/// Ana hava durumu verilerini temsil eden model sınıfı
/// </summary>
public class WeatherData
{
    [Required]
    public string CityName { get; set; } = string.Empty;

    [Required]
    public string Country { get; set; } = string.Empty;

    /// <summary>
    /// Mevcut sıcaklık (Celsius)
    /// </summary>
    [Range(-100, 100, ErrorMessage = "Geçersiz sıcaklık değeri")]
    public double Temperature { get; set; }

    /// <summary>
    /// Hissedilen sıcaklık (Celsius)
    /// </summary>
    [Range(-100, 100, ErrorMessage = "Geçersiz hissedilen sıcaklık değeri")]
    public double FeelsLike { get; set; }

    /// <summary>
    /// Hava durumu açıklaması (örn: "Güneşli", "Yağmurlu")
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// OpenWeatherMap icon kodu (örn: "01d", "10n")
    /// </summary>
    public string IconCode { get; set; } = string.Empty;

    /// <summary>
    /// Nem oranı (%)
    /// </summary>
    [Range(0, 100, ErrorMessage = "Nem oranı 0-100 arasında olmalı")]
    public int Humidity { get; set; }

    /// <summary>
    /// Rüzgar hızı (m/s)
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Rüzgar hızı negatif olamaz")]
    public double WindSpeed { get; set; }

    /// <summary>
    /// Atmosfer basıncı (hPa)
    /// </summary>
    [Range(800, 1200, ErrorMessage = "Geçersiz basınç değeri")]
    public int Pressure { get; set; }

    /// <summary>
    /// Görüş mesafesi (km)
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Görüş mesafesi negatif olamaz")]
    public double Visibility { get; set; }

    /// <summary>
    /// Bulut kaplama oranı (%)
    /// </summary>
    [Range(0, 100, ErrorMessage = "Bulut kaplama oranı 0-100 arasında olmalı")]
    public int CloudCover { get; set; }

    /// <summary>
    /// Veri alınma zamanı
    /// </summary>
    public DateTime DateTime { get; set; }

    /// <summary>
    /// Gün doğumu zamanı
    /// </summary>
    public DateTime Sunrise { get; set; }

    /// <summary>
    /// Gün batımı zamanı
    /// </summary>
    public DateTime Sunset { get; set; }

    /// <summary>
    /// Koordinat bilgileri
    /// </summary>
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>
    /// UV indeksi
    /// </summary>
    [Range(0, 20, ErrorMessage = "UV indeksi 0-20 arasında olmalı")]
    public double UVIndex { get; set; }

    /// <summary>
    /// 5 günlük hava tahmini listesi
    /// </summary>
    public List<ForecastItem> FiveDayForecast { get; set; } = new();

    /// <summary>
    /// Rüzgar yönü (derece)
    /// </summary>
    [Range(0, 360, ErrorMessage = "Rüzgar yönü 0-360 derece arasında olmalı")]
    public int WindDirection { get; set; }

    /// <summary>
    /// Çiğ noktası
    /// </summary>
    public double DewPoint { get; set; }

    /// <summary>
    /// Gün uzunluğu (saat)
    /// </summary>
    public double DayLength => (Sunset - Sunrise).TotalHours;

    /// <summary>
    /// Sıcaklığın Fahrenheit cinsinden değeri
    /// </summary>
    public double TemperatureFahrenheit => (Temperature * 9 / 5) + 32;

    /// <summary>
    /// Hissedilen sıcaklığın Fahrenheit cinsinden değeri
    /// </summary>
    public double FeelsLikeFahrenheit => (FeelsLike * 9 / 5) + 32;

    /// <summary>
    /// Rüzgar yönünün string karşılığı
    /// </summary>
    public string WindDirectionText
    {
        get
        {
            return WindDirection switch
            {
                >= 0 and < 23 => "K", // Kuzey
                >= 23 and < 68 => "KD", // Kuzeydoğu
                >= 68 and < 113 => "D", // Doğu
                >= 113 and < 158 => "GD", // Güneydoğu
                >= 158 and < 203 => "G", // Güney
                >= 203 and < 248 => "GB", // Güneybatı
                >= 248 and < 293 => "B", // Batı
                >= 293 and < 338 => "KB", // Kuzeybatı
                >= 338 and <= 360 => "K", // Kuzey
                _ => "Bilinmiyor"
            };
        }
    }

    /// <summary>
    /// UV indeksinin açıklaması
    /// </summary>
    public string UVIndexDescription
    {
        get
        {
            return UVIndex switch
            {
                <= 2 => "Düşük",
                <= 5 => "Orta",
                <= 7 => "Yüksek",
                <= 10 => "Çok Yüksek",
                _ => "Aşırı"
            };
        }
    }

    /// <summary>
    /// Hava durumu kalitesi genel değerlendirmesi
    /// </summary>
    public string WeatherQuality
    {
        get
        {
            var score = 0;
            if (Temperature >= 15 && Temperature <= 25) score += 2;
            else if (Temperature >= 10 && Temperature <= 30) score += 1;

            if (Humidity >= 40 && Humidity <= 60) score += 2;
            else if (Humidity >= 30 && Humidity <= 70) score += 1;

            if (WindSpeed <= 5) score += 1;
            if (UVIndex <= 5) score += 1;

            return score switch
            {
                >= 5 => "Mükemmel",
                4 => "İyi",
                3 => "Orta",
                2 => "Kötü",
                _ => "Çok Kötü"
            };
        }
    }
}