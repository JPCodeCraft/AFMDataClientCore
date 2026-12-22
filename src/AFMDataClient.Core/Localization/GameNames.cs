using System.Globalization;
using System.Text.Json;
using AlbionDataAvalonia.ReferenceData;
using Serilog;

namespace AFMDataClient.Core.Localization;

/// <summary>
/// The game's names of items and mobs in the language the player reads them in. For display only: saved data, exports,
/// uploads and diagnostics keep the English names. Every method therefore takes the English name, and gives it back
/// when there is no translation or the names have not loaded yet.
/// </summary>
public sealed class GameNames(AppLanguage language)
{
    private const string LocalizationUrl = "https://cdn.albionfreemarket.com/AlbionLocalization";

    private IReadOnlyDictionary<string, string> items = new Dictionary<string, string>();
    private IReadOnlyDictionary<string, string> mobs = new Dictionary<string, string>();

    /// <summary>The names on screen; English until an app says otherwise.</summary>
    public static GameNames Current { get; private set; } = new(AppLanguages.English);

    /// <summary>Raised on a background thread when the current language's item or mob names have loaded.</summary>
    public static event Action? Loaded;

    public AppLanguage Language { get; } = language;

    /// <summary>The game's other texts in this language, such as spells and traits, by lowercase key.</summary>
    public string TextsUrl => $"{LocalizationUrl}/processed_localization/{FileName}";

    // The localization files are named "pt-BR.json".
    private string FileName => $"{Language.GameLanguageId[..2].ToLowerInvariant()}{Language.GameLanguageId[2..]}.json";

    /// <summary>
    /// Switches to a language. The names come with the item list and <see cref="LoadMobsAsync"/>, so load those next.
    /// </summary>
    /// <param name="choice">A language code, or empty for the app's own language.</param>
    /// <param name="app">The language of the app.</param>
    public static GameNames Use(string? choice, AppLanguage app) => Current = new GameNames(AppLanguages.Find(choice) ?? app);

    /// <summary>An item's name with its tier and enchantment, such as "Adept's Bow [4.0]".</summary>
    public string Item(string? uniqueName, string english) =>
        uniqueName is not null && items.TryGetValue(uniqueName, out var name) ? name : english;

    public string Mob(string english) => mobs.TryGetValue(english, out var name) ? name : english;

    /// <summary>The unique names of the items whose name in this language contains a search. None in English.</summary>
    public IReadOnlyList<string> FindItems(string search) => Find(items, search);

    /// <summary>The English names of the mobs whose name in this language contains a search. None in English.</summary>
    public IReadOnlyList<string> FindMobs(string search) => Find(mobs, search);

    /// <summary>Whether a name in this language contains a search, in any case and with or without its accents.</summary>
    public bool Contains(string name, string search) =>
        Language.Culture.CompareInfo.IndexOf(name, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    /// <summary>
    /// Loads the mob names. They have a file per language, by their English name. English needs none, and without the
    /// file the mobs keep their English names.
    /// </summary>
    public async Task LoadMobsAsync()
    {
        if (Language == AppLanguages.English || mobs.Count > 0) return;
        try
        {
            SetMobs(await ReferenceDataLoader.Shared.LoadAsync($"{LocalizationUrl}/processed_mob_names/{FileName}", ParseMobs).ConfigureAwait(false));
        }
        catch (Exception error)
        {
            Log.Warning(error, "The {Language} mob names are unavailable; mobs keep their English names.", Language.Code);
        }
    }

    /// <summary>Takes this language's item names by unique name, as the item list loads.</summary>
    public void SetItems(IReadOnlyDictionary<string, string> names)
    {
        items = names;
        RaiseLoaded();
    }

    /// <summary>Takes this language's mob names by their English name.</summary>
    public void SetMobs(IReadOnlyDictionary<string, string> names)
    {
        mobs = names;
        RaiseLoaded();
    }

    private void RaiseLoaded()
    {
        if (this == Current) Loaded?.Invoke();
    }

    private List<string> Find(IReadOnlyDictionary<string, string> names, string search) =>
        string.IsNullOrWhiteSpace(search) ? [] : [.. names.Where(name => Contains(name.Value, search)).Select(name => name.Key)];

    private static IReadOnlyDictionary<string, string> ParseMobs(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(json) is { Count: > 0 } names
            ? names
            : throw new InvalidDataException("The mob names are empty.");
}
