using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Stock.Data;
using Stock.ViewModels;

namespace Stock;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // O app é em português: datas, moeda (R$) e números sempre no padrão pt-BR,
        // independentemente do idioma configurado no Windows.
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        DispatcherUnhandledException += OnUnhandledException;

        base.OnStartup(e);

        try
        {
            Database.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível abrir o banco de dados em:\n{Database.FilePath}\n\n{ex.Message}",
                "Stock", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var window = new MainWindow { DataContext = new MainViewModel() };
        MainWindow = window;
        window.Show();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            File.AppendAllText(Path.Combine(Database.FolderPath, "erros.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
        }
        catch
        {
            // sem log, segue só com a mensagem
        }

        MessageBox.Show($"Ocorreu um erro inesperado:\n\n{e.Exception.Message}", "Stock",
            MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
