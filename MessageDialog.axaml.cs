using Avalonia.Controls;
using Avalonia.Interactivity;

namespace sergeev_code;

public partial class MessageDialog : Window
{
    public MessageDialog()
    {
        InitializeComponent();
    }

    public MessageDialog(string message) : this()
    {
        MessageText.Text = message;
    }

    private void BtnOk_Click(object? sender, RoutedEventArgs e) => Close();
}