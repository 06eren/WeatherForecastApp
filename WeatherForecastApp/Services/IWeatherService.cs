using WeatherForecastApp.Models;

namespace WeatherForecastApp.Services;

/// <summary>
/// Hava durumu servis arayüzü
/// Hava durumu verilerini almak için kullanılan metodları tanımlar
/// </summary>
public interface IWeatherService
{
    /// <summary>
    /// Belirtilen şehir için mevcut hava durumu ve 5 günlük tahmin verisini alır
    /// </summary>
    /// <param name="cityName">Şehir adı</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Hava durumu verisi</returns>
    /// <exception cref="ArgumentException">Geçersiz şehir adı</exception>
    /// <exception cref="HttpRequestException">API isteği hatası</exception>
    /// <exception cref="InvalidOperationException">Veri işleme hatası</exception>
    Task<WeatherData> GetWeatherAsync(string cityName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Koordinatlara göre mevcut hava durumu ve 5 günlük tahmin verisini alır
    /// </summary>
    /// <param name="latitude">Enlem</param>
    /// <param name="longitude">Boylam</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Hava durumu verisi</returns>
    /// <exception cref="ArgumentException">Geçersiz koordinatlar</exception>
    /// <exception cref="HttpRequestException">API isteği hatası</exception>
    /// <exception cref="InvalidOperationException">Veri işleme hatası</exception>
    Task<WeatherData> GetWeatherByCoordinatesAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>
    /// Şehir adına göre konum önerilerini arar
    /// </summary>
    /// <param name="query">Arama sorgusu</param>
    /// <param name="limit">Maksimum sonuç sayısı (varsayılan: 5)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Konum listesi</returns>
    /// <exception cref="ArgumentException">Geçersiz arama sorgusu</exception>
    /// <exception cref="HttpRequestException">API isteği hatası</exception>
    Task<List<LocationInfo>> SearchLocationsAsync(string query, int limit = 5, CancellationToken cancellationToken = default);

    /// <summary>
    /// Popüler şehirlerin listesini döndürür
    /// </summary>
    /// <returns>Popüler şehirler listesi</returns>
    Task<List<string>> GetPopularCitiesAsync();

    /// <summary>
    /// Kullanıcının konumuna göre hava durumunu alır (GPS koordinatları)
    /// </summary>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Kullanıcının konumundaki hava durumu</returns>
    /// <exception cref="UnauthorizedAccessException">Konum erişimi reddedildi</exception>
    /// <exception cref="TimeoutException">Konum alma zaman aşımı</exception>
    Task<WeatherData> GetCurrentLocationWeatherAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Hava durumu verilerini önbelleğe alır
    /// </summary>
    /// <param name="cacheKey">Önbellek anahtarı</param>
    /// <param name="weatherData">Hava durumu verisi</param>
    /// <param name="expiration">Önbellek süresi</param>
    void CacheWeatherData(string cacheKey, WeatherData weatherData, TimeSpan expiration);

    /// <summary>
    /// Önbellekten hava durumu verisini alır
    /// </summary>
    /// <param name="cacheKey">Önbellek anahtarı</param>
    /// <returns>Önbellekteki hava durumu verisi (varsa)</returns>
    WeatherData? GetCachedWeatherData(string cacheKey);

    /// <summary>
    /// Önbelleği temizler
    /// </summary>
    void ClearCache();

    /// <summary>
    /// API bağlantısının durumunu kontrol eder
    /// </summary>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>API erişilebilirse true</returns>
    Task<bool> CheckApiConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// API kullanım limitini kontrol eder
    /// </summary>
    /// <returns>Kalan API çağrı sayısı</returns>
    Task<ApiUsageInfo> GetApiUsageAsync();

    /// <summary>
    /// Hava durumu uyarılarını alır (fırtına, kar vb.)
    /// </summary>
    /// <param name="latitude">Enlem</param>
    /// <param name="longitude">Boylam</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Hava durumu uyarıları listesi</returns>
    Task<List<WeatherAlert>> GetWeatherAlertsAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detaylı saatlik hava tahmini alır (48 saat)
    /// </summary>
    /// <param name="latitude">Enlem</param>
    /// <param name="longitude">Boylam</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Saatlik tahmin listesi</returns>
    Task<List<HourlyForecast>> GetHourlyForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hava kalitesi indeksini alır
    /// </summary>
    /// <param name="latitude">Enlem</param>
    /// <param name="longitude">Boylam</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Hava kalitesi verisi</returns>
    Task<AirQualityData> GetAirQualityAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}

/// <summary>
/// API kullanım bilgilerini temsil eden sınıf
/// </summary>
public class ApiUsageInfo
{
    /// <summary>
    /// Toplam API çağrı limiti
    /// </summary>
    public int TotalLimit { get; set; }

    /// <summary>
    /// Kullanılan API çağrı sayısı
    /// </summary>
    public int UsedCalls { get; set; }

    /// <summary>
    /// Kalan API çağrı sayısı
    /// </summary>
    public int RemainingCalls => TotalLimit - UsedCalls;

    /// <summary>
    /// Limit sıfırlanma zamanı
    /// </summary>
    public DateTime ResetTime { get; set; }

