using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Runtime.CompilerServices;

namespace WeatherForecastApp.ViewModels;

/// <summary>
/// Tüm ViewModel sınıfları için temel sınıf
/// INotifyPropertyChanged ve validation desteği sağlar
/// </summary>
public abstract class BaseViewModel : INotifyPropertyChanged, IDataErrorInfo
{
    private readonly Dictionary<string, List<string>> _errors = new();
    private bool _isLoading;
    private string _statusMessage = string.Empty;

    #region INotifyPropertyChanged Implementation

    /// <summary>
    /// Property değeri değiştiğinde tetiklenen event
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Property değişikliğini bildirir
    /// </summary>
    /// <param name="propertyName">Değişen property adı</param>
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Property değerini günceller ve gerekirse PropertyChanged event'ini tetikler
    /// </summary>
    /// <typeparam name="T">Property tipi</typeparam>
    /// <param name="field">Backing field referansı</param>
    /// <param name="value">Yeni değer</param>
    /// <param name="propertyName">Property adı (otomatik)</param>
    /// <returns>Değer değiştiyse true, yoksa false</returns>
    protected virtual bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);

        // Validation kontrolü
        if (!string.IsNullOrEmpty(propertyName))
        {
            ValidateProperty(value, propertyName);
        }

        return true;
    }

    /// <summary>
    /// Birden fazla property değişikliğini bildirir
    /// </summary>
    /// <param name="propertyNames">Değişen property adları</param>
    protected void OnPropertiesChanged(params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            OnPropertyChanged(propertyName);
        }
    }

    #endregion

    #region Common Properties

    /// <summary>
    /// ViewModel'in yükleme durumunu belirtir
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    /// <summary>
    /// Durum mesajı (başarı, hata vb.)
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// ViewModel'de hata olup olmadığını belirtir
    /// </summary>
    public bool HasErrors => _errors.Any(x => x.Value.Count > 0);

    /// <summary>
    /// Tüm validation hatalarının listesi
    /// </summary>
    public IEnumerable<string> AllErrors => _errors.Values.SelectMany(x => x);

    #endregion

    #region Validation

    /// <summary>
    /// Tek bir property'yi validate eder
    /// </summary>
    /// <param name="value">Property değeri</param>
    /// <param name="propertyName">Property adı</param>
    protected virtual void ValidateProperty(object? value, string propertyName)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(this) { MemberName = propertyName };

        Validator.TryValidateProperty(value, validationContext, validationResults);

        SetErrors(propertyName, validationResults.Select(x => x.ErrorMessage ?? string.Empty));
    }

    /// <summary>
    /// Tüm property'leri validate eder
    /// </summary>
    protected virtual void ValidateAll()
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(this);

        Validator.TryValidateObject(this, validationContext, validationResults, true);

        // Tüm hataları temizle
        _errors.Clear();

        // Yeni hataları ekle
        foreach (var result in validationResults)
        {
            foreach (var memberName in result.MemberNames)
            {
                SetErrors(memberName, new[] { result.ErrorMessage ?? string.Empty });
            }
        }

        OnPropertyChanged(nameof(HasErrors));
    }

    /// <summary>
    /// Belirtilen property için hataları ayarlar
    /// </summary>
    /// <param name="propertyName">Property adı</param>
    /// <param name="errors">Hata listesi</param>
    protected void SetErrors(string propertyName, IEnumerable<string> errors)
    {
        var errorList = errors.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();

        if (errorList.Count > 0)
        {
            _errors[propertyName] = errorList;
        }
        else
        {
            _errors.Remove(propertyName);
        }

        OnPropertyChanged(nameof(HasErrors));
        OnErrorsChanged(propertyName);
    }

    /// <summary>
    /// Belirtilen property için hataları temizler
    /// </summary>
    /// <param name="propertyName">Property adı</param>
    protected void ClearErrors(string propertyName)
    {
        if (_errors.Remove(propertyName))
        {
            OnPropertyChanged(nameof(HasErrors));
            OnErrorsChanged(propertyName);
        }
    }

    /// <summary>
    /// Tüm hataları temizler
    /// </summary>
    protected void ClearAllErrors()
    {
        var propertyNames = _errors.Keys.ToArray();
        _errors.Clear();

        OnPropertyChanged(nameof(HasErrors));

        foreach (var propertyName in propertyNames)
        {
            OnErrorsChanged(propertyName);
        }
    }

    /// <summary>
    /// Belirtilen property için hataları döndürür
    /// </summary>
    /// <param name="propertyName">Property adı</param>
    /// <returns>Hata listesi</returns>
    public IEnumerable<string> GetErrors(string propertyName)
    {
        return _errors.TryGetValue(propertyName, out var errors) ? errors : Enumerable.Empty<string>();
    }

    #endregion

    #region IDataErrorInfo Implementation

    /// <summary>
    /// Nesne düzeyinde hata mesajı
    /// </summary>
    public string Error => HasErrors ? string.Join(Environment.NewLine, AllErrors) : string.Empty;

    /// <summary>
    /// Belirtilen property için hata mesajı
    /// </summary>
    /// <param name="columnName">Property adı</param>
    /// <returns>Hata mesajı</returns>
    public string this[string columnName] => GetErrors(columnName).FirstOrDefault() ?? string.Empty;

    #endregion

    #region Events

    /// <summary>
    /// Hata durumu değiştiğinde tetiklenen event
    /// </summary>
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>
    /// Hata durumu değişikliğini bildirir
    /// </summary>
    /// <param name="propertyName">Property adı</param>
    protected virtual void OnErrorsChanged(string propertyName)
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Async işlem yapar ve loading durumunu yönetir
    /// </summary>
    /// <param name="asyncAction">Async işlem</param>
    /// <param name="loadingMessage">Loading mesajı</param>
    /// <param name="successMessage">Başarı mesajı</param>
    /// <param name="showSuccessMessage">Başarı mesajı gösterilsin mi</param>
    protected async Task ExecuteAsync(Func<Task> asyncAction,
        string loadingMessage = "İşlem yapılıyor...",
        string successMessage = "İşlem başarıyla tamamlandı.",
        bool showSuccessMessage = false)
    {
        try
        {
            IsLoading = true;
            StatusMessage = loadingMessage;
            ClearAllErrors();

            await asyncAction();

            if (showSuccessMessage)
            {
                StatusMessage = successMessage;
            }
            else
            {
                StatusMessage = string.Empty;
            }
        }
        catch (ValidationException validationEx)
        {
            StatusMessage = $"Doğrulama hatası: {validationEx.Message}";
        }
        catch (InvalidOperationException operationEx)
        {
            StatusMessage = $"İşlem hatası: {operationEx.Message}";
        }
        catch (HttpRequestException httpEx)
        {
            StatusMessage = $"Ağ hatası: {httpEx.Message}";
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "İşlem iptal edildi.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Beklenmeyen hata: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Async işlem yapar, sonuç döndürür ve loading durumunu yönetir
    /// </summary>
    /// <typeparam name="T">Dönüş tipi</typeparam>
    /// <param name="asyncFunc">Async fonksiyon</param>
    /// <param name="loadingMessage">Loading mesajı</param>
    /// <param name="successMessage">Başarı mesajı</param>
    /// <param name="showSuccessMessage">Başarı mesajı gösterilsin mi</param>
    /// <returns>İşlem sonucu</returns>
    protected async Task<T?> ExecuteAsync<T>(Func<Task<T>> asyncFunc,
        string loadingMessage = "İşlem yapılıyor...",
        string successMessage = "İşlem başarıyla tamamlandı.",
        bool showSuccessMessage = false)
    {
        try
        {
            IsLoading = true;
            StatusMessage = loadingMessage;
            ClearAllErrors();

            var result = await asyncFunc();

            if (showSuccessMessage)
            {
                StatusMessage = successMessage;
            }
            else
            {
                StatusMessage = string.Empty;
            }

            return result;
        }
        catch (ValidationException validationEx)
        {
            StatusMessage = $"Doğrulama hatası: {validationEx.Message}";
            return default;
        }
        catch (InvalidOperationException operationEx)
        {
            StatusMessage = $"İşlem hatası: {operationEx.Message}";
            return default;
        }
        catch (HttpRequestException httpEx)
        {
            StatusMessage = $"Ağ hatası: {httpEx.Message}";
            return default;
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "İşlem iptal edildi.";
            return default;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Beklenmeyen hata: {ex.Message}";
            return default;
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Delay ile beraber işlem yapar (debouncing için)
    /// </summary>
    /// <param name="asyncAction">Async işlem</param>
    /// <param name="delayMilliseconds">Gecikme süresi (ms)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    protected async Task ExecuteWithDelayAsync(Func<Task> asyncAction,
        int delayMilliseconds = 300,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await Task.Delay(delayMilliseconds, cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                await asyncAction();
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
    }

    #endregion

    #region Disposal

    /// <summary>
    /// ViewModel kaynakları temizler
    /// </summary>
    public virtual void Dispose()
    {
        ClearAllErrors();
        StatusMessage = string.Empty;
    }

    #endregion
}

/// <summary>
/// Data validation hataları için EventArgs sınıfı
/// </summary>
public class DataErrorsChangedEventArgs : EventArgs
{
    public string PropertyName { get; }

    public DataErrorsChangedEventArgs(string propertyName)
    {
        PropertyName = propertyName;
    }
}