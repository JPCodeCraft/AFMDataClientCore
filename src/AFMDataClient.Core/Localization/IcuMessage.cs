using System.Globalization;
using System.Text;

namespace AFMDataClient.Core.Localization;

/// <summary>
/// The website's subset of ICU MessageFormat: <c>{name}</c> arguments, <c>{n, plural, =0 {...} one {...} other {...}}</c>
/// with <c>#</c> for the number, <c>{x, select, ...}</c>, nesting, and apostrophe quoting (<c>''</c> is an apostrophe,
/// <c>'{'</c> a literal brace). It follows icu-format.ts on the website, so one set of scripts checks every translation.
/// The website's <c>selectordinal</c> is left out until an app needs "1st".
/// </summary>
public sealed class IcuMessage
{
    private abstract record Node;
    private sealed record TextNode(string Value) : Node;
    private sealed record ArgumentNode(string Name) : Node;
    private sealed record PoundNode : Node;
    private sealed record PluralNode(string Name, IReadOnlyDictionary<string, IReadOnlyList<Node>> Cases) : Node;
    private sealed record SelectNode(string Name, IReadOnlyDictionary<string, IReadOnlyList<Node>> Cases) : Node;

    private readonly IReadOnlyList<Node> nodes;

    private IcuMessage(IReadOnlyList<Node> nodes) => this.nodes = nodes;

    /// <summary>Reads a message. Throws <see cref="FormatException"/> for syntax outside the subset.</summary>
    public static IcuMessage Parse(string message) => new(new Parser(message).Parse());

    /// <summary>
    /// Fills in the arguments. Whole numbers get group separators; anything else with its own format is passed as text.
    /// A missing argument stays visible as <c>{name}</c>, so the mistake shows on the screen.
    /// </summary>
    public string Format(string languageCode, IReadOnlyDictionary<string, object?> arguments, CultureInfo numbers)
    {
        var output = new StringBuilder();
        Render(nodes, null);
        return output.ToString();

        void Render(IReadOnlyList<Node> parts, string? pound)
        {
            foreach (var node in parts)
            {
                switch (node)
                {
                    case TextNode text:
                        output.Append(text.Value);
                        break;
                    case ArgumentNode argument:
                        output.Append(arguments.GetValueOrDefault(argument.Name) is { } value ? Text(value, numbers) : $"{{{argument.Name}}}");
                        break;
                    case PoundNode:
                        output.Append(pound ?? "#");
                        break;
                    case PluralNode plural:
                        if (Number(arguments.GetValueOrDefault(plural.Name)) is not { } number)
                        {
                            Render(plural.Cases["other"], $"{{{plural.Name}}}");
                            break;
                        }

                        var branch = plural.Cases.GetValueOrDefault("=" + number.ToString(CultureInfo.InvariantCulture))
                            ?? plural.Cases.GetValueOrDefault(PluralRules.Select(languageCode, number))
                            ?? plural.Cases["other"];
                        Render(branch, number.ToString("#,0.###", numbers));
                        break;
                    case SelectNode select:
                        var key = Convert.ToString(arguments.GetValueOrDefault(select.Name), CultureInfo.InvariantCulture) ?? "";
                        Render(select.Cases.GetValueOrDefault(key) ?? select.Cases["other"], pound);
                        break;
                }
            }
        }
    }

