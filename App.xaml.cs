using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Services;
using FFMpegDownloader.ViewModels;
using FFMpegDownloader.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Windows;
using Wpf.Ui;

namespace FFMpegDownloader;

public sealed partial class App : Application
{

    private readonly IHost Host;

    public App()
    {
        HostBuilder hostBuilder = new();

        Host = hostBuilder.ConfigureDefaults(null)
                          .ConfigureServices(ConfigureServices)
                          .Build();

        Host.Start();
    }

    /// <summary>
    /// Configure les services disponible du service d'injection de dépendances.
    /// </summary>
    /// <param name="context">Le contexte de l'hôte.</param>
    /// <param name="services">La collection de services à configurer.</param>
    private void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        // Windows
        services.AddSingleton<MainWindow>();

        // ViewModels
        services.AddSingleton<MainViewModel>()
                .AddSingleton<GlobalOptionsViewModel>()
                .AddScoped<DownloadOptionsViewModel>()
                .AddScoped<DownloadItemViewModel>();

        // Dialogs
        services.AddTransient<DeleteDownloadDialog>()
                .AddTransient<DownloadOptionsDialog>()
                .AddTransient<CurlImportDialog>();

        // Services
        services.AddSingleton<IFFMpegService, FFMpegService>()
                .AddSingleton<ICurlParserService, CurlParserService>()
                .AddSingleton<IContentDialogService, ContentDialogService>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        MainWindow = Host.Services.GetRequiredService<MainWindow>();
        MainWindow.Show();
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SettingsManager.Save();
        base.OnExit(e);
    }

}
