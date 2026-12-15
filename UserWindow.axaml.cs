using Avalonia.Controls;
using Avalonia.Interactivity;

namespace sergeev_code;

public partial class UserWindow : Window
{
    public UserWindow()
    {
        InitializeComponent();
    }

    private void BtnInnCheck_Click(object? sender, RoutedEventArgs e)
    {
        new InnCheckWindow().Show();
    }
}