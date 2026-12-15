using MySqlConnector;

namespace sergeev_code;

public static class Db
{
    public static string ConnectionString { get; set; } =
        "Server=127.0.0.1;Port=3306;Database=sergeev;User ID=root;Password=12345;SslMode=None;";
}