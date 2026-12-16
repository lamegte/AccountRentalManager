using System.Globalization;
using System.Windows;
using СистемаУправленияАрендойИгровыхАккаунтов.Models;

namespace СистемаУправленияАрендойИгровыхАккаунтов.Views;

public partial class EditAccountWindow : Window
{
    private readonly int accountId;
    public Account? Result { get; private set; }

    public EditAccountWindow(Account? account)
    {
        InitializeComponent();
        Title = account is null ? "Добавить аккаунт" : "Изменить аккаунт";
        accountId = account?.Id ?? 0;
        AccountName.Text = account?.Name ?? "";
        Game.Text = account?.Game ?? "";
        Login.Text = account?.Login ?? "";
        Password.Text = account?.Password ?? "";
        HourlyPrice.Text = account?.HourlyPrice.ToString("0.##") ?? "";
        Description.Text = account?.Description ?? "";
        Loaded += (_, _) => AccountName.Focus();
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (new[] { AccountName.Text, Game.Text, Login.Text, Password.Text }.Any(string.IsNullOrWhiteSpace))
        {
            Error.Text = "Заполните название, игру, логин и пароль.";
            return;
        }

        var priceText = HourlyPrice.Text.Trim().Replace('.', ',');
        if (!decimal.TryParse(priceText, NumberStyles.AllowDecimalPoint, CultureInfo.GetCultureInfo("ru-RU"), out var price)
            || price <= 0 || decimal.Round(price, 2) != price)
        {
            Error.Text = "Введите положительную цену с точностью до копеек, например 120,50.";
            HourlyPrice.Focus();
            return;
        }

        Result = new Account
        {
            Id = accountId, Name = AccountName.Text, Game = Game.Text,
            Login = Login.Text, Password = Password.Text, HourlyPrice = price, Description = Description.Text
        };
        DialogResult = true;
    }
}
