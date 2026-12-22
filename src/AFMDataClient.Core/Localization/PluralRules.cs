namespace AFMDataClient.Core.Localization;

/// <summary>
/// Which plural form a number takes in each app language: the CLDR cardinal rules the website gets from
/// <c>Intl.PluralRules</c>, which .NET doesn't offer.
/// </summary>
public static class PluralRules
{
    /// <summary>The forms a translation has to write out, in CLDR's order.</summary>
    public static IReadOnlyList<string> Categories(string languageCode) => languageCode switch
    {
        "id" or "ja" or "ko" or "zh-cn" or "zh-tw" => ["other"],
        "pl" or "ru" => ["one", "few", "many", "other"],
        "es" or "fr" or "it" or "pt-br" => ["one", "many", "other"],
        _ => ["one", "other"]
    };

    /// <summary>The form of a number: "one", "few", "many" or "other".</summary>
    public static string Select(string languageCode, double value)
    {
        value = Math.Abs(value);
        var isWhole = value % 1 == 0;
        // The last digits decide in Polish and Russian. No count comes near the limit of the double.
        var (tens, hundreds) = (value % 10, value % 100);
        var isMillions = isWhole && value != 0 && value % 1_000_000 == 0;
        switch (languageCode)
        {
            case "id" or "ja" or "ko" or "zh-cn" or "zh-tw":
                return "other";
            case "pl":
                return !isWhole ? "other" : value == 1 ? "one" : IsFew() ? "few" : "many";
            case "ru":
                return !isWhole ? "other" : tens == 1 && hundreds != 11 ? "one" : IsFew() ? "few" : "many";
            // Zero is singular here, and so is everything below two.
            case "fr" or "pt-br":
                return value < 2 ? "one" : isMillions ? "many" : "other";
            case "es" or "it":
                return value == 1 ? "one" : isMillions ? "many" : "other";
            default:
                return value == 1 ? "one" : "other";
        }

        bool IsFew() => tens is >= 2 and <= 4 && hundreds is not (>= 12 and <= 14);
    }
}
