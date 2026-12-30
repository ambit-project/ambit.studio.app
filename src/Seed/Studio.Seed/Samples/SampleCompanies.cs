using System.Globalization;
using System.Text;

namespace Studio.Seed.Samples;

internal sealed record SampleCompany(
    string Name,
    string TaxId,
    string City,
    string Industry,
    string Size,
    string Country = "PL"
)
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
    private static readonly (string Name, string Industry)[] Written =
    [
        ("Zażółć Gęślą Sp. z o.o.", "manufacturing"),
        ("Browar Trzy Żubry S.A.", "food"),
        ("Klinika Oczu Jasny Wzrok", "health"),
        ("Transport Bąk i Synowie", "transport"),
        ("Szkoła Językowa Papuga", "education"),
        ("Meble Śliwa Sp. z o.o.", "manufacturing"),
        ("Studio Tańca Ćma", "other"),
        ("Gospodarstwo Ogrodnicze Rzodkiew", "agriculture"),
        ("Muzeum Guzików", "public_sector"),
        ("Ubezpieczenia Parasol S.A.", "finance"),
    ];

    private static readonly (string Name, string Industry)[] Trades =
    [
        ("Piekarnia", "food"),
        ("Drukarnia", "media"),
        ("Hurtownia", "wholesale"),
        ("Biuro Rachunkowe", "finance"),
        ("Przychodnia", "health"),
        ("Warsztat", "other"),
        ("Hotel", "hospitality"),
        ("Księgarnia", "retail"),
        ("Kancelaria", "legal"),
        ("Stolarnia", "construction"),
    ];

    private static readonly string[] Signs = ["Łąka", "Źródło", "Pod Dębem", "Świerk", "Jaskółka"];

    private static readonly string[] Cities = ["Warszawa", "Kraków", "Łódź", "Gdańsk", "Wrocław", "Poznań"];

    private static readonly string[] Sizes =
    [
        "employees_0_10",
        "employees_11_50",
        "employees_51_100",
        "employees_over_100",
    ];

    private static readonly SampleCompany[] Foreign =
    [
        new("Bäckerei Morgenrot GmbH", "DE000000012", "Berlin", "food", Sizes[2], "DE"),
        new("Knihovna U Sovy s.r.o.", "CZ00000019", "Praha", "retail", Sizes[0], "CZ"),
        new("Fjordlys AS", "NO000000027", "Oslo", "it", Sizes[1], "NO"),
        new("Paper Lantern Ltd", "GB000000035", "Leeds", "media", Sizes[3], "GB"),
    ];

    public static readonly SampleCompany[] All =
    [
        .. Written
            .Concat(Signs.SelectMany(sign => Trades.Select(trade => ($"{trade.Name} {sign}", trade.Industry))))
            .Select(
                (company, index) =>
                    new SampleCompany(
                        company.Item1,
                        TaxId(index),
                        Cities[index % Cities.Length],
                        company.Item2,
                        Sizes[index % Sizes.Length]
                    )
            ),
        .. Foreign,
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
