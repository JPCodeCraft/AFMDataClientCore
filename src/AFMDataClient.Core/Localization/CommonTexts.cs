using System.Globalization;

namespace AFMDataClient.Core.Localization;

/// <summary>
/// Words and times both apps show. The names come in as the core and the saved data write them, in English; one that
/// isn't listed here, such as a character or a map, comes back unchanged.
/// </summary>
public static class CommonTexts
{
    /// <summary>A game server: "Americas".</summary>
    public static string Server(this TextCatalog texts, string name) => name switch
    {
        "Americas" => texts.Get("shared.server.americas"),
        "Asia" => texts.Get("shared.server.asia"),
        "Europe" => texts.Get("shared.server.europe"),
        _ => name
    };

    /// <summary>Names or short texts in a row: "a, b, c".</summary>
    public static string List(this TextCatalog texts, IEnumerable<string> parts) => string.Join(texts.Get("shared.listSeparator"), parts);

    /// <summary>Two sentences one after the other. Japanese and Chinese have no space between sentences.</summary>
    public static string Sentences(this TextCatalog texts, string first, string second) =>
        first + (texts.Language.Code is "ja" or "zh-cn" or "zh-tw" ? "" : " ") + second;

    /// <summary>An item quality from 1 to 5; anything else is unknown.</summary>
    public static string Quality(this TextCatalog texts, int quality) => quality switch
    {
        1 => texts.Get("shared.quality.normal"),
        2 => texts.Get("shared.quality.good"),
        3 => texts.Get("shared.quality.outstanding"),
        4 => texts.Get("shared.quality.excellent"),
        5 => texts.Get("shared.quality.masterpiece"),
        _ => texts.Get("shared.quality.unknown")
    };

    /// <summary>A run's place: the areas that have no name of their own, such as a dungeon, or a zone's name.</summary>
    public static string Place(this TextCatalog texts, string name) => texts.Language.Code == AppLanguages.English.Code ? name : name switch
    {
        "Black Market" => texts.Get("shared.place.blackMarket"),
        "Dungeon" => texts.Get("shared.place.dungeon"),
        "Static dungeon" => texts.Get("shared.place.staticDungeon"),
        "Corrupted dungeon" or "Corrupted Dungeon" => texts.Get("shared.place.corruptedDungeon"),
        "Mists" => texts.Get("shared.place.mists"),
        "Mists dungeon" or "Mists Dungeon" => texts.Get("shared.place.mistsDungeon"),
        "Abyssal Depths" => texts.Get("shared.place.abyssalDepths"),
        "Ancient Lands" => texts.Get("shared.place.ancientLands"),
        "Hellgate" => texts.Get("shared.place.hellgate"),
        "Expedition" => texts.Get("shared.place.expedition"),
        "Arena" => texts.Get("shared.place.arena"),
        "Island" => texts.Get("shared.place.island"),
        "Hideout" => texts.Get("shared.place.hideout"),
        "Unknown map" => texts.Get("shared.place.unknown"),
        "Unknown" => texts.Get("shared.place.unknownPlace"),
        _ => name
    };

    /// <summary>The two largest units: "2d 5h", "5h 22m", "12m 5s", "45s".</summary>
    public static string Duration(this TextCatalog texts, TimeSpan duration)
    {
        duration = TimeSpan.FromSeconds(Math.Floor(Math.Max(0, duration.TotalSeconds)));
        return duration.TotalDays >= 1 ? texts.Get("shared.time.daysHours", ("days", (int)duration.TotalDays), ("hours", duration.Hours))
            : duration.TotalHours >= 1 ? texts.Get("shared.time.hoursMinutes", ("hours", duration.Hours), ("minutes", duration.Minutes))
            : duration.TotalMinutes >= 1 ? texts.Get("shared.time.minutesSeconds", ("minutes", duration.Minutes), ("seconds", duration.Seconds))
            : texts.Get("shared.time.seconds", ("seconds", duration.Seconds));
    }

    /// <summary>A short day and month in the order the language writes them: "Oct 20", "20 de out.", "10月20日".</summary>
    public static string MonthDay(this TextCatalog texts, DateTime day)
    {
        var culture = texts.Language.Culture;
        return day.ToString(culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal), culture);
    }

    /// <summary>The short name of a day's weekday: "Mon".</summary>
    public static string Weekday(this TextCatalog texts, DateTime day) => day.ToString("ddd", texts.Language.Culture);
}
