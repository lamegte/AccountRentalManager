using System.Windows;
using СистемаУправленияАрендойИгровыхАккаунтов.Data;
using СистемаУправленияАрендойИгровыхАккаунтов.ViewModels;

namespace СистемаУправленияАрендойИгровыхАккаунтов;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var viewModel = new MainViewModel();
        DataContext = viewModel;
        try
        {
            viewModel.Load(AppDbContext.DefaultPath());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось открыть базу данных.\n\n{ex.Message}",
                "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
