using System.ComponentModel.DataAnnotations;

namespace WeatherForecastApp.Models;

/// <summary>
/// Günlük hava tahmini verilerini temsil eden model sınıfı
/// </summary>
public class ForecastItem
{
    /// <summary>
    /// Tahmin tarihi
    /// </summary>
    [Required]
    public DateTime Date { get; set; }

    /// <summary>
    /// Günün maksimum sıcaklığı (Celsius)
    /// </summary>
    [Range(-100, 100, ErrorMessage = "Geçersiz maksimum sıcaklık değeri")]
    public double MaxTemp { get; set; }

    /// <summary>
    /// Günün minimum sıcaklığı (Celsius)
    /// </summary>
    [Range(-100, 100, ErrorMessage = "Geçersiz minimum sıcaklık değeri")]
    public double MinTemp { get; set; }

    /// <summary>
    /// Ortalama sıcaklık (Celsius)
    /// </summary>
    public double AverageTemp => (MaxTemp + MinTemp) / 2;

    /// <summary>
    /// Hava durumu açıklaması
    /// </summary>
    [Required]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// OpenWeatherMap icon kodu
    /// </summary>
    [Required]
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
    /// Yağmur ihtimali (%)
    /// </summary>
    [Range(0, 100, ErrorMessage = "Yağmur ihtimali 0-100 arasında olmalı")]
    public int PrecipitationChance { get; set; }

    /// <summary>
    /// Yağış miktarı (mm)
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Yağış miktarı negatif olamaz")]
    public double PrecipitationAmount { get; set; }

    /// <summary>
    /// Atmosfer basıncı (hPa)
    /// </summary>
    [Range(800, 1200, ErrorMessage = "Geçersiz basınç değeri")]
    public int Pressure { get; set; }

    /// <summary>
    /// Bulut kaplama oranı (%)
    /// </summary>
    [Range(0, 100, ErrorMessage = "Bulut kaplama oranı 0-100 arasında olmalı")]
    public int CloudCover { get; set; }

    /// <summary>
    /// UV indeksi
    /// </summary>
    [Range(0, 20, ErrorMessage = "UV indeksi 0-20 arasında olmalı")]
    public double UVIndex { get; set; }

    /// <summary>
    /// Rüzgar yönü (derece)
    /// </summary>
    [Range(0, 360, ErrorMessage = "Rüzgar yönü 0-360 derece arasında olmalı")]
    public int WindDirection { get; set; }

    /// <summary>
    /// Kar yağışı miktarı (cm)
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Kar yağışı miktarı negatif olamaz")]
    public double SnowAmount { get; set; }

    /// <summary>
    /// Güneş doğumu zamanı
    /// </summary>
    public DateTime Sunrise { get; set; }

    /// <summary>
    /// Güneş batımı zamanı
    /// </summary>
    public DateTime Sunset { get; set; }

    /// <summary>
    /// Hava durumu kategorisi
    /// </summary>
    public WeatherCategory Category { get; set; }

    // Computed Properties

    /// <summary>
    /// Sıcaklık farkı (Max - Min)
    /// </summary>
    public double TemperatureDifference => MaxTemp - MinTemp;

    /// <summary>
    /// Maksimum sıcaklığın Fahrenheit değeri
    /// </summary>
    public double MaxTempFahrenheit => (MaxTemp * 9 / 5) + 32;

    /// <summary>
    /// Minimum sıcaklığın Fahrenheit değeri
    /// </summary>
    public double MinTempFahrenheit => (MinTemp * 9 / 5) + 32;

    /// <summary>
    /// Ortalama sıcaklığın Fahrenheit değeri
    /// </summary>
    public double AverageTempFahrenheit => (AverageTemp * 9 / 5) + 32;

    /// <summary>
    /// Tarihin kısa formatı (örn: "Pzt")
    /// </summary>
    public string DayOfWeekShort => Date.ToString("ddd", new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>
    /// Tarihin uzun formatı (örn: "Pazartesi")
    /// </summary>
    public string DayOfWeekLong => Date.ToString("dddd", new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>
    /// Tarihin string formatı (örn: "15 Ocak")
    /// </summary>
    public string DateFormatted => Date.ToString("dd MMMM", new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>
    /// Tam tarih formatı (örn: "15 Ocak Pazartesi")
    /// </summary>
    public string FullDateFormatted => Date.ToString("dd MMMM dddd", new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>
    /// Rüzgar yönünün metinsel karşılığı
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
    /// Yağmur ihtimalinin metinsel karşılığı
    /// </summary>
    public string PrecipitationText
    {
        get
        {
            return PrecipitationChance switch
            {
                <= 10 => "Yok",
                <= 30 => "Az",
                <= 60 => "Orta",
                <= 80 => "Yüksek",
                _ => "Kesin"
            };
        }
    }

    /// <summary>
    /// Hava durumunun genel durumu
    /// </summary>
    public string WeatherCondition
    {
        get
        {
            if (SnowAmount > 0) return "Karlı";
            if (PrecipitationAmount > 10) return "Yağmurlu";
            if (PrecipitationAmount > 0) return "Hafif Yağmurlu";
            if (CloudCover > 80) return "Bulutlu";
            if (CloudCover > 50) return "Parçalı Bulutlu";
            return "Güneşli";
        }
    }

    /// <summary>
    /// Günün gece gündüz durumu
    /// </summary>
    public bool IsNight
    {
        get
        {
            var now = DateTime.Now.TimeOfDay;
            return now < Sunrise.TimeOfDay || now > Sunset.TimeOfDay;
        }
    }
}

/// <summary>
/// Hava durumu kategorileri
/// </summary>
public enum WeatherCategory
{
    Clear = 0,      // Açık
    Clouds = 1,     // Bulutlu
    Rain = 2,       // Yağmurlu
    Drizzle = 3,    // Çiseleyen
    Thunderstorm = 4, // Gök gürültülü
    Snow = 5,       // Karlı
    Mist = 6,       // Sisli
    Fog = 7,        // Puslu
    Haze = 8,       // Dumanlı
    Dust = 9,       // Tozlu
    Sand = 10,      // Kumlu
    Ash = 11,       // Küllü
    Squall = 12,    // Fırtınalı
    Tornado = 13    // Tornado
}