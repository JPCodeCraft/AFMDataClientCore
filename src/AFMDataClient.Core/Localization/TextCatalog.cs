using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Serilog;

namespace AFMDataClient.Core.Localization;

/// <summary>
/// The texts of one language, with English behind them for a text that isn't translated yet. Keys read
/// "scope.group.name"; the scope is the folder of the text files. Each app embeds its own files and this library the
/// words both apps show, as <c>Text/{scope}/{language}.json</c>.
/// </summary>
public sealed class TextCatalog
{
    /// <summary>
    /// A choice no list offers, for checking screens: English with every text 40% longer, about what German or Russian
    /// needs. Text that stays short is still written in the code.
    /// </summary>
    public const string LongTextChoice = "long";

    private static readonly IReadOnlyDictionary<string, object?> NoArguments = new Dictionary<string, object?>();

    private readonly IReadOnlyDictionary<string, string> texts;
    private readonly IReadOnlyDictionary<string, string> english;
    private readonly ConcurrentDictionary<string, (IcuMessage Message, string LanguageCode)?> messages = new(StringComparer.Ordinal);

    private readonly bool isLongText;

    private TextCatalog(AppLanguage language, IReadOnlyDictionary<string, string> texts, IReadOnlyDictionary<string, string> english, bool isLongText) =>
        (Language, this.texts, this.english, this.isLongText) = (language, texts, english, isLongText);

    public AppLanguage Language { get; }

    /// <summary>
    /// Loads the language a player chose from the app's embedded text files and this library's. No choice follows the system.
    /// </summary>
    public static TextCatalog Load(string? choice, Assembly app)
    {
        var isLongText = choice == LongTextChoice;
        var language = isLongText ? AppLanguages.English : AppLanguages.Resolve(choice);
        var english = Read(AppLanguages.English, app);
        return new TextCatalog(language, language == AppLanguages.English ? english : Read(language, app), english, isLongText);
    }

    /// <summary>
    /// The text of a key. Pass a count as a number, so the sentence picks its plural; pass anything with its own format,
    /// such as short amounts, sizes and times, as text. An unknown key shows as itself.
    /// </summary>
    public string Get(string key, params ReadOnlySpan<(string Name, object? Value)> arguments)
    {
        if (messages.GetOrAdd(key, Parse) is not { } entry) return key;
        IReadOnlyDictionary<string, object?> values = NoArguments;
        if (arguments.Length > 0)
        {
            var named = new Dictionary<string, object?>(arguments.Length, StringComparer.Ordinal);
            foreach (var (name, value) in arguments) named[name] = value;
            values = named;
        }

        var text = entry.Message.Format(entry.LanguageCode, values, CultureInfo.CurrentCulture);
        return isLongText ? text + Filler(text.Length) : text;
    }

    // Five-letter words, so the longer text still wraps.
    private static string Filler(int length) =>
        string.Create(Math.Max(3, length * 2 / 5), 0, (filler, _) =>
        {
            for (var index = 0; index < filler.Length; index++) filler[index] = index % 6 == 0 ? ' ' : 'x';
        });

    /// <summary>Adds the texts of one file under their full keys.</summary>
    public static void ReadFile(Stream json, string scope, IDictionary<string, string> texts)
    {
        using var document = JsonDocument.Parse(json);
        Flatten(document.RootElement, scope);

        void Flatten(JsonElement element, string key)
        {
            if (element.ValueKind == JsonValueKind.String) texts[key] = element.GetString()!;
            else
                foreach (var property in element.EnumerateObject()) Flatten(property.Value, $"{key}.{property.Name}");
        }
    }

    private static Dictionary<string, string> Read(AppLanguage language, Assembly app)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var assembly in new[] { typeof(TextCatalog).Assembly, app })
        {
            foreach (var resource in assembly.GetManifestResourceNames())
            {
                // A Windows build names the folders with backslashes.
                var path = resource.Replace('\\', '/').Split('/');
                if (path is not ["Text", var scope, var file] || file != $"{language.Code}.json") continue;
                using var stream = assembly.GetManifestResourceStream(resource)!;
                ReadFile(stream, scope, found);
            }
        }

        return found;
    }

    // A translation that doesn't parse falls back to English instead of breaking a screen.
    private (IcuMessage, string)? Parse(string key) =>
        TryParse(texts, key, Language.Code) ?? TryParse(english, key, AppLanguages.English.Code);

    private static (IcuMessage, string)? TryParse(IReadOnlyDictionary<string, string> source, string key, string languageCode)
    {
        if (!source.TryGetValue(key, out var text) || string.IsNullOrWhiteSpace(text)) return null;
        try
        {
            return (IcuMessage.Parse(text), languageCode);
        }
        catch (FormatException error)
        {
            Log.Error(error, "The {Language} text {Key} is broken.", languageCode, key);
            return null;
        }
    }
}
