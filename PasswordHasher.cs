using System.Security.Cryptography;
using System.Text;
using System;

namespace sergeev_code;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        using var sha = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password + "sergeev_salt");
        return Convert.ToHexString(sha.ComputeHash(bytes));
    }

    public static bool Verify(string password, string hash)
    {
        return string.Equals(Hash(password), hash, StringComparison.OrdinalIgnoreCase);
    }
}