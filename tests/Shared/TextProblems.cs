using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AFMDataClient.Core.Localization;

namespace AFMDataClient.Core.Tests;

/// <summary>
/// Finds broken app texts: files that don't read, arguments a translation dropped or invented, missing plural forms,
/// and keys the source asks for that English doesn't have. Each client's tests compile this file too. Texts that still
/// wait for a translation are not a problem here, because they show in English; the website's i18n:check lists those.
/// </summary>
public static partial class TextProblems
{
    private static readonly string CoreFolder = SourceFolder("../../src/AFMDataClient.Core");

    /// <summary>A folder relative to the test file that asks for it.</summary>
    public static string SourceFolder(string relative, [CallerFilePath] string testFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, relative));

    /// <summary>Problems in the text files under a project's Localization folder.</summary>
    public static IReadOnlyList<string> InTranslations(string projectFolder)
    {
        var problems = new List<string>();
        var english = Read(projectFolder, AppLanguages.English.Code);
        if (english.Count == 0) problems.Add($"{projectFolder} has no English texts.");
        foreach (var language in AppLanguages.All)
        {
            foreach (var (key, text) in Read(projectFolder, language.Code))
            {
                var where = $"{language.Code} {key}";
                if (!english.TryGetValue(key, out var source))
                {
                    problems.Add($"{where}: English has no such key");
                    continue;
                }

                try
                {
                    var message = IcuMessage.Parse(text);
                    if (!message.ArgumentNames().SetEquals(IcuMessage.Parse(source).ArgumentNames()))
                        problems.Add($"{where}: its arguments differ from English");
                    foreach (var (name, cases) in message.Plurals())
                    {
                        var missing = PluralRules.Categories(language.Code).Except(cases).ToArray();
                        if (missing.Length > 0) problems.Add($"{where}: \"{name}\" needs {string.Join(", ", missing)}");
                    }
                }
                catch (FormatException error)
                {
                    problems.Add($"{where}: {error.Message}");
                }
            }
        }

        return problems;
    }

    /// <summary>Keys that a client's code and XAML ask for by name and English doesn't have.</summary>
    public static IReadOnlyList<string> InSources(string projectFolder)
    {
        var known = Read(projectFolder, AppLanguages.English.Code).Keys.Concat(Read(CoreFolder, AppLanguages.English.Code).Keys).ToHashSet(StringComparer.Ordinal);
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(projectFolder, "*.*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".xaml" or ".axaml")
            .Where(file => !file.Contains($"{separator}obj{separator}") && !file.Contains($"{separator}bin{separator}"))
            .SelectMany(file => UsedKey().Matches(File.ReadAllText(file))
                .Select(match => match.Groups["key"].Value)
                .Where(key => !known.Contains(key))
                .Select(key => $"{Path.GetFileName(file)}: no English text for \"{key}\""))
            .ToArray();
    }

    private static Dictionary<string, string> Read(string projectFolder, string languageCode)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var scope in Directory.EnumerateDirectories(Path.Combine(projectFolder, "Localization", "translations")))
        {
            var file = Path.Combine(scope, $"{languageCode}.json");
            if (!File.Exists(file)) continue;
            using var stream = File.OpenRead(file);
            TextCatalog.ReadFile(stream, Path.GetFileName(scope), texts);
        }

        return texts;
    }

    // {l:T settings.title} in XAML and AppText.Get("settings.title") in code. A key put together in code isn't checked.
    [GeneratedRegex("""(?:\{l:T\s+|AppText\.(?:Get|Phrase)\(\s*")(?<key>[A-Za-z][\w.]*\w)["\s}]""")]
    private static partial Regex UsedKey();
}
