using WeatherForecastApp.Models;
using WeatherForecastApp.Services;
using WeatherForecastApp.ViewModels.Commands;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Windows;

namespace WeatherForecastApp.ViewModels;

/// <summary>
/// Ana pencere için ViewModel sınıfı
/// Hava durumu verilerini ve UI etkileşimlerini yönetir
/// </summary>
public class MainViewModel : BaseViewModel
{
    private readonly IWeatherService _weatherService;
    private WeatherData? _currentWeather;
    private string _searchText = string.Empty;
    private bool _isCelsius = true;
    private LocationInfo? _selectedLocation;
    private string _currentCity = "İstanbul";
    private DateTime _lastUpdated;
    private CancellationTokenSource? _searchCancellationToken;

    public MainViewModel(IWeatherService weatherService)
    {
        _weatherService = weatherService;
        _lastUpdated = DateTime.Now;

        // Commands
        SearchCommand = new AsyncRelayCommand(SearchWeatherAsync, CanSearch);
        RefreshCommand = new AsyncRelayCommand(RefreshWeatherAsync, CanRefresh);
        ToggleUnitCommand = new RelayCommand(ToggleTemperatureUnit);
        ClearSearchCommand = new RelayCommand(ClearSearch, () => !string.IsNullOrWhiteSpace(SearchText));
        LoadDefaultCommand = new AsyncRelayCommand(LoadDefaultWeatherAsync);

        // Collections
        RecentSearches = new ObservableCollection<string>();
        SuggestedLocations = new ObservableCollection<LocationInfo>();

        // Default şehir için veri yükle
        _ = Task.Run(LoadDefaultWeatherAsync);
    }

    #region Properties

    /// <summary>
    /// Mevcut hava durumu verisi
    /// </summary>
    public WeatherData? CurrentWeather
    {
        get => _currentWeather;
        private set => SetProperty(ref _currentWeather, value);
    }

