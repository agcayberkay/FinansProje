using System.Security.Cryptography;

namespace FinansProje.Application.Accounts;

public interface IAccountNumberGenerator
{
    string Generate();
}

/// <summary>
/// 16 haneli, ilk hanesi 0 olmayan rastgele hesap numarası.
/// RandomNumberGenerator kriptografik olarak güvenlidir; Random'un aksine tahmin edilemez.
/// </summary>
internal sealed class RandomAccountNumberGenerator : IAccountNumberGenerator
{
    private const int Length = 16;

    public string Generate()
    {
        Span<char> digits = stackalloc char[Length];
        digits[0] = (char)('0' + RandomNumberGenerator.GetInt32(1, 10));

        for (var i = 1; i < Length; i++)
            digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));

        return new string(digits);
    }
}
