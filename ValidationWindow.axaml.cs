using System;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace sergeev_code;

public partial class ValidationWindow : Window
{
    private readonly TransferSimulatorClient _client = new();

    public ValidationWindow()
    {
        InitializeComponent();
    }

    private async void BtnGetData_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var json = await _client.GetDataAsync();
            using var doc = JsonDocument.Parse(json);
            TxtInn.Text = doc.RootElement.GetProperty("inn").GetString() ?? "";
        }
        catch (Exception ex)
        {
            LblResult.Text = $"Ошибка получения данных: {ex.Message}";
        }
    }

    private async void BtnSendResult_Click(object? sender, RoutedEventArgs e)
    {
        var result = InnValidator.Validate(TxtInn.Text ?? "");
        LblResult.Text = result.Message;
        await _client.SendResultAsync(TxtInn.Text ?? "", result.Ok, result.Message);
    }
}