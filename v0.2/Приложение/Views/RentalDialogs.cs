using System.Windows;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;

namespace СистемаУправленияАрендойИгровыхАккаунтов.Views;

public sealed class RentalDialogs(Window owner)
{
    public Account? EditAccount(Account? account)
    {
        var window = new EditAccountWindow(account) { Owner = owner };
        return window.ShowDialog() == true ? window.Result : null;
    }

    public bool Confirm(string message, string title) =>
        MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    public void Error(string message) =>
        MessageBox.Show(owner, message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
}
