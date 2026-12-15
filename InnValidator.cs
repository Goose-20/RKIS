using System.Linq;

namespace sergeev_code;

public static class InnValidator
{
    public static (bool Ok, string Message) Validate(string inn)
    {
        if (string.IsNullOrWhiteSpace(inn) || !inn.All(char.IsDigit))
            return (false, "Не корректный ИНН");

        if (inn.Length != 10 && inn.Length != 12)
            return (false, "Не корректный ИНН");

        var ok = inn.Length == 10 ? Check10(inn) : Check12(inn);
        return ok ? (true, "ИНН корректен") : (false, "Не корректный ИНН");
    }

    private static bool Check10(string inn)
    {
        int[] c = { 2, 4, 10, 3, 5, 9, 4, 6, 8 };
        var sum = 0;
        for (var i = 0; i < 9; i++) sum += (inn[i] - '0') * c[i];
        return sum % 11 % 10 == inn[9] - '0';
    }

    private static bool Check12(string inn)
    {
        int[] c11 = { 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };
        int[] c12 = { 3, 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };

        var sum11 = 0;
        for (var i = 0; i < 10; i++) sum11 += (inn[i] - '0') * c11[i];
        var ok11 = sum11 % 11 % 10 == inn[10] - '0';

        var sum12 = 0;
        for (var i = 0; i < 11; i++) sum12 += (inn[i] - '0') * c12[i];
        var ok12 = sum12 % 11 % 10 == inn[11] - '0';

        return ok11 && ok12;
    }
}