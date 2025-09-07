using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using WeatherForecastApp.Services;
using WeatherForecastApp.ViewModels;
using WeatherForecastApp.Views;

namespace WeatherForecastApp;

/// <summary>
/// WeatherForecastApp ana uygulama sınıfı
/// Dependency Injection container'ını ve uygulama yaşam döngüsünü yönetir
/// </summary>
public partial class App : Application
{
    private readonly IHost _host;

    /// <summary>
    /// App constructor - Dependency Injection container'ını yapılandırır
    /// </summary>
    public App()
    {
        // Serilog yapılandırması
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                path: "Logs/weather-app-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
            )
            .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                // Logging
                services.AddLogging(builder =>
                {
                    builder.ClearProviders();
                    builder.AddSerilog();
                });

                // Memory Cache
                services.AddMemoryCache();

                // HttpClient
                services.AddHttpClient<IWeatherService, WeatherService>(client =>
                {
                    client.BaseAddress = new Uri("https://api.openweathermap.org");
                    client.DefaultRequestHeaders.Add("User-Agent", "WeatherForecastApp/1.0");
                    client.Timeout = TimeSpan.FromSeconds(30);
                });

                // Business Services
                services.AddSingleton<IWeatherService, WeatherService>();

                // ViewModels
                services.AddTransient<MainViewModel>();

                // Views
                services.AddTransient<MainWindow>();
            })
            .Build();
    }

    /// <summary>
    /// Uygulama başlatıldığında çalışır
    /// </summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        try
        {
            await _host.StartAsync();

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            var mainViewModel = _host.Services.GetRequiredService<MainViewModel>();

            mainWindow.DataContext = mainViewModel;
            mainWindow.Show();

            Log.Information("WeatherForecastApp başarıyla başlatıldı");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Uygulama başlatılırken kritik hata oluştu");

            MessageBox.Show(
                $"Uygulama başlatılırken hata oluştu:\n{ex.Message}",
                "Kritik Hata",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            Current.Shutdown(1);
        }

        // Global exception handling
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        base.OnStartup(e);
    }

    /// <summary>
    /// Uygulama kapatılırken çalışır
    /// </summary>
    protected override async void OnExit(ExitEventArgs e)
    {
        Log.Information("WeatherForecastApp kapatılıyor...");

        using (_host)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    /// <summary>
    /// UI thread'de yakalanmamış exception'ları işler
    /// </summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "UI Thread'de yakalanmamış exception");

        // Exception'ı işlendi olarak işaretle, uygulamanın çökmesini engelle
        e.Handled = true;

        MessageBox.Show(
            $"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}",
            "Hata",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }

    /// <summary>
    /// Background thread'lerde yakalanmamış exception'ları işler
    /// </summary>
    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log.Fatal((Exception)e.ExceptionObject, "Background Thread'de yakalanmamış exception");

        MessageBox.Show(
            $"Kritik hata oluştu:\n{((Exception)e.ExceptionObject).Message}",
            "Kritik Hata",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );

        if (e.IsTerminating)
        {
            Current.Shutdown(1);
        }
    }
}