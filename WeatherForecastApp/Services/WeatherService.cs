using WeatherForecastApp.Models;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;

namespace WeatherForecastApp.Services;

/// <summary>
/// OpenWeatherMap API kullanarak hava durumu verilerini alan servis sınıfı
/// </summary>
public class WeatherService : IWeatherService, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WeatherService> _logger;
    private readonly IMemoryCache _cache;
    private readonly string _apiKey;
    private readonly string _baseUrl = "https://api.openweathermap.org";
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(10);
    private readonly SemaphoreSlim _semaphore = new(10, 10); // Max 10 concurrent requests

    // Popüler şehirler listesi
    private readonly List<string> _popularCities = new()
    {
        "Istanbul", "Ankara", "Izmir", "Bursa", "Antalya", "Adana", "Konya", "Gaziantep", "Mersin", "Diyarbakir",
        "London", "Paris", "Berlin", "Rome", "Madrid", "Amsterdam", "Vienna", "Prague", "Warsaw", "Budapest",
        "New York", "Los Angeles", "Chicago", "Houston", "Phoenix", "Philadelphia", "San Antonio", "San Diego",
        "Tokyo", "Delhi", "Shanghai", "Sao Paulo", "Mumbai", "Beijing", "Osaka", "Cairo", "Mexico City", "Moscow"
    };

    public WeatherService(HttpClient httpClient, ILogger<WeatherService> logger, IMemoryCache cache)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));

        // API key - gerçek uygulamada configuration'dan alınmalı
        _apiKey = "3249f1d76eb662a3041e3a86aec9cb7b"; // Bu değeri değiştirin!

        // HttpClient yapılandırması
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "WeatherForecastApp/1.0");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    #region Public Methods

    /// <summary>
    /// Şehir adına göre hava durumu verilerini alır
    /// </summary>
    public async Task<WeatherData> GetWeatherAsync(string cityName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cityName))
            throw new ArgumentException("Şehir adı boş olamaz", nameof(cityName));

        cityName = cityName.Trim();
        var cacheKey = $"weather_{cityName.ToLowerInvariant()}";

        // Önbellekten kontrol et
        if (_cache.TryGetValue(cacheKey, out WeatherData? cachedWeather) && cachedWeather != null)
        {
            _logger.LogInformation("Hava durumu verisi önbellekten alındı: {CityName}", cityName);
            return cachedWeather;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("Hava durumu verisi API'dan alınıyor: {CityName}", cityName);

            // Mevcut hava durumu
            var currentWeatherTask = GetCurrentWeatherAsync(cityName, cancellationToken);

            // 5 günlük tahmin
            var forecastTask = GetFiveDayForecastAsync(cityName, cancellationToken);

            // Her ikisini paralel çalıştır
            await Task.WhenAll(currentWeatherTask, forecastTask);

            var currentWeather = await currentWeatherTask;
            var forecast = await forecastTask;

            // Verileri birleştir
            var weatherData = MergeWeatherData(currentWeather, forecast);

            // Önbelleğe kaydet
            CacheWeatherData(cacheKey, weatherData, _cacheExpiration);

            _logger.LogInformation("Hava durumu verisi başarıyla alındı: {CityName}", weatherData.CityName);
            return weatherData;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP hatası: {CityName}", cityName);
            throw new HttpRequestException($"Hava durumu servisi erişilemez: {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON parse hatası: {CityName}", cityName);
            throw new InvalidOperationException($"Hava durumu verisi işlenirken hata oluştu: {ex.Message}", ex);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Koordinatlara göre hava durumu verilerini alır
    /// </summary>
    public async Task<WeatherData> GetWeatherByCoordinatesAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        if (latitude < -90 || latitude > 90)
            throw new ArgumentException("Enlem -90 ile 90 arasında olmalıdır", nameof(latitude));

        if (longitude < -180 || longitude > 180)
            throw new ArgumentException("Boylam -180 ile 180 arasında olmalıdır", nameof(longitude));

        var cacheKey = $"weather_{latitude:F4}_{longitude:F4}";

        // Önbellekten kontrol et
        if (_cache.TryGetValue(cacheKey, out WeatherData? cachedWeather) && cachedWeather != null)
        {
            _logger.LogInformation("Koordinat hava durumu önbellekten alındı: {Lat}, {Lon}", latitude, longitude);
            return cachedWeather;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("Koordinat hava durumu API'dan alınıyor: {Lat}, {Lon}", latitude, longitude);

            // Mevcut hava durumu
            var currentWeatherTask = GetCurrentWeatherByCoordinatesAsync(latitude, longitude, cancellationToken);

            // 5 günlük tahmin
            var forecastTask = GetFiveDayForecastByCoordinatesAsync(latitude, longitude, cancellationToken);

            await Task.WhenAll(currentWeatherTask, forecastTask);

            var currentWeather = await currentWeatherTask;
            var forecast = await forecastTask;

            var weatherData = MergeWeatherData(currentWeather, forecast);

            // Koordinatları güncelle
            weatherData.Latitude = latitude;
            weatherData.Longitude = longitude;

            // Önbelleğe kaydet
            CacheWeatherData(cacheKey, weatherData, _cacheExpiration);

            return weatherData;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Konum arama
    /// </summary>
    public async Task<List<LocationInfo>> SearchLocationsAsync(string query, int limit = 5, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Arama sorgusu boş olamaz", nameof(query));

        if (limit <= 0 || limit > 20)
            throw new ArgumentException("Limit 1-20 arasında olmalıdır", nameof(limit));

        var cacheKey = $"locations_{query.ToLowerInvariant()}_{limit}";

        if (_cache.TryGetValue(cacheKey, out List<LocationInfo>? cachedLocations) && cachedLocations != null)
        {
            return cachedLocations;
        }

        try
        {
            var url = $"/geo/1.0/direct?q={Uri.EscapeDataString(query)}&limit={limit}&appid={_apiKey}";

            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var locationData = JsonConvert.DeserializeObject<dynamic[]>(response) ?? Array.Empty<dynamic>();

            var locations = locationData.Select(ParseLocationInfo).Where(l => l != null).Cast<LocationInfo>().ToList();

            // Önbelleğe kaydet (kısa süre)
            _cache.Set(cacheKey, locations, TimeSpan.FromMinutes(30));

            _logger.LogInformation("Konum arama tamamlandı: {Query} - {Count} sonuç", query, locations.Count);
            return locations;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Konum arama HTTP hatası: {Query}", query);
            throw new HttpRequestException($"Konum arama servisi erişilemez: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Popüler şehirleri döndürür
    /// </summary>
    public async Task<List<string>> GetPopularCitiesAsync()
    {
        return await Task.FromResult(_popularCities.ToList());
    }

    /// <summary>
    /// Kullanıcının mevcut konumuna göre hava durumu alır
    /// </summary>
    public async Task<WeatherData> GetCurrentLocationWeatherAsync(CancellationToken cancellationToken = default)
    {
        // Bu metod gerçek bir uygulamada GPS koordinatlarını alacaktı
        // Demo için İstanbul koordinatlarını kullanıyoruz
        var istanbulLat = 41.0082;
        var istanbulLon = 28.9784;

        _logger.LogWarning("GPS koordinatları alınamadı, varsayılan konum kullanılıyor: İstanbul");

        return await GetWeatherByCoordinatesAsync(istanbulLat, istanbulLon, cancellationToken);
    }

    /// <summary>
    /// Hava durumu verilerini önbelleğe alır
    /// </summary>
    public void CacheWeatherData(string cacheKey, WeatherData weatherData, TimeSpan expiration)
    {
        if (string.IsNullOrWhiteSpace(cacheKey) || weatherData == null)
            return;

        _cache.Set(cacheKey, weatherData, expiration);
    }

    /// <summary>
    /// Önbellekten hava durumu verisini alır
    /// </summary>
    public WeatherData? GetCachedWeatherData(string cacheKey)
    {
        if (string.IsNullOrWhiteSpace(cacheKey))
            return null;

        return _cache.TryGetValue(cacheKey, out WeatherData? cachedData) ? cachedData : null;
    }

    /// <summary>
    /// Önbelleği temizler
    /// </summary>
    public void ClearCache()
    {
        if (_cache is MemoryCache memoryCache)
        {
            memoryCache.Compact(1.0);
        }
        _logger.LogInformation("Önbellek temizlendi");
    }

    /// <summary>
    /// API bağlantısını kontrol eder
    /// </summary>
    public async Task<bool> CheckApiConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/data/2.5/weather?q=London&appid={_apiKey}";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "API bağlantı kontrolü başarısız");
            return false;
        }
    }

    /// <summary>
    /// API kullanım bilgilerini alır
    /// </summary>
    public async Task<ApiUsageInfo> GetApiUsageAsync()
    {
        // OpenWeatherMap Free Plan limitleri
        return await Task.FromResult(new ApiUsageInfo
        {
            TotalLimit = 1000, // Günlük limit
            UsedCalls = 0, // Bu bilgi gerçek API'dan alınmalı
            ResetTime = DateTime.Today.AddDays(1)
        });
    }

    /// <summary>
    /// Hava durumu uyarılarını alır
    /// </summary>
    public async Task<List<WeatherAlert>> GetWeatherAlertsAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/data/2.5/onecall?lat={latitude.ToString(CultureInfo.InvariantCulture)}&lon={longitude.ToString(CultureInfo.InvariantCulture)}&appid={_apiKey}";

            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var data = JsonConvert.DeserializeObject<dynamic>(response);

            var alerts = new List<WeatherAlert>();

            if (data?.alerts != null)
            {
                foreach (var alert in data.alerts)
                {
                    alerts.Add(ParseWeatherAlert(alert));
                }
            }

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hava durumu uyarıları alınamadı");
            return new List<WeatherAlert>();
        }
    }

    /// <summary>
    /// Saatlik hava tahmini alır
    /// </summary>
    public async Task<List<HourlyForecast>> GetHourlyForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/data/2.5/onecall?lat={latitude.ToString(CultureInfo.InvariantCulture)}&lon={longitude.ToString(CultureInfo.InvariantCulture)}&appid={_apiKey}&units=metric";

            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var data = JsonConvert.DeserializeObject<dynamic>(response);

            var hourlyForecasts = new List<HourlyForecast>();

            if (data?.hourly != null)
            {
                foreach (var hour in data.hourly)
                {
                    hourlyForecasts.Add(ParseHourlyForecast(hour));
                }
            }

            return hourlyForecasts.Take(48).ToList(); // 48 saatlik tahmin
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saatlik tahmin alınamadı");
            return new List<HourlyForecast>();
        }
    }

    /// <summary>
    /// Hava kalitesi verilerini alır
    /// </summary>
    public async Task<AirQualityData> GetAirQualityAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/data/2.5/air_pollution?lat={latitude.ToString(CultureInfo.InvariantCulture)}&lon={longitude.ToString(CultureInfo.InvariantCulture)}&appid={_apiKey}";

            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var data = JsonConvert.DeserializeObject<dynamic>(response);

            return ParseAirQualityData(data?.list?[0]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hava kalitesi verisi alınamadı");
            return new AirQualityData();
        }
    }

    #endregion

    #region Private Helper Methods

    /// <summary>
    /// Mevcut hava durumunu alır (şehir adıyla)
    /// </summary>
    private async Task<WeatherData> GetCurrentWeatherAsync(string cityName, CancellationToken cancellationToken)
    {
        var url = $"/data/2.5/weather?q={Uri.EscapeDataString(cityName)}&appid={_apiKey}&units=metric&lang=tr";

        var response = await _httpClient.GetStringAsync(url, cancellationToken);
        var data = JsonConvert.DeserializeObject<dynamic>(response);

        return ParseCurrentWeatherData(data);
    }

    /// <summary>
    /// Mevcut hava durumunu alır (koordinatlarla)
    /// </summary>
    private async Task<WeatherData> GetCurrentWeatherByCoordinatesAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"/data/2.5/weather?lat={latitude.ToString(CultureInfo.InvariantCulture)}&lon={longitude.ToString(CultureInfo.InvariantCulture)}&appid={_apiKey}&units=metric&lang=tr";

        var response = await _httpClient.GetStringAsync(url, cancellationToken);
        var data = JsonConvert.DeserializeObject<dynamic>(response);

        return ParseCurrentWeatherData(data);
    }

    /// <summary>
    /// 5 günlük tahmini alır (şehir adıyla)
    /// </summary>
    private async Task<List<ForecastItem>> GetFiveDayForecastAsync(string cityName, CancellationToken cancellationToken)
    {
        var url = $"/data/2.5/forecast?q={Uri.EscapeDataString(cityName)}&appid={_apiKey}&units=metric&lang=tr";

        var response = await _httpClient.GetStringAsync(url, cancellationToken);
        var data = JsonConvert.DeserializeObject<dynamic>(response);

        return ParseForecastData(data);
    }

    /// <summary>
    /// 5 günlük tahmini alır (koordinatlarla)
    /// </summary>
    private async Task<List<ForecastItem>> GetFiveDayForecastByCoordinatesAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"/data/2.5/forecast?lat={latitude.ToString(CultureInfo.InvariantCulture)}&lon={longitude.ToString(CultureInfo.InvariantCulture)}&appid={_apiKey}&units=metric&lang=tr";

        var response = await _httpClient.GetStringAsync(url, cancellationToken);
        var data = JsonConvert.DeserializeObject<dynamic>(response);

        return ParseForecastData(data);
    }

    /// <summary>
    /// Mevcut hava durumu verisini parse eder
    /// </summary>
    private static WeatherData ParseCurrentWeatherData(dynamic data)
    {
        if (data == null) throw new InvalidOperationException("API'dan veri alınamadı");

        return new WeatherData
        {
            CityName = data.name ?? "Bilinmiyor",
            Country = data.sys?.country ?? "Bilinmiyor",
            Temperature = (double)(data.main?.temp ?? 0),
            FeelsLike = (double)(data.main?.feels_like ?? 0),
            Description = CapitalizeFirst((string)(data.weather?[0]?.description ?? "Bilinmiyor")),
            IconCode = data.weather?[0]?.icon ?? "01d",
            Humidity = (int)(data.main?.humidity ?? 0),
            WindSpeed = (double)(data.wind?.speed ?? 0),
            Pressure = (int)(data.main?.pressure ?? 0),
            Visibility = ((double)(data.visibility ?? 0)) / 1000.0, // Convert to km
            CloudCover = (int)(data.clouds?.all ?? 0),
            DateTime = DateTime.Now,
            Sunrise = DateTimeOffset.FromUnixTimeSeconds((long)(data.sys?.sunrise ?? 0)).DateTime.ToLocalTime(),
            Sunset = DateTimeOffset.FromUnixTimeSeconds((long)(data.sys?.sunset ?? 0)).DateTime.ToLocalTime(),
            Latitude = (double)(data.coord?.lat ?? 0),
            Longitude = (double)(data.coord?.lon ?? 0),
            WindDirection = (int)(data.wind?.deg ?? 0),
            DewPoint = CalculateDewPoint((double)(data.main?.temp ?? 0), (int)(data.main?.humidity ?? 0)),
            UVIndex = 0 // Bu bilgi ayrı API çağrısı gerektirir
        };
    }

    /// <summary>
    /// Tahmin verisini parse eder
    /// </summary>
    private static List<ForecastItem> ParseForecastData(dynamic data)
    {
        if (data?.list == null) return new List<ForecastItem>();

        var forecastItems = new List<ForecastItem>();
        var dailyForecasts = new Dictionary<string, List<dynamic>>();

        // Günlük verileri grupla
        foreach (var item in data.list)
        {
            var dateTime = DateTimeOffset.FromUnixTimeSeconds((long)item.dt).DateTime.ToLocalTime();
            var dateKey = dateTime.ToString("yyyy-MM-dd");

            if (!dailyForecasts.ContainsKey(dateKey))
                dailyForecasts[dateKey] = new List<dynamic>();

            dailyForecasts[dateKey].Add(item);
        }

        // Her gün için ortalama değerleri hesapla
        foreach (var day in dailyForecasts.Take(5))
        {
            var dayData = day.Value;
            var date = DateTime.Parse(day.Key);

            // Gün ortası verilerini al (12:00 civarı)
            var noonItem = dayData.OrderBy(x => Math.Abs(
                DateTimeOffset.FromUnixTimeSeconds((long)x.dt).Hour - 12
            )).First();

            forecastItems.Add(new ForecastItem
            {
                Date = date,
                MaxTemp = dayData.Max(x => (double)x.main.temp_max),
                MinTemp = dayData.Min(x => (double)x.main.temp_min),
                Description = CapitalizeFirst((string)noonItem.weather[0].description),
                IconCode = noonItem.weather[0].icon,
                Humidity = (int)noonItem.main.humidity,
                WindSpeed = (double)noonItem.wind.speed,
                PrecipitationChance = (int)((double)(noonItem.pop ?? 0) * 100),
                PrecipitationAmount = (double)(noonItem.rain?["3h"] ?? noonItem.snow?["3h"] ?? 0),
                Pressure = (int)noonItem.main.pressure,
                CloudCover = (int)noonItem.clouds.all,
                UVIndex = 0, // Ayrı API çağrısı gerekli
                WindDirection = (int)noonItem.wind.deg,
                SnowAmount = (double)(noonItem.snow?["3h"] ?? 0),
                Sunrise = DateTime.MinValue, // Ayrı hesaplama gerekli
                Sunset = DateTime.MinValue,
                Category = GetWeatherCategory((string)noonItem.weather[0].main)
            });
        }

        return forecastItems;
    }

    /// <summary>
    /// Konum bilgisini parse eder
    /// </summary>
    private static LocationInfo? ParseLocationInfo(dynamic locationData)
    {
        if (locationData == null) return null;

        try
        {
            return new LocationInfo
            {
                Name = locationData.name ?? "Bilinmiyor",
                Country = locationData.country ?? "Bilinmiyor",
                CountryCode = locationData.country ?? "",
                State = locationData.state ?? "",
                Lat = (double)(locationData.lat ?? 0),
                Lon = (double)(locationData.lon ?? 0)
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Hava durumu uyarısını parse eder
    /// </summary>
    private static WeatherAlert ParseWeatherAlert(dynamic alertData)
    {
        return new WeatherAlert
        {
            Id = alertData?.sender_name ?? Guid.NewGuid().ToString(),
            Title = alertData?.@event ?? "Hava Durumu Uyarısı",
            Description = alertData?.description ?? "",
            StartTime = DateTimeOffset.FromUnixTimeSeconds((long)(alertData?.start ?? 0)).DateTime.ToLocalTime(),
            EndTime = DateTimeOffset.FromUnixTimeSeconds((long)(alertData?.end ?? 0)).DateTime.ToLocalTime(),
            Source = alertData?.sender_name ?? "Bilinmiyor",
            EventType = alertData?.@event ?? "Genel",
            Severity = AlertSeverity.Moderate
        };
    }

    /// <summary>
    /// Saatlik tahmini parse eder
    /// </summary>
    private static HourlyForecast ParseHourlyForecast(dynamic hourData)
    {
        return new HourlyForecast
        {
            DateTime = DateTimeOffset.FromUnixTimeSeconds((long)hourData.dt).DateTime.ToLocalTime(),
            Temperature = (double)hourData.temp,
            FeelsLike = (double)hourData.feels_like,
            Humidity = (int)hourData.humidity,
            WindSpeed = (double)hourData.wind_speed,
            WindDirection = (int)(hourData.wind_deg ?? 0),
            PrecipitationChance = (int)((double)(hourData.pop ?? 0) * 100),
            PrecipitationAmount = (double)(hourData.rain?["1h"] ?? hourData.snow?["1h"] ?? 0),
            Description = CapitalizeFirst((string)hourData.weather[0].description),
            IconCode = hourData.weather[0].icon,
            CloudCover = (int)hourData.clouds,
            UVIndex = (double)(hourData.uvi ?? 0),
            Visibility = ((double)(hourData.visibility ?? 10000)) / 1000.0
        };
    }

    /// <summary>
    /// Hava kalitesi verisini parse eder
    /// </summary>
    private static AirQualityData ParseAirQualityData(dynamic airData)
    {
        if (airData == null) return new AirQualityData();

        return new AirQualityData
        {
            AirQualityIndex = (int)(airData.main?.aqi ?? 1),
            CarbonMonoxide = (double)(airData.components?.co ?? 0),
            NitricOxide = (double)(airData.components?.no ?? 0),
            NitrogenDioxide = (double)(airData.components?.no2 ?? 0),
            Ozone = (double)(airData.components?.o3 ?? 0),
            SulfurDioxide = (double)(airData.components?.so2 ?? 0),
            PM25 = (double)(airData.components?.pm2_5 ?? 0),
            PM10 = (double)(airData.components?.pm10 ?? 0),
            Ammonia = (double)(airData.components?.nh3 ?? 0)
        };
    }

    /// <summary>
    /// Hava durumu ve tahmin verilerini birleştirir
    /// </summary>
    private static WeatherData MergeWeatherData(WeatherData currentWeather, List<ForecastItem> forecast)
    {
        currentWeather.FiveDayForecast = forecast;
        return currentWeather;
    }

    /// <summary>
    /// Hava durumu kategorisini belirler
    /// </summary>
    private static WeatherCategory GetWeatherCategory(string weatherMain)
    {
        return weatherMain?.ToLowerInvariant() switch
        {
            "clear" => WeatherCategory.Clear,
            "clouds" => WeatherCategory.Clouds,
            "rain" => WeatherCategory.Rain,
            "drizzle" => WeatherCategory.Drizzle,
            "thunderstorm" => WeatherCategory.Thunderstorm,
            "snow" => WeatherCategory.Snow,
            "mist" => WeatherCategory.Mist,
            "fog" => WeatherCategory.Fog,
            "haze" => WeatherCategory.Haze,
            "dust" => WeatherCategory.Dust,
            "sand" => WeatherCategory.Sand,
            "ash" => WeatherCategory.Ash,
            "squall" => WeatherCategory.Squall,
            "tornado" => WeatherCategory.Tornado,
            _ => WeatherCategory.Clear
        };
    }

    /// <summary>
    /// Çiğ noktasını hesaplar
    /// </summary>
    private static double CalculateDewPoint(double temperature, int humidity)
    {
        var a = 17.27;
        var b = 237.7;
        var alpha = ((a * temperature) / (b + temperature)) + Math.Log(humidity / 100.0);
        return (b * alpha) / (a - alpha);
    }

    /// <summary>
    /// Metni büyük harfle başlatır
    /// </summary>
    private static string CapitalizeFirst(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        return char.ToUpperInvariant(text[0]) + text[1..].ToLowerInvariant();
    }

    #endregion

    #region IDisposable

    /// <summary>
    /// Kaynakları temizler
    /// </summary>
    public void Dispose()
    {
        _semaphore?.Dispose();
        _httpClient?.Dispose();
        GC.SuppressFinalize(this);
    }

    #endregion
}