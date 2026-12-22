using System.Globalization;

namespace AFMDataClient.Core.Localization;

/// <summary>A language the apps can show. The codes are the website's, and so are the names of the text files.</summary>
/// <param name="Code">The website's code, such as "pt-br".</param>
/// <param name="NativeName">What a language list shows: "Português (Brasil)".</param>
/// <param name="CultureName">The .NET culture for month and day names.</param>
/// <param name="GameLanguageId">The language's id in the game's own files, such as "PT-BR".</param>
public sealed record AppLanguage(string Code, string NativeName, string CultureName, string GameLanguageId)
{
    public CultureInfo Culture => CultureInfo.GetCultureInfo(CultureName);
}

/// <summary>The languages the apps offer: the ones the website is live in.</summary>
public static class AppLanguages
{
    public static AppLanguage English { get; } = new("en", "English", "en-US", "EN-US");

    /// <summary>English, then every other language by its own name.</summary>
    public static IReadOnlyList<AppLanguage> All { get; } =
    [
        English,
        new("id", "Bahasa Indonesia", "id-ID", "ID-ID"),
        new("de", "Deutsch", "de-DE", "DE-DE"),
        new("es", "Español", "es-ES", "ES-ES"),
        new("fr", "Français", "fr-FR", "FR-FR"),
        new("it", "Italiano", "it-IT", "IT-IT"),
        new("pl", "Polski", "pl-PL", "PL-PL"),
        new("pt-br", "Português (Brasil)", "pt-BR", "PT-BR"),
        new("tr", "Türkçe", "tr-TR", "TR-TR"),
        new("ru", "Русский", "ru-RU", "RU-RU"),
        new("ko", "한국어", "ko-KR", "KO-KR"),
        new("ja", "日本語", "ja-JP", "JA-JP"),
        new("zh-cn", "简体中文", "zh-CN", "ZH-CN"),
        new("zh-tw", "繁體中文", "zh-TW", "ZH-TW")
    ];

    /// <summary>The language a player chose, or the system's for a missing or unknown code.</summary>
    public static AppLanguage Resolve(string? code) => Find(code) ?? ForCulture(CultureInfo.CurrentUICulture);

    public static AppLanguage? Find(string? code) =>
        All.FirstOrDefault(language => language.Code.Equals(code, StringComparison.OrdinalIgnoreCase));

    /// <summary>The language for a system culture. Every Portuguese and Spanish gets ours; an unknown language gets English.</summary>
    public static AppLanguage ForCulture(CultureInfo culture)
    {
        // Chinese splits by script: Taiwan, Hong Kong and Macau read Traditional.
        if (culture.TwoLetterISOLanguageName == "zh")
        {
            var traditional = culture.Name.Contains("Hant", StringComparison.OrdinalIgnoreCase)
                || !culture.Name.Contains("Hans", StringComparison.OrdinalIgnoreCase)
                && (culture.Name.EndsWith("TW", StringComparison.OrdinalIgnoreCase)
                    || culture.Name.EndsWith("HK", StringComparison.OrdinalIgnoreCase)
                    || culture.Name.EndsWith("MO", StringComparison.OrdinalIgnoreCase));
            return Find(traditional ? "zh-tw" : "zh-cn")!;
        }

        return All.FirstOrDefault(language => language.Code.Split('-')[0] == culture.TwoLetterISOLanguageName) ?? English;
    }
}
