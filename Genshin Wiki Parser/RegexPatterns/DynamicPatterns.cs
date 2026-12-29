using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Genshin.Wiki.Parser.RegexPatterns;

internal static partial class DynamicPatterns
{
    private static readonly ConcurrentDictionary<string, Regex> TemplateStartRegexCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, Regex> TemplateHeaderRegexCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, Regex> SectionHeadingRegexCache = new(StringComparer.OrdinalIgnoreCase);

    // Como no MediaWiki, espaço e sublinhado no nome do template são equivalentes
    private static string TemplateNamePattern(string name) => string.Join("[ _]+", name.Split(' ').Select(Regex.Escape));

    public static Regex GetTemplateStartRegex(string templateName)
        => TemplateStartRegexCache.GetOrAdd(templateName, static name =>
            new Regex(@"\{\{\s*" + TemplateNamePattern(name) + @"\b", RegexOptions.IgnoreCase | RegexOptions.Compiled));

    public static Regex GetTemplateHeaderRegex(string headerName)
        => TemplateHeaderRegexCache.GetOrAdd(headerName, static name =>
            new Regex(@"^\s*" + TemplateNamePattern(name) + @"\b", RegexOptions.IgnoreCase | RegexOptions.Compiled));

    public static Regex GetSectionHeadingRegex(string heading)
        => SectionHeadingRegexCache.GetOrAdd(heading, static name =>
            new Regex(@"^=+\s*" + Regex.Escape(name) + @"\s*=+\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled));
}