using FFMpegDownloader.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Wpf.Ui;
using Wpf.Ui.Controls;
using static FFMpegDownloader.SettingsManager;

namespace FFMpegDownloader.Views;

public sealed partial class MainWindow : FluentWindow
{

    public new MainViewModel DataContext
    {
        get => (MainViewModel)base.DataContext;
        set => base.DataContext = value;
    }

    public MainWindow(MainViewModel mainViewModel,
                      IContentDialogService dialogService)
    {
        InitializeComponent();

        DataContext = mainViewModel;

        // On définit une première fois les tailles existantes
        PreviousMainWidth = MainColumn.Width;
        PreviousConsoleWidth = ConsoleColumn.Width;

        // On applique la largeur de console sauvegardée dans les paramètres
        double consoleWidth = Settings.ConsoleWidth;
        MainColumn.Width = new GridLength(1 - consoleWidth, GridUnitType.Star);
        ConsoleColumn.Width = new GridLength(consoleWidth, GridUnitType.Star);

        dialogService.SetDialogHost(RootContentDialogHost);

        Saving += SaveConsoleWidth;
        Closing += OnClosing;
    }

    #region Champs

    private GridLength PreviousMainWidth;
    private GridLength PreviousConsoleWidth;

    #endregion

    #region Gestion des événements

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Closing -= OnClosing;

        try
        {
            await DataContext.DisposeAsync();
        }
        finally
        {
            await Dispatcher.InvokeAsync(Close);
        }
    }

    /// <summary>
    /// Réduit ou restaure la console au double-clic sur son séparateur.
    /// </summary>
    private void OnConsoleSplitterPreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton is not MouseButton.Left)
            return;

        e.Handled = true;

        if (ConsoleColumn.Width.Value == 0)
        {
            MainColumn.Width = PreviousMainWidth;
            ConsoleColumn.Width = PreviousConsoleWidth;
        }
        else
        {
            PreviousMainWidth = MainColumn.Width;
            PreviousConsoleWidth = ConsoleColumn.Width;

            ConsoleColumn.Width = new GridLength(0, GridUnitType.Star);
        }
    }

    #endregion

    #region Méthodes

    private void SaveConsoleWidth()
    {
        // Calcule le ratio normalisé de la largeur de la console sur la somme des deux colonnes.
        double total = MainColumn.Width.Value + ConsoleColumn.Width.Value;
        Settings.ConsoleWidth = ConsoleColumn.Width.Value / total;
    }

    #endregion

}
