using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace sergeev_code;

public partial class InnCheckWindow : Window
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    // Явный путь к шаблону ТестКейс.docx в вашем проекте
    private const string TestCasePath =
        @"C:\Users\User.WIN-MRAMK4E9P7J\Documents\sergeev_code\ТестКейс.docx";

    public InnCheckWindow()
    {
        InitializeComponent();
    }

    // 6.4. Получение данных от локального эмулятора (порт 4444) с резервом на prb.sylas.ru
    private static async Task<string> FetchInnJsonAsync()
    {
        try
        {
            return await HttpClient.GetStringAsync("http://localhost:4444/TransferSimulator/inn");
        }
        catch
        {
            return await HttpClient.GetStringAsync("http://prb.sylas.ru/TransferSimulator/inn");
        }
    }

    private async void BtnGetData_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            ResultText.Foreground = Brushes.LightGray;
            ResultText.Text = "Запрос данных от API...";

            var json = await FetchInnJsonAsync();
            using var doc = JsonDocument.Parse(json);

            // В JSON эмулятора поле называется "value"
            var value = doc.RootElement.GetProperty("value").GetString() ?? "";
            InnTextBox.Text = value;

            ResultText.Foreground = Brushes.LightSkyBlue;
            ResultText.Text = $"Данные успешно получены от API: {value}";
        }
        catch (Exception ex)
        {
            ResultText.Foreground = Brushes.OrangeRed;
            ResultText.Text = $"Ошибка получения данных от API: {ex.Message}";
        }
    }

    private void BtnSendResult_Click(object? sender, RoutedEventArgs e)
    {
        var inn = InnTextBox.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(inn))
        {
            ResultText.Foreground = Brushes.OrangeRed;
            ResultText.Text = "Сначала получите ИНН от API.";
            return;
        }

        var isValid = ValidateInn(inn, out var reason);

        if (isValid)
        {
            ResultText.Foreground = Brushes.LimeGreen;
            ResultText.Text = $"Результат проверки ИНН «{inn}»: {reason}";
        }
        else
        {
            ResultText.Foreground = Brushes.Red;
            ResultText.Text = $"Результат проверки ИНН «{inn}»: Не успешно. {reason}";
        }

        // 6.6. Автоматическая запись в ТестКейс.docx по указанному пути
        try
        {
            WriteResultToDocx(inn, isValid, reason);

            var statusText = isValid ? "Успешно" : "Не успешно";
            var dialog = new MessageDialog(
                $"Результат ({statusText}) записан в документ ТестКейс.docx.\nПуть: {TestCasePath}");
            dialog.ShowDialog(this);
        }
        catch (Exception ex)
        {
            ResultText.Foreground = Brushes.OrangeRed;
            ResultText.Text = $"Ошибка записи в ТестКейс.docx: {ex.Message}";
        }
    }

    // 6.5. Валидация ИНН по правилам ФНС России
    public static bool ValidateInn(string inn, out string reason)
    {
        // Рубеж 1: только цифры
        if (string.IsNullOrWhiteSpace(inn))
        {
            reason = "ИНН пустой.";
            return false;
        }

        if (!inn.All(char.IsDigit))
        {
            reason = "ИНН содержит недопустимые символы (разрешены только цифры).";
            return false;
        }

        // Рубеж 2: длина 10 или 12
        var digits = inn.Select(c => c - '0').ToArray();
        var n = digits.Length;

        if (n != 10 && n != 12)
        {
            reason = $"Неверная длина ИНН ({n} символов). Допустимо 10 или 12 цифр.";
            return false;
        }

        // Рубеж 3: контрольные разряды
        if (n == 10)
        {
            int[] w = { 2, 4, 10, 3, 5, 9, 4, 6, 8 };
            var sum = 0;
            for (var i = 0; i < 9; i++) sum += digits[i] * w[i];
            var k10 = (sum % 11) % 10;

            if (digits[9] != k10)
            {
                reason = "Неверная контрольная цифра 10-значного ИНН.";
                return false;
            }

            reason = "Успешно. Корректный 10-значный ИНН юридического лица.";
            return true;
        }
        else
        {
            int[] w11 = { 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };
            int[] w12 = { 3, 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };

            var sum11 = 0;
            for (var i = 0; i < 10; i++) sum11 += digits[i] * w11[i];
            var k11 = (sum11 % 11) % 10;

            var sum12 = 0;
            for (var i = 0; i < 11; i++) sum12 += digits[i] * w12[i];
            var k12 = (sum12 % 11) % 10;

            if (digits[10] != k11 || digits[11] != k12)
            {
                reason = "Неверная контрольная цифра 12-значного ИНН.";
                return false;
            }

            reason = "Успешно. Корректный 12-значный ИНН физического лица / ИП.";
            return true;
        }
    }

    // 6.6. Запись результата в таблицу ТестКейс.docx через Open XML SDK
    private static void WriteResultToDocx(string inn, bool isValid, string reason)
    {
        // Используем явный путь; если файла там нет — проверяем папку рядом с exe
        var filePath = TestCasePath;

        if (!File.Exists(filePath))
        {
            var fallback = Path.Combine(AppContext.BaseDirectory, "ТестКейс.docx");
            if (File.Exists(fallback))
                filePath = fallback;
            else
                throw new FileNotFoundException(
                    $"Шаблон ТестКейс.docx не найден по пути: {TestCasePath}", filePath);
        }

        using var wordDoc = WordprocessingDocument.Open(filePath, true);
        var body = wordDoc.MainDocumentPart?.Document?.Body
                   ?? throw new InvalidOperationException("Не удалось открыть тело документа.");

        var table = body.Elements<Table>().FirstOrDefault()
                    ?? throw new InvalidOperationException("В документе нет таблицы.");

        // Пропускаем 2 строки заголовков
        var targetRow = table.Elements<TableRow>()
            .Skip(2)
            .FirstOrDefault(r =>
            {
                var firstCell = r.Elements<TableCell>().FirstOrDefault();
                return firstCell == null || string.IsNullOrWhiteSpace(firstCell.InnerText);
            });

        // Если свободной строки нет — создаём новую
        if (targetRow == null)
        {
            targetRow = new TableRow(
                new TableCell(),
                new TableCell(),
                new TableCell()
            );
            table.AppendChild(targetRow);
        }

        var cells = targetRow.Elements<TableCell>().ToList();
        while (cells.Count < 3)
        {
            var c = new TableCell();
            targetRow.AppendChild(c);
            cells.Add(c);
        }

        var actionText = $"Проверка значения ИНН:«{inn}»";
        var expectedText = isValid
            ? "ИНН корректен (валиден)"
            : "Обнаружена ошибка валидации ИНН";
        var resultText = isValid ? "Успешно" : "Не успешно";

        SetCellText(cells[0], actionText);
        SetCellText(cells[1], expectedText);
        SetCellText(cells[2], resultText);

        wordDoc.MainDocumentPart!.Document.Save();
    }

    private static void SetCellText(TableCell cell, string text)
    {
        cell.RemoveAllChildren();
        cell.AppendChild(new Paragraph(
            new Run(
                new Text(text)
            )
        ));
    }
}