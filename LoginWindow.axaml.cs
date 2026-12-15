using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MySqlConnector;

namespace sergeev_code;

public partial class LoginWindow : Window
{
    private readonly NumericCaptcha _captcha = new();

    public LoginWindow()
    {
        InitializeComponent();
        ShowCaptcha();
    }

    private void ShowCaptcha()
    {
        LblCaptcha.Text = _captcha.Question;
    }

    private void BtnRefreshCaptcha_Click(object? sender, RoutedEventArgs e)
    {
        _captcha.Regenerate();
        TxtCaptcha.Text = "";
        ShowCaptcha();
    }

    private async void BtnLogin_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            // 1. Проверка на пустые поля
            if (string.IsNullOrWhiteSpace(TxtLogin.Text) ||
                string.IsNullOrWhiteSpace(TxtPassword.Text) ||
                string.IsNullOrWhiteSpace(TxtCaptcha.Text))
            {
                LblMessage.Text = "Заполните логин, пароль и капчу";
                return;
            }

            // 2. Подключение к БД
            await using var conn = new MySqlConnection(Db.ConnectionString);
            await conn.OpenAsync();

            // 3. Поиск пользователя
            await using var cmd = new MySqlCommand(@"
                SELECT user_id, password_hash, role, is_blocked
                FROM users WHERE login = @login", conn);
            cmd.Parameters.AddWithValue("@login", TxtLogin.Text.Trim());

            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                LblMessage.Text = "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные";
                RegenerateCaptcha();
                return;
            }

            // 4. Получение данных из БД
            var userId = reader.GetInt32(0);
            var hash = reader.GetString(1);
            var role = reader.GetString(2);
            // Используем Convert.ToBoolean для надежности, так как MySQL возвращает 0/1
            var isBlocked = Convert.ToBoolean(reader.GetValue(3)); 
            await reader.CloseAsync();

            // 5. Проверка на блокировку
            if (isBlocked)
            {
                LblMessage.Text = "Вы заблокированы. Обратитесь к администратору";
                return;
            }

            // 6. Проверка пароля и капчи
            var passwordOk = PasswordHasher.Verify(TxtPassword.Text, hash);
            var captchaOk = _captcha.Check(TxtCaptcha.Text);

            if (!passwordOk || !captchaOk)
            {
                await RegisterFailureAsync(conn, userId);
                
                // Если после RegisterFailureAsync пользователь не заблокирован, показываем стандартную ошибку
                if (LblMessage.Text != "Вы заблокированы. Обратитесь к администратору")
                {
                    LblMessage.Text = "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные";
                }
                
                RegenerateCaptcha();
                return;
            }

            // 7. Успешный вход (сбрасываем счетчик попыток)
            await using var reset = new MySqlCommand(
                "UPDATE users SET failed_attempts = 0 WHERE user_id = @id", conn);
            reset.Parameters.AddWithValue("@id", userId);
            await reset.ExecuteNonQueryAsync();

            LblMessage.Text = "Вы успешно авторизовались";

            // 8. Открываем нужное окно
            if (role == "Administrator")
                new AdminWindow().Show();
            else
                new UserWindow().Show();

            // 9. Закрываем окно авторизации
            Close();
        }
        catch (Exception ex)
        {
            // Если что-то пошло не так (например, нет связи с БД), показываем ошибку в окне
            LblMessage.Text = $"Ошибка: {ex.Message}";
        }
    }

    private async Task RegisterFailureAsync(MySqlConnection conn, int userId)
    {
        // Увеличиваем счетчик попыток и блокируем, если их стало 3 и более
        await using var cmd = new MySqlCommand(@"
            UPDATE users
            SET failed_attempts = failed_attempts + 1,
                is_blocked = IF(failed_attempts + 1 >= 3, 1, is_blocked)
            WHERE user_id = @id;", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        await cmd.ExecuteNonQueryAsync();

        // Проверяем, не заблокировали ли мы его только что
        await using var checkCmd = new MySqlCommand(
            "SELECT is_blocked FROM users WHERE user_id = @id", conn);
        checkCmd.Parameters.AddWithValue("@id", userId);
        var blocked = Convert.ToBoolean(await checkCmd.ExecuteScalarAsync());

        if (blocked)
        {
            LblMessage.Text = "Вы заблокированы. Обратитесь к администратору";
        }
    }

    private void RegenerateCaptcha()
    {
        _captcha.Regenerate();
        TxtCaptcha.Text = "";
        ShowCaptcha();
    }
}