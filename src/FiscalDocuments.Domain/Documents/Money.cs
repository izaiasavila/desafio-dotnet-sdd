using System.Globalization;

namespace FiscalDocuments.Domain.Documents;

/// <summary>
/// Valor no formato dos leiautes: <c>0</c>, <c>0.NN</c> ou inteiro sem zero à esquerda com duas casas
/// decimais opcionais, com no máximo <c>maxIntegerDigits</c> dígitos inteiros (13 na NF-e e no CT-e, 15 na NFS-e).
/// </summary>
public readonly record struct Money
{
    private Money(decimal value)
    {
        Value = value;
    }

    public decimal Value { get; }

    public static bool TryCreate(string? text, int maxIntegerDigits, out Money money)
    {
        money = default;

        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var parts = text.Split('.');
        var integer = parts[0];

        if (parts.Length > 2 || integer.Length == 0 || integer.Length > maxIntegerDigits || !integer.All(char.IsAsciiDigit))
        {
            return false;
        }

        if (integer.Length > 1 && integer[0] == '0')
        {
            return false;
        }

        if (parts.Length == 2 && (parts[1].Length != 2 || !parts[1].All(char.IsAsciiDigit)))
        {
            return false;
        }

        money = new Money(decimal.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture));

        return true;
    }
}