    /// <summary>
    /// Arama metni
    /// </summary>
    [StringLength(100, ErrorMessage = "Arama metni 100 karakterden fazla olamaz")]
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnSearchTextChanged();
            }
        }
    }

    /// <summary>
    /// Sıcaklık birimi (true: Celsius, false: Fahrenheit)
    /// </summary>
    public bool IsCelsius
    {
        get => _isCelsius;
        set => SetProperty(ref _isCelsius, value);
    }

    /// <summary>
    /// Seçilen konum
    /// </summary>
    public LocationInfo? SelectedLocation
    {
        get => _selectedLocation;
        set => SetProperty(ref _selectedLocation, value);
    }

    /// <summary>
    /// Mevcut şehir adı
    /// </summary>
    public string CurrentCity
    {
        get => _currentCity;
        private set => SetProperty(ref _currentCity, value);
    }

    /// <summary>
    /// Son güncelleme zamanı
    /// </summary>
    public DateTime LastUpdated
    {
        get => _lastUpdated;
        private set => SetProperty(ref _lastUpdated, value);
    }

    /// <summary>
    /// Son arama listesi
    /// </summary>
    public ObservableCollection<string> RecentSearches { get; }

    /// <summary>
    /// Önerilen konumlar
    /// </summary>
    public ObservableCollection<LocationInfo> SuggestedLocations { get; }

    #endregion

    #region Computed Properties

    /// <summary>
    /// Sıcaklık birimi metni
    /// </summary>
    public string TemperatureUnit => IsCelsius ? "°C" : "°F";

    /// <summary>
    /// Rüzgar hızı birimi metni
    /// </summary>
    public string WindSpeedUnit => "m/s";

    /// <summary>
    /// Son güncelleme metni
    /// </summary>
    public string LastUpdatedText
    {
        get
        {
            var timeDifference = DateTime.Now - LastUpdated;
            return timeDifference.TotalMinutes switch
            {
                < 1 => "Az önce güncellendi",
                < 60 => $"{(int)timeDifference.TotalMinutes} dakika önce",
                < 1440 => $"{(int)timeDifference.TotalHours} saat önce",
                _ => LastUpdated.ToString("dd.MM.yyyy HH:mm")
            };
        }
    }

    /// <summary>
    /// Hava durumu yüklü mü
    /// </summary>
    public bool HasWeatherData => CurrentWeather != null;

    /// <summary>
    /// Hava durumu simgesi yolu
    /// </summary>
    public string WeatherIconPath
    {
        get
        {
            if (CurrentWeather?.IconCode == null) return string.Empty;
            return $"https://openweathermap.org/img/wn/{CurrentWeather.IconCode}@4x.png";
        }
    }

    /// <summary>
    /// Mevcut sıcaklık (birime göre)
    /// </summary>
    public double DisplayTemperature
    {
        get
        {
            if (CurrentWeather == null) return 0;
            return ConvertTemperature(CurrentWeather.Temperature);
        }
    }

    /// <summary>
    /// Hissedilen sıcaklık (birime göre)
    /// </summary>
    public double DisplayFeelsLike
    {
        get
        {
            if (CurrentWeather == null) return 0;
            return ConvertTemperature(CurrentWeather.FeelsLike);
        }
    }

    #endregion

    #region Commands

    /// <summary>
    /// Arama komutu
    /// </summary>
    public AsyncRelayCommand SearchCommand { get; }

    /// <summary>
    /// Yenileme komutu
    /// </summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Sıcaklık birimi değiştirme komutu
    /// </summary>
    public RelayCommand ToggleUnitCommand { get; }

    /// <summary>
    /// Aramayı temizleme komutu
    /// </summary>
    public RelayCommand ClearSearchCommand { get; }

    /// <summary>
    /// Varsayılan veri yükleme komutu
    /// </summary>
    public AsyncRelayCommand LoadDefaultCommand { get; }

    #endregion

    #region Command Methods

    /// <summary>
    /// Hava durumu arama işlemi
    /// </summary>
    private async Task SearchWeatherAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return;

        await ExecuteAsync(
            async () => await SearchWeatherAsync(SearchText.Trim()),
            $"{SearchText} için hava durumu aranıyor...",
            "Hava durumu başarıyla güncellendi."
        );
    }

    /// <summary>
    /// Belirtilen şehir için hava durumu arama
    /// </summary>
    /// <param name="cityName">Şehir adı</param>
    private async Task SearchWeatherAsync(string cityName)
    {
        try
        {
            var weather = await _weatherService.GetWeatherAsync(cityName);

            Application.Current.Dispatcher.Invoke(() =>
            {
                CurrentWeather = weather;
                CurrentCity = weather.CityName;
                LastUpdated = DateTime.Now;

                // Son aramalar listesine ekle
                AddToRecentSearches(cityName);

                // Computed properties güncelle
                OnPropertiesChanged(
                    nameof(HasWeatherData),
                    nameof(WeatherIconPath),
                    nameof(DisplayTemperature),
                    nameof(DisplayFeelsLike),
                    nameof(LastUpdatedText)
                );
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Hava durumu alınamadı: {ex.Message}";
        }
    }

    /// <summary>
    /// Hava durumu yenileme işlemi
    /// </summary>
    private async Task RefreshWeatherAsync()
    {
        if (CurrentWeather == null) return;

        await ExecuteAsync(
            async () => await SearchWeatherAsync(CurrentWeather.CityName),
            "Hava durumu yenileniyor...",
            "Hava durumu başarıyla yenilendi.",
            true
        );
    }

    /// <summary>
    /// Varsayılan şehir için veri yükleme
    /// </summary>
    private async Task LoadDefaultWeatherAsync()
    {
        await ExecuteAsync(
            async () => await SearchWeatherAsync("İstanbul"),
            "Varsayılan hava durumu yükleniyor..."
        );
    }

    /// <summary>
    /// Sıcaklık birimini değiştir
    /// </summary>
    private void ToggleTemperatureUnit()
    {
        IsCelsius = !IsCelsius;

        // Sıcaklık değerlerini güncelle
        OnPropertiesChanged(
            nameof(TemperatureUnit),
            nameof(DisplayTemperature),
            nameof(DisplayFeelsLike)
        );

        StatusMessage = $"Sıcaklık birimi {(IsCelsius ? "Celsius" : "Fahrenheit")} olarak değiştirildi.";

        // Mesajı 2 saniye sonra temizle
        _ = Task.Delay(2000).ContinueWith(_ => StatusMessage = string.Empty);
    }

    /// <summary>
    /// Arama metnini temizle
    /// </summary>
    private void ClearSearch()
    {
        SearchText = string.Empty;
        SuggestedLocations.Clear();
        _searchCancellationToken?.Cancel();
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Sıcaklık değerini birime göre dönüştür
    /// </summary>
    /// <param name="celsius">Celsius cinsinden sıcaklık</param>
    /// <returns>Dönüştürülmüş sıcaklık</returns>
    public double ConvertTemperature(double celsius)
    {
        return IsCelsius ? celsius : (celsius * 9 / 5) + 32;
    }

    /// <summary>
    /// Son aramalar listesine ekle
    /// </summary>
    /// <param name="cityName">Şehir adı</param>
    private void AddToRecentSearches(string cityName)
    {
        // Varsa listeden çıkar
        if (RecentSearches.Contains(cityName))
        {
            RecentSearches.Remove(cityName);
        }

        // Başa ekle
        RecentSearches.Insert(0, cityName);

        // En fazla 10 arama tut
        while (RecentSearches.Count > 10)
        {
            RecentSearches.RemoveAt(RecentSearches.Count - 1);
        }
    }

    /// <summary>
    /// Arama metni değiştiğinde konum önerileri getir
    /// </summary>
    private async void OnSearchTextChanged()
    {
        // Önceki aramayı iptal et
        _searchCancellationToken?.Cancel();
        _searchCancellationToken = new CancellationTokenSource();

        var cancellationToken = _searchCancellationToken.Token;

        if (string.IsNullOrWhiteSpace(SearchText) || SearchText.Length < 2)
        {
            SuggestedLocations.Clear();
            return;
        }

        try
        {
            // 500ms bekle (debouncing)
            await Task.Delay(500, cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return;

            // Konum önerilerini getir
            var locations = await _weatherService.SearchLocationsAsync(SearchText);

            if (!cancellationToken.IsCancellationRequested)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    SuggestedLocations.Clear();
                    foreach (var location in locations.Take(5))
                    {
                        SuggestedLocations.Add(location);
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
        catch (Exception ex)
        {
            // Log error but don't show to user
            System.Diagnostics.Debug.WriteLine($"Location search error: {ex.Message}");
        }
    }

    /// <summary>
    /// Arama yapılabilir mi kontrol et
    /// </summary>
    /// <returns>Arama yapılabilirse true</returns>
    private bool CanSearch()
    {
        return !IsLoading && !string.IsNullOrWhiteSpace(SearchText) && SearchText.Length >= 2;
    }

    /// <summary>
    /// Yenileme yapılabilir mi kontrol et
    /// </summary>
    /// <returns>Yenileme yapılabilirse true</returns>
    private bool CanRefresh()
    {
        return !IsLoading && CurrentWeather != null;
    }

    /// <summary>
    /// UV indeksi rengini döndür
    /// </summary>
    /// <param name="uvIndex">UV indeksi</param>
    /// <returns>Renk kodu</returns>
    public string GetUVIndexColor(double uvIndex)
    {
        return uvIndex switch
        {
            <= 2 => "#4CAF50",      // Yeşil - Düşük
            <= 5 => "#FFEB3B",      // Sarı - Orta
            <= 7 => "#FF9800",      // Turuncu - Yüksek
            <= 10 => "#F44336",     // Kırmızı - Çok Yüksek
            _ => "#9C27B0"          // Mor - Aşırı
        };
    }

    /// <summary>
    /// Hava kalitesi rengini döndür
    /// </summary>
    /// <param name="quality">Hava kalitesi</param>
    /// <returns>Renk kodu</returns>
    public string GetWeatherQualityColor(string quality)
    {
        return quality switch
        {
            "Mükemmel" => "#4CAF50",    // Yeşil
            "İyi" => "#8BC34A",         // Açık yeşil
            "Orta" => "#FFEB3B",        // Sarı
            "Kötü" => "#FF9800",        // Turuncu
            "Çok Kötü" => "#F44336",    // Kırmızı
            _ => "#9E9E9E"              // Gri
        };
    }

    /// <summary>
    /// Nem seviyesi rengini döndür
    /// </summary>
    /// <param name="humidity">Nem oranı</param>
    /// <returns>Renk kodu</returns>
    public string GetHumidityColor(int humidity)
    {
        return humidity switch
        {
            < 30 => "#FF5722",          // Kırmızı - Çok kuru
            < 40 => "#FF9800",          // Turuncu - Kuru
            < 70 => "#4CAF50",          // Yeşil - İdeal
            < 80 => "#2196F3",          // Mavi - Nemli
            _ => "#3F51B5"              // Koyu mavi - Çok nemli
        };
    }

    #endregion

    #region Lifecycle

    /// <summary>
    /// ViewModel kaynakları temizle
    /// </summary>
    public override void Dispose()
    {
        _searchCancellationToken?.Cancel();
        _searchCancellationToken?.Dispose();

        RecentSearches?.Clear();
        SuggestedLocations?.Clear();

        base.Dispose();
    }

    #endregion
}