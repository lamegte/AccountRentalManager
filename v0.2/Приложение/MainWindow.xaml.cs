using System.Windows;
using СистемаУправленияАрендойИгровыхАккаунтов.Data;
using СистемаУправленияАрендойИгровыхАккаунтов.Services;
using СистемаУправленияАрендойИгровыхАккаунтов.ViewModels;
using СистемаУправленияАрендойИгровыхАккаунтов.Views;

namespace СистемаУправленияАрендойИгровыхАккаунтов;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var dialogs = new RentalDialogs(this);
        Loaded += (_, _) =>
        {
            try
            {
                var viewModel = new MainViewModel(new RentalService(AppDbContext.DefaultPath()), dialogs);
                DataContext = viewModel;
                viewModel.Load();
                Closed += (_, _) => viewModel.Stop();
            }
            catch (Exception ex)
            {
                dialogs.Error($"Не удалось открыть базу данных.\n\n{ex.Message}");
            }
        };
    }
}
