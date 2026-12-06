using System.Globalization;

namespace Stock.ViewModels;

/// <summary>Leitura tolerante de números digitados pelo usuário (aceita "1.234,56", "1234,56", "1234.56", "R$ 10").</summary>
public static class Parsing
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static bool TryMoney(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = text.Replace("R$", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "").Replace(" ", "").Trim();
        if (s.Length == 0) return false;

        // Só ponto e sem vírgula, com 1-2 casas depois do último ponto: trata como decimal ("39.90").
        if (!s.Contains(',') && s.Count(c => c == '.') == 1 && s.Length - s.LastIndexOf('.') - 1 is 1 or 2)
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value) && value >= 0;

        return decimal.TryParse(s, NumberStyles.Number, PtBr, out value) && value >= 0;
    }

    public static bool TryCount(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = text.Replace(".", "").Replace(" ", "").Trim();
        return int.TryParse(s, NumberStyles.Integer, PtBr, out value) && value >= 0;
    }

    public static string Money(decimal value) => value.ToString("N2", PtBr);
}
