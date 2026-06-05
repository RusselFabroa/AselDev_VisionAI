using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Serilog;
using ManufacturingAiAssistant.App.Services;
using ManufacturingAiAssistant.App.ViewModels;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Infrastructure.Services;
using ManufacturingAiAssistant.Storage.Services;
using ManufacturingAiAssistant.Storage.Data;

namespace ManufacturingAiAssistant.App;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;

    public App()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(AppContext.BaseDirectory, "Logs", "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var services = new ServiceCollection();

            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton(Log.Logger);
            services.AddDbContextFactory<AssistantDbContext>();
            services.AddHttpClient();
            services.AddSingleton<IEncryptionService, EncryptionService>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IHistoryRepository, HistoryRepository>();
            services.AddSingleton<ISkillProvider, SkillProvider>();
            services.AddSingleton<IOverlayService, OverlayService>();
            services.AddSingleton<IScreenCaptureService, ScreenCaptureService>();
            services.AddSingleton<IOcrService, WindowsOcrService>();
            services.AddSingleton<DeepSeekAiService>();
            services.AddSingleton<OpenAiService>();
            services.AddSingleton<IAiAnalysisService, AiAnalysisRouterService>();
            services.AddSingleton<MainWindowViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddSingleton<MainWindow>();

            _serviceProvider = services.BuildServiceProvider();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Failed to initialize application.");
            throw;
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            var dbFactory = _serviceProvider.GetRequiredService<IDbContextFactory<AssistantDbContext>>();
            using var db = dbFactory.CreateDbContext();
            db.EnsureCompatibleSchema();

            Log.Information("Application started. Database ready.");
            ConfigureStartupLogging();

            // Initialize skill system (loads .skill.md files)
            var skillProvider = _serviceProvider.GetRequiredService<ISkillProvider>();
            AssistantPromptBuilder.Initialize(skillProvider);

            var window = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();

            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Failed to start application.");
            MessageBox.Show($"Failed to start: {ex.Message}", "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("Application shutting down.");
        _serviceProvider.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private void ConfigureStartupLogging()
    {
        var settings = _serviceProvider.GetRequiredService<ISettingsService>().GetSettingsAsync().GetAwaiter().GetResult();
        Log.Information("Provider: {Provider}, Mode: {Mode}", settings.AIProvider, settings.CaptureMode);
    }
}
