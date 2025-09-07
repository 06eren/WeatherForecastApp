using System.Windows.Input;

namespace WeatherForecastApp.ViewModels.Commands;

/// <summary>
/// ICommand arayüzünün basit implementasyonu
/// MVVM pattern'de View'dan ViewModel'daki metodları çağırmak için kullanılır
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Predicate<object?>? _canExecute;

    /// <summary>
    /// RelayCommand constructor
    /// </summary>
    /// <param name="execute">Çalıştırılacak method</param>
    /// <param name="canExecute">Command'ın çalışıp çalışamayacağını belirten method (opsiyonel)</param>
    public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Parametresiz action için RelayCommand constructor
    /// </summary>
    /// <param name="execute">Çalıştırılacak parametresiz method</param>
    /// <param name="canExecute">Command'ın çalışıp çalışamayacağını belirten method (opsiyonel)</param>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute())
    {
        if (execute == null)
            throw new ArgumentNullException(nameof(execute));
    }

    /// <summary>
    /// Command'ın çalıştırılabilir durumunun değiştiğini bildiren event
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Command'ın çalıştırılabilir olup olmadığını kontrol eder
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    /// <returns>Command çalıştırılabilirse true, aksi halde false</returns>
    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke(parameter) ?? true;
    }

    /// <summary>
    /// Command'ı çalıştırır
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute(parameter);
        }
    }

    /// <summary>
    /// CanExecute durumunun yeniden değerlendirilmesini tetikler
    /// </summary>
    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// Generic RelayCommand implementasyonu
/// Strongly typed parameter desteği sağlar
/// </summary>
/// <typeparam name="T">Parameter tipi</typeparam>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Predicate<T?>? _canExecute;

    /// <summary>
    /// Generic RelayCommand constructor
    /// </summary>
    /// <param name="execute">Çalıştırılacak generic method</param>
    /// <param name="canExecute">Command'ın çalışıp çalışamayacağını belirten generic method (opsiyonel)</param>
    public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Command'ın çalıştırılabilir durumunun değiştiğini bildiren event
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Command'ın çalıştırılabilir olup olmadığını kontrol eder
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    /// <returns>Command çalıştırılabilirse true, aksi halde false</returns>
    public bool CanExecute(object? parameter)
    {
        // Type safety kontrolü
        if (parameter is null && default(T) is not null)
            return _canExecute?.Invoke(default) ?? true;

        if (parameter is T typedParameter)
            return _canExecute?.Invoke(typedParameter) ?? true;

        return false;
    }

    /// <summary>
    /// Command'ı çalıştırır
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            // Type safety kontrolü
            if (parameter is null && default(T) is not null)
            {
                _execute(default);
                return;
            }

            if (parameter is T typedParameter)
            {
                _execute(typedParameter);
            }
        }
    }

    /// <summary>
    /// CanExecute durumunun yeniden değerlendirilmesini tetikler
    /// </summary>
    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// Async operasyonlar için RelayCommand implementasyonu
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _executeAsync;
    private readonly Func<bool>? _canExecute;
    private bool _isExecuting;

    /// <summary>
    /// AsyncRelayCommand constructor
    /// </summary>
    /// <param name="executeAsync">Çalıştırılacak async method</param>
    /// <param name="canExecute">Command'ın çalışıp çalışamayacağını belirten method (opsiyonel)</param>
    public AsyncRelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null)
    {
        _executeAsync = executeAsync ?? throw new ArgumentNullException(nameof(executeAsync));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Command'ın şu anda çalıştırılıp çalıştırılmadığını belirtir
    /// </summary>
    public bool IsExecuting
    {
        get => _isExecuting;
        private set
        {
            if (_isExecuting != value)
            {
                _isExecuting = value;
                RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Command'ın çalıştırılabilir durumunun değiştiğini bildiren event
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Command'ın çalıştırılabilir olup olmadığını kontrol eder
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    /// <returns>Command çalıştırılabilirse true, aksi halde false</returns>
    public bool CanExecute(object? parameter)
    {
        return !IsExecuting && (_canExecute?.Invoke() ?? true);
    }

    /// <summary>
    /// Command'ı async olarak çalıştırır
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    public async void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            try
            {
                IsExecuting = true;
                await _executeAsync();
            }
            finally
            {
                IsExecuting = false;
            }
        }
    }

    /// <summary>
    /// CanExecute durumunun yeniden değerlendirilmesini tetikler
    /// </summary>
    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// Generic async RelayCommand implementasyonu
/// </summary>
/// <typeparam name="T">Parameter tipi</typeparam>
public class AsyncRelayCommand<T> : ICommand
{
    private readonly Func<T?, Task> _executeAsync;
    private readonly Predicate<T?>? _canExecute;
    private bool _isExecuting;

    /// <summary>
    /// Generic AsyncRelayCommand constructor
    /// </summary>
    /// <param name="executeAsync">Çalıştırılacak generic async method</param>
    /// <param name="canExecute">Command'ın çalışıp çalışamayacağını belirten generic method (opsiyonel)</param>
    public AsyncRelayCommand(Func<T?, Task> executeAsync, Predicate<T?>? canExecute = null)
    {
        _executeAsync = executeAsync ?? throw new ArgumentNullException(nameof(executeAsync));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Command'ın şu anda çalıştırılıp çalıştırılmadığını belirtir
    /// </summary>
    public bool IsExecuting
    {
        get => _isExecuting;
        private set
        {
            if (_isExecuting != value)
            {
                _isExecuting = value;
                RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Command'ın çalıştırılabilir durumunun değiştiğini bildiren event
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Command'ın çalıştırılabilir olup olmadığını kontrol eder
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    /// <returns>Command çalıştırılabilirse true, aksi halde false</returns>
    public bool CanExecute(object? parameter)
    {
        if (IsExecuting) return false;

        // Type safety kontrolü
        if (parameter is null && default(T) is not null)
            return _canExecute?.Invoke(default) ?? true;

        if (parameter is T typedParameter)
            return _canExecute?.Invoke(typedParameter) ?? true;

        return false;
    }

    /// <summary>
    /// Command'ı async olarak çalıştırır
    /// </summary>
    /// <param name="parameter">Command parametresi</param>
    public async void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            try
            {
                IsExecuting = true;

                // Type safety kontrolü
                if (parameter is null && default(T) is not null)
                {
                    await _executeAsync(default);
                    return;
                }

                if (parameter is T typedParameter)
                {
                    await _executeAsync(typedParameter);
                }
            }
            finally
            {
                IsExecuting = false;
            }
        }
    }

    /// <summary>
    /// CanExecute durumunun yeniden değerlendirilmesini tetikler
    /// </summary>
    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}