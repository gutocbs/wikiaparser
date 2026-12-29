using System.Text.RegularExpressions;
using Genshin.Wiki.Parser.Helpers;

namespace Genshin.Wiki.Parser.Parsers.Character;

public sealed record StorylineContent(string? History, string? Personality, string? Appearance);

/// <summary>Lê as páginas "X/Storyline", que trazem a história e às vezes o perfil do personagem.</summary>
public static partial class StorylineParser
{
    [GeneratedRegex(@"^=+[ \t]*(.+?)[ \t]*=+[ \t]*(?=\r?$)", RegexOptions.Multiline)]
    private static partial Regex HeadingMarkupRegex();

    public static StorylineContent? TryParse(string? wikitext, string? pageTitle)
    {
        if (string.IsNullOrWhiteSpace(wikitext) || string.IsNullOrWhiteSpace(pageTitle)) return null;
        if (!pageTitle.EndsWith(WikiPageMarkers.StorylineSuffix, StringComparison.OrdinalIgnoreCase)) return null;

        StorylineContent content = new StorylineContent(
            History: ReadSection(wikitext, "History") ?? ReadSection(wikitext, "Story"),
            Personality: ReadSection(wikitext, "Personality"),
            Appearance: ReadSection(wikitext, "Appearance"));

        return content is { History: null, Personality: null, Appearance: null } ? null : content;
    }

    // Texto limpo da seção; os títulos das subseções ficam, sem os sinais de "="
    private static string? ReadSection(string wikitext, string heading)
    {
        string? section = TextHelper.ExtractRawSection(wikitext, heading);
        if (section is null) return null;

        string text = TextHelper.CleanText(HeadingMarkupRegex().Replace(section, "$1"));
        return text.Length > 0 ? text : null;
    }
}
