using System.Globalization;
using System.Text;

namespace Studio.Seed.Samples;

internal sealed record SampleCompany(string Name, string TaxId, string City)
{
    /// <summary>The domain can never belong to anybody: .example is reserved.</summary>
    public string Domain => $"{Plain(Name)}.example";

    private static string Plain(string text)
    {
        var letters = text.ToLowerInvariant().Replace('ł', 'l').Normalize(NormalizationForm.FormD);
        var plain = string.Concat(
            letters
                .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
                .Select(letter => char.IsAsciiLetterOrDigit(letter) ? letter : '-')
        );
        return string.Join('-', plain.Split('-', StringSplitOptions.RemoveEmptyEntries).Take(3));
    }
}

/// <summary>Made up. The names repeat no real company that we know of.</summary>
internal static class SampleCompanies
{
    private static readonly string[] Written =
    [
        "Zażółć Gęślą Sp. z o.o.",
        "Browar Trzy Żubry S.A.",
        "Klinika Oczu Jasny Wzrok",
        "Transport Bąk i Synowie",
        "Szkoła Językowa Papuga",
        "Meble Śliwa Sp. z o.o.",
        "Studio Tańca Ćma",
        "Gospodarstwo Ogrodnicze Rzodkiew",
        "Muzeum Guzików",
        "Ubezpieczenia Parasol S.A.",
    ];

    private static readonly string[] Trades =
    [
        "Piekarnia",
        "Drukarnia",
        "Hurtownia",
        "Biuro Rachunkowe",
        "Przychodnia",
        "Warsztat",
        "Hotel",
        "Księgarnia",
        "Kancelaria",
        "Stolarnia",
    ];

    private static readonly string[] Signs = ["Łąka", "Źródło", "Pod Dębem", "Świerk", "Jaskółka"];

    private static readonly string[] Cities = ["Warszawa", "Kraków", "Łódź", "Gdańsk", "Wrocław", "Poznań"];

    public static readonly SampleCompany[] All =
    [
        .. Written
            .Concat(Signs.SelectMany(sign => Trades.Select(trade => $"{trade} {sign}")))
            .Select((name, index) => new SampleCompany(name, TaxId(index), Cities[index % Cities.Length])),
    ];

    /// <summary>Correct, but no tax office has the code 000, so it is not a number of a real company.</summary>
    private static string TaxId(int index)
    {
        int[] weights = [6, 5, 7, 2, 3, 4, 5, 6, 7];
        for (var number = (index + 1) * 1000; ; number++)
        {
            var digits = number.ToString("D9", CultureInfo.InvariantCulture);
            var check = digits.Zip(weights, (digit, weight) => (digit - '0') * weight).Sum() % 11;
            if (check < 10)
            {
                return digits + check.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}
