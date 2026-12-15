using System;

namespace sergeev_code;

public sealed class NumericCaptcha
{
    public int A { get; private set; }
    public int B { get; private set; }
    public int Answer => A + B;

    public string Question => $"{A} + {B} = ?";

    public NumericCaptcha() => Regenerate();

    public void Regenerate()
    {
        A = Random.Shared.Next(1, 10);
        B = Random.Shared.Next(1, 10);
    }

    public bool Check(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        return int.TryParse(input.Trim(), out var value) && value == Answer;
    }
}