using Avalonia.Controls;
using Avalonia.Interactivity;
using MySqlConnector; 
using System.Threading.Tasks;
using System.Collections.Generic; 
using System;

namespace sergeev_code;

public partial class AdminWindow : Window
{
    public AdminWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        await using var conn = new MySqlConnection(Db.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new MySqlCommand(
            "SELECT user_id, login, role, is_blocked, failed_attempts FROM users", conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var rows = new List<UserRow>();
        while (await reader.ReadAsync())
        {
            rows.Add(new UserRow
            {
                UserId = reader.GetInt32(0),
                Login = reader.GetString(1),
                Role = reader.GetString(2),
                IsBlocked = reader.GetBoolean(3),
                FailedAttempts = reader.GetInt32(4)
            });
        }

        GridUsers.ItemsSource = rows;
    }

    private async void BtnAdd_Click(object? sender, RoutedEventArgs e)
    {
        var login = TxtNewLogin.Text?.Trim() ?? "";
        var password = TxtNewPassword.Text ?? "";
        var role = (CmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "User";

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            LblAdminMessage.Text = "Заполните логин и пароль";
            return;
        }

        await using var conn = new MySqlConnection(Db.ConnectionString);
        await conn.OpenAsync();

        await using var check = new MySqlCommand(
            "SELECT 1 FROM users WHERE login = @login", conn);
        check.Parameters.AddWithValue("@login", login);

        if (await check.ExecuteScalarAsync() is not null)
        {
            LblAdminMessage.Text = "Пользователь с таким логином уже существует";
            return;
        }

        await using var insert = new MySqlCommand(@"
            INSERT INTO users(login, password_hash, role, is_blocked, failed_attempts)
            VALUES (@login, @hash, @role, 0, 0)", conn);
        insert.Parameters.AddWithValue("@login", login);
        insert.Parameters.AddWithValue("@hash", PasswordHasher.Hash(password));
        insert.Parameters.AddWithValue("@role", role);
        await insert.ExecuteNonQueryAsync();

        LblAdminMessage.Text = "Пользователь добавлен";
        await LoadUsersAsync();
    }

    private async void BtnUnblock_Click(object? sender, RoutedEventArgs e)
    {
        if (!int.TryParse(TxtUserId.Text, out var userId))
        {
            LblAdminMessage.Text = "Укажите корректный ID";
            return;
        }

        await using var conn = new MySqlConnection(Db.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new MySqlCommand(@"
            UPDATE users
            SET is_blocked = 0, failed_attempts = 0
            WHERE user_id = @id", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        await cmd.ExecuteNonQueryAsync();

        LblAdminMessage.Text = "Пользователь разблокирован";
        await LoadUsersAsync();
    }

    public sealed class UserRow
    {
        public int UserId { get; set; }
        public string Login { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsBlocked { get; set; }
        public int FailedAttempts { get; set; }
    }
}