    /// <summary>Every argument the message reads, including those of plurals and selects.</summary>
    public IReadOnlySet<string> ArgumentNames()
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        Visit(nodes, node =>
        {
            if (NameOf(node) is { } name) names.Add(name);
        });
        return names;
    }

    /// <summary>The plural arguments with the cases each one writes out.</summary>
    public IReadOnlyList<(string Name, IReadOnlyCollection<string> Cases)> Plurals()
    {
        var found = new List<(string, IReadOnlyCollection<string>)>();
        Visit(nodes, node =>
        {
            if (node is PluralNode plural) found.Add((plural.Name, plural.Cases.Keys.ToArray()));
        });
        return found;
    }

    private static void Visit(IReadOnlyList<Node> parts, Action<Node> visit)
    {
        foreach (var node in parts)
        {
            visit(node);
            var cases = node switch { PluralNode plural => plural.Cases, SelectNode select => select.Cases, _ => null };
            if (cases is null) continue;
            foreach (var branch in cases.Values) Visit(branch, visit);
        }
    }

    private static string? NameOf(Node node) => node switch
    {
        ArgumentNode argument => argument.Name,
        PluralNode plural => plural.Name,
        SelectNode select => select.Name,
        _ => null
    };

    private static string Text(object value, CultureInfo numbers) => value switch
    {
        string text => text,
        int or long or short or byte => ((IFormattable)value).ToString("N0", numbers),
        IFormattable formattable => formattable.ToString(null, numbers),
        _ => value.ToString() ?? ""
    };

    private static double? Number(object? value) => value switch
    {
        null or string => null,
        IConvertible convertible => convertible.ToDouble(CultureInfo.InvariantCulture),
        _ => null
    };

    private sealed class Parser(string message)
    {
        private int index;

        public IReadOnlyList<Node> Parse() => ParseMessage(inPlural: false, nested: false);

        /// <summary>Text and arguments up to the end of the message or the brace that closes the current case.</summary>
        private List<Node> ParseMessage(bool inPlural, bool nested)
        {
            var found = new List<Node>();
            var text = new StringBuilder();
            while (index < message.Length)
            {
                var character = message[index];
                if (character == '\'')
                {
                    ReadApostrophe(text, inPlural);
                }
                else if (character == '{')
                {
                    FlushText();
                    found.Add(ParseArgument(inPlural));
                }
                else if (character == '}')
                {
                    if (!nested) throw Problem("Unmatched \"}\"");
                    break;
                }
                else if (character == '#' && inPlural)
                {
                    FlushText();
                    found.Add(new PoundNode());
                    index++;
                }
                else
                {
                    text.Append(character);
                    index++;
                }
            }

            FlushText();
            return found;

            void FlushText()
            {
                if (text.Length == 0) return;
                found.Add(new TextNode(text.ToString()));
                text.Clear();
            }
        }

        private void ReadApostrophe(StringBuilder text, bool inPlural)
        {
            var next = index + 1 < message.Length ? message[index + 1] : '\0';
            if (next == '\'')
            {
                text.Append('\'');
                index += 2;
                return;
            }

            index++;
            if (next is not ('{' or '}') && !(inPlural && next == '#'))
            {
                text.Append('\'');
                return;
            }

            // Quoted text runs to the next lone apostrophe, or to the end of the message.
            while (index < message.Length)
            {
                if (message[index] == '\'')
                {
                    index++;
                    if (index >= message.Length || message[index] != '\'') return;
                }

                text.Append(message[index++]);
            }
        }

        private Node ParseArgument(bool inPlural)
        {
            index++;
            SkipWhitespace();
            var name = ReadName();
            if (name.Length == 0) throw Problem("Expected an argument name");
            SkipWhitespace();
            if (TryRead('}')) return new ArgumentNode(name);
            if (!TryRead(',')) throw Problem($"Expected \",\" or \"}}\" after \"{name}\"");
            SkipWhitespace();
            var kind = ReadName();
            if (kind is not ("plural" or "select"))
                throw Problem($"Unsupported argument type \"{kind}\" for \"{name}\": format it in code and pass the text in");
            SkipWhitespace();
            if (!TryRead(',')) throw Problem($"Expected \",\" after \"{kind}\"");

            var cases = new Dictionary<string, IReadOnlyList<Node>>(StringComparer.Ordinal);
            while (true)
            {
                SkipWhitespace();
                if (TryRead('}')) break;
                var key = ReadCaseKey();
                if (key.Length == 0) throw Problem($"Expected a case of \"{name}\"");
                SkipWhitespace();
                if (!TryRead('{')) throw Problem($"Expected \"{{\" after case \"{key}\"");
                var branch = ParseMessage(kind == "plural" || inPlural, nested: true);
                if (!TryRead('}')) throw Problem($"Case \"{key}\" of \"{name}\" is not closed");
                if (!cases.TryAdd(key, branch)) throw Problem($"Case \"{key}\" of \"{name}\" appears twice");
            }

            if (!cases.ContainsKey("other")) throw Problem($"\"{name}\" needs an \"other\" case");
            return kind == "select" ? new SelectNode(name, cases) : new PluralNode(name, cases);
        }

        private string ReadName() => ReadWhile(character => char.IsAsciiLetterOrDigit(character) || character == '_');

        private string ReadCaseKey()
        {
            var start = index;
            if (index < message.Length && message[index] == '=') index++;
            ReadWhile(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
            return message[start..index];
        }

        private string ReadWhile(Func<char, bool> accept)
        {
            var start = index;
            while (index < message.Length && accept(message[index])) index++;
            return message[start..index];
        }

        private void SkipWhitespace() => ReadWhile(char.IsWhiteSpace);

        private bool TryRead(char expected)
        {
            if (index >= message.Length || message[index] != expected) return false;
            index++;
            return true;
        }

        private FormatException Problem(string problem) => new($"{problem} at character {index + 1} of \"{message}\"");
    }
}
