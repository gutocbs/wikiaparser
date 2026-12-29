using System.Text.RegularExpressions;
using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Location;
using Genshin.Wiki.Parser.RegexPatterns;

namespace Genshin.Wiki.Parser.Parsers.Location;

public static partial class LocationParser
{
    [GeneratedRegex(@"\{\{\s*If\s*Self\s*\|\s*([^|\}]+)\|\s*([^|\}]+)\|\s*([^|\}]+)\s*\}\}", RegexOptions.IgnoreCase)]
    private static partial Regex IfSelfTemplateRegex();

    // call principal
    public static LocationDto? TryParse(string wikiText, string pageTitle)
    {
        if (string.IsNullOrWhiteSpace(wikiText)) return null;
        if (!TextHelper.ContainsTemplate(wikiText, WikiTemplates.LocationInfobox)) return null;

        LocationDto dto = new LocationDto { Title = pageTitle };

        // 1) Infobox
        string? infobox = TextHelper.ExtractTemplate(WikiTemplates.LocationInfobox, wikiText);
        if (!string.IsNullOrEmpty(infobox))
        {
            Dictionary<string, string> map = TextHelper.ParseTemplateParams(infobox);

            dto.Type    = TextHelper.Get(map, CommonFieldNames.Type);
            dto.Subtype = TextHelper.Get(map, LocationFieldNames.Subtype);
            dto.Region  = TextHelper.Get(map, CommonFieldNames.Region);
            dto.Area    = TextHelper.Get(map, CommonFieldNames.Area);
            dto.Subarea = TextHelper.Get(map, CommonFieldNames.Subarea);
        }

        // 2) Summary do Location Intro (com If Self)
        string? intro = TextHelper.ExtractTemplate(WikiTemplates.LocationIntro, wikiText);
        if (!string.IsNullOrEmpty(intro))
        {
            // resolve {{If Self|<página>|A|B}}
            intro = ResolveIfSelf(intro, pageTitle);
            Dictionary<string, string> introMap = TextHelper.ParseTemplateParams(intro);
            string? descRaw = TextHelper.Get(introMap, CommonFieldNames.Description);
            if (!string.IsNullOrWhiteSpace(descRaw))
                dto.Summary = TextHelper.CleanText(descRaw);
        }

        // 3) NPCs (seção ==NPCs==)
        foreach (string name in ExtractNpcNames(wikiText))
            dto.Npcs.Add(name);

        // 5) Descriptions (seção ==Descriptions== com {{Description|texto|fonte}})
        foreach (LocationDescriptionDto d in ExtractDescriptionsSection(wikiText))
            dto.Descriptions.Add(d);

        // Sinaliza “inválido” se estiver vazio demais (ajuste como preferir)
        bool hasCore =
            !string.IsNullOrWhiteSpace(dto.Type) ||
            !string.IsNullOrWhiteSpace(dto.Region) ||
            !string.IsNullOrWhiteSpace(dto.Summary);
        return hasCore ? dto : null;
    }

    // ---- helpers ----
    private static IEnumerable<string> ExtractNpcNames(string text)
    {
        string? blk = ExtractVisibleSection(text, "NPCs");
        if (blk is null) yield break;

        foreach (string line in blk.Split('\n'))
        {
            if (!line.TrimStart().StartsWith("*", StringComparison.Ordinal)) continue;
            string name = TextHelper.CleanText(line.Replace("*", "").Trim());
            if (!string.IsNullOrWhiteSpace(name))
                yield return name;
        }
    }

    private static IEnumerable<LocationDescriptionDto> ExtractDescriptionsSection(string text)
    {
        string? blk = ExtractVisibleSection(text, "Descriptions");
        if (blk is null) yield break;

        foreach (string body in TextHelper.ExtractTemplates(WikiTemplates.Description, blk))
        {
            // body = "|texto|fonte"; o trecho antes do primeiro '|' é vazio
            List<string> args = SplitArguments(body);
            if (args.Count < 2 || !string.IsNullOrWhiteSpace(args[0])) continue;

            string txt = TextHelper.CleanText(args[1]);
            string src = TextHelper.CleanText(args.ElementAtOrDefault(2));
            if (!string.IsNullOrWhiteSpace(txt))
                yield return new LocationDescriptionDto { Text = txt, Source = TextHelper.NullIfEmpty(src) };
        }
    }

    // Seção sem os comentários HTML, que às vezes escondem itens antigos
    private static string? ExtractVisibleSection(string text, string heading)
    {
        string? section = TextHelper.ExtractRawSection(text, heading);
        return section is null ? null : HtmlPatterns.HtmlComment().Replace(section, "");
    }

    // Separa por '|', exceto dentro de [[links]] e {{templates}}
    private static List<string> SplitArguments(string body)
    {
        List<string> args = new List<string>();
        int depth = 0;
        int start = 0;
        for (int i = 0; i < body.Length; i++)
        {
            ReadOnlySpan<char> rest = body.AsSpan(i);
            if (rest.StartsWith("[[") || rest.StartsWith("{{"))
            {
                depth++;
                i++;
            }
            else if (rest.StartsWith("]]") || rest.StartsWith("}}"))
            {
                depth--;
                i++;
            }
            else if (body[i] == '|' && depth <= 0)
            {
                args.Add(body[start..i]);
                start = i + 1;
            }
        }
        args.Add(body[start..]);
        return args;
    }

    private static string ResolveIfSelf(string raw, string pageTitle)
    {
        return IfSelfTemplateRegex().Replace(raw,
            m =>
            {
                string page = TextHelper.CleanText(m.Groups[1].Value);
                string ifYes = TextHelper.CleanText(m.Groups[2].Value);
                string ifNo  = TextHelper.CleanText(m.Groups[3].Value);
                return page.Equals(pageTitle, StringComparison.OrdinalIgnoreCase) ? ifYes : ifNo;
            });
    }
}