    /// <summary>
    /// Kullanım yüzdesi
    /// </summary>
    public double UsagePercentage => TotalLimit > 0 ? (double)UsedCalls / TotalLimit * 100 : 0;

    /// <summary>
    /// Limit aşıldı mı
    /// </summary>
    public bool IsLimitExceeded => UsedCalls >= TotalLimit;
}

/// <summary>
/// Hava durumu uyarılarını temsil eden sınıf
/// </summary>
public class WeatherAlert
{
    /// <summary>
    /// Uyarı ID'si
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Uyarı başlığı
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Uyarı açıklaması
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Uyarı seviyesi
    /// </summary>
    public AlertSeverity Severity { get; set; }

    /// <summary>
    /// Uyarının başlangıç zamanı
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Uyarının bitiş zamanı
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Uyarı kaynağı
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Uyarı türü
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Uyarı aktif mi
    /// </summary>
    public bool IsActive => DateTime.Now >= StartTime && DateTime.Now <= EndTime;
}

/// <summary>
/// Uyarı seviye seçenekleri
/// </summary>
public enum AlertSeverity
{
    Minor = 1,      // Küçük
    Moderate = 2,   // Orta
    Severe = 3,     // Ciddi
    Extreme = 4     // Aşırı
}

/// <summary>
/// Saatlik hava tahmini sınıfı
/// </summary>
public class HourlyForecast
{
    /// <summary>
    /// Tahmin zamanı
    /// </summary>
    public DateTime DateTime { get; set; }

    /// <summary>
    /// Sıcaklık (Celsius)
    /// </summary>
    public double Temperature { get; set; }

    /// <summary>
    /// Hissedilen sıcaklık (Celsius)
    /// </summary>
    public double FeelsLike { get; set; }

    /// <summary>
    /// Nem oranı (%)
    /// </summary>
    public int Humidity { get; set; }

    /// <summary>
    /// Rüzgar hızı (m/s)
    /// </summary>
    public double WindSpeed { get; set; }

    /// <summary>
    /// Rüzgar yönü (derece)
    /// </summary>
    public int WindDirection { get; set; }

    /// <summary>
    /// Yağmur ihtimali (%)
    /// </summary>
    public int PrecipitationChance { get; set; }

    /// <summary>
    /// Yağış miktarı (mm)
    /// </summary>
    public double PrecipitationAmount { get; set; }

    /// <summary>
    /// Hava durumu açıklaması
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Hava durumu ikonu
    /// </summary>
    public string IconCode { get; set; } = string.Empty;

    /// <summary>
    /// Bulut kaplama oranı (%)
    /// </summary>
    public int CloudCover { get; set; }

    /// <summary>
    /// UV indeksi
    /// </summary>
    public double UVIndex { get; set; }

    /// <summary>
    /// Görüş mesafesi (km)
    /// </summary>
    public double Visibility { get; set; }
}

/// <summary>
/// Hava kalitesi verilerini temsil eden sınıf
/// </summary>
public class AirQualityData
{
    /// <summary>
    /// Hava kalitesi indeksi (1-5 arası)
    /// 1: İyi, 2: Orta, 3: Hassas için zararlı, 4: Zararlı, 5: Çok zararlı
    /// </summary>
    public int AirQualityIndex { get; set; }

    /// <summary>
    /// Karbon monoksit (μg/m³)
    /// </summary>
    public double CarbonMonoxide { get; set; }

    /// <summary>
    /// Nitrik oksit (μg/m³)
    /// </summary>
    public double NitricOxide { get; set; }

    /// <summary>
    /// Nitrojen dioksit (μg/m³)
    /// </summary>
    public double NitrogenDioxide { get; set; }

    /// <summary>
    /// Ozon (μg/m³)
    /// </summary>
    public double Ozone { get; set; }

    /// <summary>
    /// Kükürt dioksit (μg/m³)
    /// </summary>
    public double SulfurDioxide { get; set; }

    /// <summary>
    /// PM2.5 partikülleri (μg/m³)
    /// </summary>
    public double PM25 { get; set; }

    /// <summary>
    /// PM10 partikülleri (μg/m³)
    /// </summary>
    public double PM10 { get; set; }

    /// <summary>
    /// Amonyak (μg/m³)
    /// </summary>
    public double Ammonia { get; set; }

    /// <summary>
    /// Hava kalitesi açıklaması
    /// </summary>
    public string QualityDescription
    {
        get
        {
            return AirQualityIndex switch
            {
                1 => "İyi",
                2 => "Orta",
                3 => "Hassas gruplar için zararlı",
                4 => "Zararlı",
                5 => "Çok zararlı",
                _ => "Bilinmiyor"
            };
        }
    }

    /// <summary>
    /// Hava kalitesi rengi
    /// </summary>
    public string QualityColor
    {
        get
        {
            return AirQualityIndex switch
            {
                1 => "#4CAF50", // Yeşil - İyi
                2 => "#FFEB3B", // Sarı - Orta
                3 => "#FF9800", // Turuncu - Hassas için zararlı
                4 => "#F44336", // Kırmızı - Zararlı
                5 => "#9C27B0", // Mor - Çok zararlı
                _ => "#9E9E9E"  // Gri - Bilinmiyor
            };
        }
    }
}