using System.Globalization;
using AFMDataClient.Core.Localization;
using AlbionDataAvalonia.Items;
using Xunit;

namespace AFMDataClient.Core.Tests;

public class LocalizationTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    // The expected forms are what Intl.PluralRules gives the website.
    [Theory]
    [InlineData("en", 1, "one")]
    [InlineData("en", 0, "other")]
    [InlineData("pt-br", 0, "one")]
    [InlineData("fr", 1.5, "one")]
    [InlineData("es", 1_000_000, "many")]
    [InlineData("it", 1.5, "other")]
    [InlineData("pl", 1, "one")]
    [InlineData("pl", 22, "few")]
    [InlineData("pl", 12, "many")]
    [InlineData("pl", 21, "many")]
    [InlineData("pl", 1.5, "other")]
    [InlineData("ru", 21, "one")]
    [InlineData("ru", 11, "many")]
    [InlineData("ru", 103, "few")]
    [InlineData("ru", 113, "many")]
    [InlineData("ja", 1, "other")]
    public void Numbers_take_the_plural_form_of_their_language(string language, double value, string expected) =>
        Assert.Equal(expected, PluralRules.Select(language, value));

    [Theory]
    [InlineData(0, "No trades")]
    [InlineData(1, "1 trade on Ashvale's list")]
    [InlineData(2330, "2,330 trades on Ashvale's list")]
    public void Plurals_pick_a_whole_sentence(int count, string expected) =>
        Assert.Equal(expected, Format("{n, plural, =0 {No trades} one {# trade on {name}'s list} other {# trades on {name}'s list}}",
            ("n", count), ("name", "Ashvale")));

    [Theory]
    [InlineData("It''s {n}", "It's 1,250")]
    [InlineData("You've {n}", "You've 1,250")]
    [InlineData("'{n}' is {n}", "{n} is 1,250")]
    [InlineData("{missing}", "{missing}")]
    [InlineData("{mode, select, party {Party #{n}} other {Yours}}", "Party #1,250")]
    public void Quotes_selects_and_missing_arguments_read_as_on_the_website(string message, string expected) =>
        Assert.Equal(expected, Format(message, ("n", 1250), ("mode", "party")));

    [Theory]
    [InlineData("{n")]
    [InlineData("n}")]
    [InlineData("{n, number}")]
    [InlineData("{n, plural, one {# trade}}")]
    [InlineData("{n, plural, one {# trade} other {# trades}")]
    public void Broken_messages_are_refused(string message) => Assert.Throws<FormatException>(() => IcuMessage.Parse(message));

    [Theory]
    [InlineData("pt-PT", "pt-br")]
    [InlineData("es-MX", "es")]
    [InlineData("zh-HK", "zh-tw")]
    [InlineData("zh-Hant-TW", "zh-tw")]
    [InlineData("zh-Hans-HK", "zh-cn")]
    [InlineData("zh-CN", "zh-cn")]
    [InlineData("nl-NL", "en")]
    public void The_system_language_picks_the_closest_app_language(string culture, string expected) =>
        Assert.Equal(expected, AppLanguages.ForCulture(CultureInfo.GetCultureInfo(culture)).Code);

    [Fact]
    public void An_unknown_key_shows_itself_and_embedded_texts_are_found()
    {
        var catalog = TextCatalog.Load("pt-br", typeof(TextCatalog).Assembly);
        Assert.Equal("Cancelar", catalog.Get("shared.actions.cancel"));
        Assert.Equal("shared.nothing", catalog.Get("shared.nothing"));
    }

    [Fact]
    public void Game_names_are_found_in_the_chosen_language_and_fall_back_to_english()
    {
        var names = new GameNames(AppLanguages.Find("pt-br")!);
        names.SetItems(new Dictionary<string, string> { ["T4_POTION_HEAL"] = "Poção de Cura [4.0]", ["T4_2H_BOW"] = "Arco do Adepto [4.0]" });
        names.SetMobs(new Dictionary<string, string> { ["Bear"] = "Urso" });

        Assert.Equal("Arco do Adepto [4.0]", names.Item("T4_2H_BOW", "Adept's Bow [4.0]"));
        Assert.Equal("Adept's Soul [4.0]", names.Item("T4_SOUL", "Adept's Soul [4.0]"));
        Assert.Equal("Unknown item", names.Item(null, "Unknown item"));
        Assert.Equal("Urso", names.Mob("Bear"));
        Assert.Equal("Boar", names.Mob("Boar"));
        // Players type without accents.
        Assert.Equal(["T4_POTION_HEAL"], names.FindItems("pocao"));
        Assert.Equal(["Bear"], names.FindMobs("URSO"));
        Assert.Empty(names.FindItems(" "));
    }

    [Theory]
    [InlineData("", "pt-br", "pt-br")]
    [InlineData("en", "pt-br", "en")]
    [InlineData("unknown", "de", "de")]
    public void Item_names_follow_the_app_until_another_language_is_chosen(string choice, string app, string expected)
    {
        Assert.Equal(expected, GameNames.Use(choice, AppLanguages.Find(app)!).Language.Code);
        GameNames.Use("", AppLanguages.English);
    }

    [Fact]
    public void Shared_texts_are_not_broken() => Assert.Empty(TextProblems.InTranslations(TextProblems.SourceFolder("../../../src/AFMDataClient.Core")));

    private static string Format(string message, params (string Name, object? Value)[] arguments) =>
        IcuMessage.Parse(message).Format("en", arguments.ToDictionary(x => x.Name, x => x.Value), English);

    // Saved sessions and trades keep the English names, so a renamed text must not leave one without its key.
    [Fact]
    public void Shared_words_and_times_have_texts()
    {
        var texts = TextCatalog.Load("en", typeof(LocalizationTests).Assembly);
        string[] places = ["Dungeon", "Static dungeon", "Corrupted Dungeon", "Mists", "Mists dungeon", "Abyssal Depths", "Ancient Lands", "Hellgate", "Expedition", "Arena", "Island", "Hideout", "Unknown map", "Unknown"];
        var portuguese = TextCatalog.Load("pt-br", typeof(LocalizationTests).Assembly);
        Assert.Equal(places, places.Select(name => texts.Place(name)));
        Assert.DoesNotContain(places.Select(name => portuguese.Place(name)), text => text.StartsWith("shared.", StringComparison.Ordinal));
        Assert.Equal("Thetford", portuguese.Place("Thetford"));
        Assert.Equal(["Americas", "Asia", "Europe"], new[] { "Americas", "Asia", "Europe" }.Select(name => texts.Server(name)));
        Assert.Equal(ItemQuality.OptionsWithUnknown.Select(option => option.Name), ItemQuality.OptionsWithUnknown.Select(option => texts.Quality(option.Index)));
        Assert.Equal(["2d 5h", "5h 22m", "12m 5s", "45s"],
            new[] { new TimeSpan(2, 5, 9, 0), new TimeSpan(5, 22, 40), new TimeSpan(0, 12, 5), TimeSpan.FromSeconds(45.9) }.Select(time => texts.Duration(time)));
    }

    [Theory]
    [InlineData("en", "Oct 20")]
    [InlineData("pt-br", "20 de out.")]
    [InlineData("ja", "10月20日")]
    public void Dates_read_in_the_language_order(string language, string expected) =>
        Assert.Equal(expected, TextCatalog.Load(language, typeof(LocalizationTests).Assembly).MonthDay(new DateTime(2026, 10, 20)));
}
