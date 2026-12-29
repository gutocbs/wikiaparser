using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Genshin.Wiki.Parser.RegexPatterns;

namespace Genshin.Wiki.Parser.Helpers;

public static partial class TextHelper
{
    private static readonly Dictionary<string, string> Replacements = new(StringComparer.OrdinalIgnoreCase)
    {
        { WikiSpecialCases.CataclysmDestruction, WikiSpecialCases.Cataclysm }
    };
    
    // Extrai bloco de template com chaves balanceadas, ex.: {{Character Infobox ... }}
    public static string? ExtractTemplateBlock(string text, string templateName)
    {
        int idx = IndexOfTemplateStart(text, templateName);
        if (idx < 0) return null;

        string block = text[idx..FindTemplateEnd(text, idx, out _)];
        // Tira a casca "{{" + "}}" externa
        if (block.StartsWith(WikiSyntax.TemplateOpen, StringComparison.Ordinal) &&
            block.EndsWith(WikiSyntax.TemplateClose, StringComparison.Ordinal) &&
            block.Length >= 4)
        {
            return block[2..^2].Trim(); // sem as chaves externas
        }
        return block.Trim();
    }

    // Posição logo após o "}}" que fecha o template iniciado em start, ou o fim do texto se ele não for fechado
    private static int FindTemplateEnd(string text, int start, out bool closed)
    {
        closed = false;
        int i = start;
        int depth = 0;

        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '{' && text[i + 1] == '{')
            {
                depth++;
                i += 2;
                continue;
            }
            if (i + 1 < text.Length && text[i] == '}' && text[i + 1] == '}')
            {
                depth--;
                i += 2;
                if (depth == 0)
                {
                    closed = true;
                    break;
                }
                continue;
            }
            i++;
        }

        return i;
    }

    /// <summary>
    /// Indica se o texto usa o template. Como no MediaWiki, espaço e sublinhado no nome são equivalentes.
    /// Usa busca simples em vez de regex porque roda em todas as páginas.
    /// </summary>
    public static bool ContainsTemplate(string text, string templateName)
        => text.Contains(WikiSyntax.TemplateOpen + templateName, StringComparison.OrdinalIgnoreCase)
           || text.Contains(WikiSyntax.TemplateOpen + templateName.Replace(' ', '_'), StringComparison.OrdinalIgnoreCase);

    public static int IndexOfTemplateStart(string text, string templateName)
    {
        // procura "{{Character Infobox" ignorando case e espaços após {{
        Match m = DynamicPatterns.GetTemplateStartRegex(templateName).Match(text);
        return m.Success ? m.Index : -1;
    }

    // Lê linhas com |key = value (suporta multilinha até o próximo |key)
    public static Dictionary<string, string> ParseTemplateFields(string templateContent)
    {
        // Remove o cabeçalho "Character Infobox"
        string content = CharacterPatterns.CharacterInfoboxHeader().Replace(templateContent, "");

        Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? currentKey = null;
        StringBuilder currentValue = new StringBuilder();

        using StringReader reader = new StringReader(content);
        string? line = ReadFieldLine(reader);
        while (line != null)
        {
            // ignora a galeria inteira (é volumosa e irrelevante para o DTO)
            if (line.TrimStart().StartsWith($"{WikiSyntax.FieldPrefix}{CommonFieldNames.Image}", StringComparison.OrdinalIgnoreCase))
            {
                // consome linhas até fechar </gallery> (ou até próximo |key)
                line = ConsumeImageBlock(reader, line);
                continue;
            }

            if (line.StartsWith(WikiSyntax.FieldPrefix, StringComparison.Ordinal))
            {
                // finalize o campo anterior
                if (currentKey != null)
                {
                    dict[currentKey] = CleanValue(currentValue.ToString()) ?? string.Empty;
                }

                // novo campo
                int idx = line.IndexOf('=');
                if (idx > 1)
                {
                    currentKey = NormalizeKey(line[1..idx].Trim());
                    currentValue.Clear();
                    currentValue.Append(line[(idx + 1)..].Trim());
                }
                else
                {
                    // linha com '|' mas sem '=', considera inválida; reseta
                    currentKey = null;
                    currentValue.Clear();
                }
            }
            else
            {
                // continuação de valor multiline
                if (currentKey != null)
                {
                    currentValue.Append('\n');
                    currentValue.Append(line.TrimEnd());
                }
            }

            line = ReadFieldLine(reader);
        }

        // último campo
        if (currentKey != null)
        {
            dict[currentKey] = CleanValue(currentValue.ToString()) ?? string.Empty;
        }

        return dict;
    }

    // Lê a próxima linha sem os comentários que antecedem um campo, ex.: "<!--Info-->|type = Playable"
    private static string? ReadFieldLine(StringReader reader)
    {
        string? line = reader.ReadLine();
        if (line is null || !line.TrimStart().StartsWith("<!--", StringComparison.Ordinal)) return line;

        string withoutComments = HtmlPatterns.LeadingHtmlComments().Replace(line, "");
        return withoutComments.StartsWith(WikiSyntax.FieldPrefix, StringComparison.Ordinal) ? withoutComments : line;
    }

    // Descarta o campo |image, com a galeria se houver, e devolve a próxima linha a processar
    private static string? ConsumeImageBlock(StringReader reader, string line)
    {
        bool inGallery = line.Contains(WikiSyntax.GalleryOpen, StringComparison.OrdinalIgnoreCase)
                         && !line.Contains(WikiSyntax.GalleryClose, StringComparison.OrdinalIgnoreCase);
        string? next;
        while ((next = ReadFieldLine(reader)) != null)
        {
            if (inGallery && next.Contains(WikiSyntax.GalleryClose, StringComparison.OrdinalIgnoreCase))
                return ReadFieldLine(reader);
            // sem galeria, o bloco termina no começo do próximo campo
            if (!inGallery && next.StartsWith(WikiSyntax.FieldPrefix, StringComparison.Ordinal))
                return next;
        }
        return null;
    }

    // Normaliza a chave: remove comentários de fim, espaços e trailing colon
    public static string NormalizeKey(string raw)
    {
        string k = raw.Trim();

        // remove comentários no final da chave (raro, mas aparece)
        k = HtmlPatterns.HtmlComment().Replace(k, "").Trim();

        // alguns dumps têm espaço no final da chave (ex. "weapon ")
        k = k.TrimEnd();

        return k;
    }

    public static string? CleanValue(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return string.Empty;

        string s = v;

        // remove comentários HTML
        s = HtmlPatterns.HtmlComment().Replace(s, "");
        s = HtmlPatterns.UnclosedHtmlComment().Replace(s, "");

        // bullets começam com "*"
        s = TextCleanupPatterns.LeadingBullet().Replace(s, "\n*");

        // [http://url Texto] -> "http://url Texto"
        s = LinkPatterns.ExternalLink().Replace(s, "$1 $2");

        // [[Texto|Exibição]] -> Exibição ; [[Texto]] -> Texto
        s = LinkPatterns.WikiPipeLink().Replace(s, "$2");
        s = LinkPatterns.WikiLink().Replace(s, "$1");

        // Templates COM pipe: {{algo|X}} -> X  (melhor esforço)
        s = TemplatePatterns.TemplateWithPipe().Replace(s, "$1");

        // Templates SEM pipe: {{Cryo}} -> Cryo
        s = TemplatePatterns.TemplateWithoutPipe().Replace(s, "$1");

        // <ref>...</ref> -> extrai URL se houver, senão remove conteúdo
        s = HtmlPatterns.RefTagCapture().Replace(s, m => ExtractUrlOrText(m.Groups[1].Value) ?? "");

        // remove marcação de itálico/negrito do MediaWiki: '', ''', '''''
        s = TextCleanupPatterns.WikiQuoteMarkup().Replace(s, "");

        // entidades simples
        s = s.Replace("&mdash;", "—");

        // normaliza espaços
        s = s.Trim();

        return s;
    }

    public static string NormalizeObtain(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw ?? string.Empty;

        // 1) tenta capturar bullets do tipo "* algo", mesmo que tudo esteja em uma linha
        List<string> items = Regex
            .Matches(raw, @"\*\s*([^\*\r\n]+)")   // captura tudo após cada * até outro * ou quebra
            .Cast<Match>()
            .Select(m => m.Groups[1].Value.Trim())
            .Where(s => s.Length > 0)
            .ToList();

        if (items.Count > 0)
            return string.Join(", ", items);

        // 2) fallback: se não achou bullets, tenta dividir por quebras/; / | e limpar asteriscos residuais
        IEnumerable<string> parts = raw
            .Split(new[] { '\r', '\n', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim().TrimStart('*').Trim())
            .Where(s => s.Length > 0);

        return string.Join(", ", parts);
    }



    public static string? ExtractDescription(string fullText, string infoboxBlock)
    {
        int startIdx = IndexOfTemplateStart(fullText, WikiTemplates.CharacterInfobox);
        if (startIdx < 0) return null;

        string block = WikiSyntax.TemplateOpen + infoboxBlock + WikiSyntax.TemplateClose;
        int after = startIdx + block.Length + 1;

        if (after >= fullText.Length) return null;

        string remainder = fullText[after..];

        // pega até o próximo "==", que marca uma seção
        int endSection = remainder.IndexOf("\n==", StringComparison.Ordinal);
        string search = endSection >= 0 ? remainder[..endSection] : remainder;

        // quebra em linhas, remove vazias
        List<string?> lines = search.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(CleanValue)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        foreach (string? l in lines)
        {
            string candidate = l.Trim();

            // ignora se só tem nome em negrito
            if (TextCleanupPatterns.QuotedOnly().IsMatch(candidate))
                continue;
            
            // ignora se só tem nome em negrito
            if (CharacterPatterns.PlayableOrObtained().IsMatch(candidate))
                continue;

            // preferir frases com " is " ou " was "
            if (CharacterPatterns.IsOrWas().IsMatch(candidate))
                return OneLine(candidate);
        }

        // fallback: primeira linha não-vazia
        return lines.Count > 0 ? OneLine(lines[0]) : null;

        static string OneLine(string s) => TextCleanupPatterns.Whitespace().Replace(s, " ").Trim();
    }


    public static string? ExtractUrlOrText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        // tenta [http://url ...]
        Match m = LinkPatterns.Url().Match(raw);
        if (m.Success) return m.Value;

        // senão, retorna texto limpo
        return CleanValue(raw);
    }

    public static string? Get(Dictionary<string, string> dict, string key)
        => dict.TryGetValue(key, out string? v) ? string.IsNullOrWhiteSpace(v) ? null : v : null;

    public static bool IsEmpty(object? o)
    {
        if (o == null) return true;
        foreach (PropertyInfo p in o.GetType().GetProperties())
        {
            object? v = p.GetValue(o);
            if (v is string s && !string.IsNullOrWhiteSpace(s)) return false;
            if (v is not string && v != null) return false;
        }
        return true;
    }
    
    public static Dictionary<string, string> ParseTemplateFields(string templateContent, string headerName)
    {
        // remove cabeçalho "TemplateName"
        string content = DynamicPatterns.GetTemplateHeaderRegex(headerName).Replace(templateContent, "");

        Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? currentKey = null;
        StringBuilder currentValue = new StringBuilder();

        using StringReader reader = new StringReader(content);
        string? line;
        while ((line = ReadFieldLine(reader)) != null)
        {
            if (line.TrimStart().StartsWith(WikiSyntax.FieldPrefix, StringComparison.Ordinal))
            {
                // fecha o campo anterior
                if (currentKey != null)
                    dict[currentKey] = CleanFieldValue(currentValue.ToString());
                
                int idx = line.IndexOf('=');
                if (idx > 1)
                {
                    currentKey = NormalizeKey(line[1..idx]);
                    currentValue.Clear();
                    currentValue.Append(line[(idx + 1)..].Trim());
                }
                else
                {
                    currentKey = null;
                    currentValue.Clear();
                }
            }
            else
            {
                if (currentKey != null)
                {
                    currentValue.Append('\n');
                    currentValue.Append(line.TrimEnd());
                }
            }
        }

        if (currentKey != null)
            dict[currentKey] = CleanFieldValue(currentValue.ToString()) ?? string.Empty;

        return dict;
    }

    public static string? CleanFieldValue(string v) => CleanText(v);

    public static string CleanText(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return string.Empty;
        if (v.AsSpan().IndexOfAny("<[{\'&\n") < 0)
            return v.Trim();

        string s = v;

        // Cada grupo de regex exige um caractere literal ('<', '[', '{', '\'', '\n'). Se ele não existe no texto
        // naquele ponto, nenhuma regex do grupo casa e o Replace devolveria o mesmo texto: pulamos o grupo.
        if (s.Contains('<'))
        {
            // comentários HTML
            s = HtmlPatterns.HtmlComment().Replace(s, "");
            s = HtmlPatterns.UnclosedHtmlComment().Replace(s, "");

            // <ref>...</ref> → remove (ou poderia extrair URLs, se quiser)
            s = HtmlPatterns.RefTag().Replace(s, "");

            // <p> → quebra; outras tags → remove
            s = HtmlPatterns.ParagraphTag().Replace(s, "\n\n");
            s = HtmlPatterns.BreakTag().Replace(s, "\n");
            s = HtmlPatterns.HtmlTag().Replace(s, "");
        }

        if (s.Contains('['))
        {
            // [http url texto] → "texto" (ou "texto (url)" se preferir)
            s = LinkPatterns.ExternalLink().Replace(s, "$2");

            // links wiki
            s = LinkPatterns.WikiPipeLink().Replace(s, "$2"); // [[A|B]]→B
            s = LinkPatterns.WikiLink().Replace(s, "$1");     // [[A]]→A
            s = LinkPatterns.CategoryLink().Replace(s, "$1");
        }

        if (s.Contains('{'))
        {
            // templates COM pipe: {{x|Y}} → Y (melhor esforço)
            s = TemplatePatterns.TemplateWithPipe().Replace(s, "$1");

            // templates SEM pipe: {{Cryo}} → Cryo ; {{sic|[[Akasha]]}} já caiu na regra com pipe acima
            s = TemplatePatterns.TemplateWithoutPipe().Replace(s, "$1");
        }

        // negrito/itálico de wiki
        if (s.Contains('\''))
            s = TextCleanupPatterns.WikiQuoteMarkup().Replace(s, "");

        // entidades comuns
        s = s.Replace("&mdash;", "—");

        // normaliza quebras múltiplas
        if (s.Contains('\n'))
        {
            s = TextCleanupPatterns.TrailingHorizontalWhitespace().Replace(s, "\n");
            s = TextCleanupPatterns.MultipleNewLines().Replace(s, "\n\n");
        }

        return s.Trim();
    }

    public static string? ReplaceText(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        if (Replacements.Any(x => line.Contains(x.Key)))
        {
            KeyValuePair<string, string> replacement = Replacements.FirstOrDefault(x => line.Contains(x.Key));
            line = line.Replace(replacement.Key, replacement.Value);
        }
        return line;
    }

    public static string? CleanInline(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        ReplaceText(line);
        
        // versão “inline”: não preserva parágrafos
        string t = CleanText(line);
        t = TextCleanupPatterns.Whitespace().Replace(t, " ").Trim();
        return t;
    }
    
    public static string GetBaseKey(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;
        string t = title.Trim();

        // remove namespace se existir (User:, Template:, etc.)
        int colon = t.IndexOf(':');
        if (colon >= 0) t = t[(colon + 1)..];

        // pega só antes da primeira subpágina (/Lore, /Voicelines, etc.)
        int slash = t.IndexOf('/');
        if (slash >= 0) t = t[..slash];

        return t.Trim();
    }

    public static string BaseCharacterFromTitle(string title)
    {
        string t = title.Trim();
        int colon = t.IndexOf(':'); if (colon >= 0) t = t[(colon + 1)..];
        int slash = t.IndexOf('/'); if (slash >= 0) t = t[..slash];
        return t.Trim();
    }

    public static string? StripParens(string? s)
    {
        string t = s.Trim();
        if (t.StartsWith("(", StringComparison.Ordinal) && t.EndsWith(")", StringComparison.Ordinal) && t.Length > 1)
            return t[1..^1].Trim();
        return t;
    }
    
    public static string? ExtractSection(string fullText, string heading)
    {
        // procura "== Heading ==" (varia número de "="; usamos \s* para tolerância)
        Match m = DynamicPatterns.GetSectionHeadingRegex(heading).Match(fullText);
        if (!m.Success) return null;

        int start = m.Index + m.Length;
        // até o próximo heading de mesmo nível (ou qualquer == ... ==)
        Match next = TextCleanupPatterns.AnyHeading().Match(fullText[start..]);
        string section = next.Success ? fullText.Substring(start, next.Index) : fullText[start..];

        // limpa wiki/HTML preservando parágrafos
        string cleaned = CleanText(section);
        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }

    /// <summary>
    /// Remove avisos como "(To be added.)" e instruções do modelo de página; devolve null se não sobrar texto.
    /// </summary>
    public static string? RemovePlaceholders(string? section)
    {
        if (string.IsNullOrWhiteSpace(section)) return null;

        string text = PlaceholderPatterns.TrailingCommentClose().Replace(section, "");
        text = PlaceholderPatterns.EditorInstruction().Replace(text, "");
        text = PlaceholderPatterns.ToBeAdded().Replace(text, "").Trim();
        return text.Trim('|', ' ').Length > 0 ? text : null;
    }

    /// <summary>
    /// Wikitext original de uma seção, com as subseções, até o próximo título de nível igual ou superior.
    /// </summary>
    public static string? ExtractRawSection(string fullText, string heading)
    {
        Match current = DynamicPatterns.GetSectionHeadingRegex(heading).Match(fullText);
        if (!current.Success) return null;

        int level = HeadingLevel(current);
        int start = current.Index + current.Length;

        Match next = TextCleanupPatterns.AnyHeading().Match(fullText, start);
        while (next.Success && HeadingLevel(next) > level) next = next.NextMatch();

        return next.Success ? fullText[start..next.Index] : fullText[start..];
    }

    private static int HeadingLevel(Match heading) => heading.Value.TakeWhile(c => c == '=').Count();

    public static bool ContainsIgnoreCase(string? hay, string needle)
        => hay?.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    public static bool IsUrl(string value) => value.Contains(WikiSyntax.UrlMarker, StringComparison.OrdinalIgnoreCase);

    public static List<string>? ToList(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        // divide por vírgulas / quebras / <br> já devem ter sido normalizadas por CleanInline
        List<string?> list = v.Split(new[] { ',', ';', '/', '|' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => CleanInline(s))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return list.Count > 0 ? list : null;
    }

    public static string? ExtractDescriptionTemplate(string text)
    {
        string? blk = ExtractTemplateBlock(text, "Description");
        if (blk is null) return null;
        Match m = DescriptionPatterns.DescriptionTemplateBody().Match(blk);
        return m.Success ? CleanInline(m.Groups[1].Value) : null;
    }

    public static Match MatchDescriptionTemplate(string text) => DescriptionPatterns.DescriptionTemplate().Match(text);

    public static string? ExtractGalleryContent(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        Match m = HtmlPatterns.GalleryRegex().Match(text);
        return m.Success ? m.Groups[1].Value : null;
    }

    public static string? ExtractDescriptionSection(string text)
    {
        Match m = DescriptionPatterns.DescriptionSection().Match(text);
        if (!m.Success) return null;
        string body = CleanText(m.Groups[1].Value.Trim());
        return string.IsNullOrWhiteSpace(body) ? null : body;
    }

    public static string? ExtractChangeHistoryVersion(string text)
    {
        Match m = CharacterPatterns.ChangeHistoryVersion().Match(text);
        return m.Success ? CleanInline(m.Groups[1].Value) : null;
    }

    public static MatchCollection MatchQuoteTemplates(string text) => DialoguePatterns.QuoteTemplate().Matches(text);

    public static MatchCollection MatchDialogueBlocks(string text) => DialoguePatterns.DialogueBlock().Matches(text);

    // Conteúdo de todos os blocos {{Dialogue Start}} ... {{Dialogue End}} da seção, na ordem
    public static List<string> ExtractDialogueBlocks(string section)
    {
        return MatchDialogueBlocks(section).Select(b => b.Groups["body"].Value.Trim()).ToList();
    }

    public static string RemoveAudioTemplates(string text) => DialoguePatterns.AudioTemplate().Replace(text, "");

    public static List<string>? ExtractAudioFiles(string? text, out string? withoutAudio)
    {
        List<string?> files = new List<string?>();
        withoutAudio = text;

        if (string.IsNullOrEmpty(text)) return null;

        withoutAudio = DialoguePatterns.AudioTemplate().Replace(text, m =>
        {
            string? file = CleanInline(m.Groups[1].Value);
            if (!string.IsNullOrWhiteSpace(file)) files.Add(file);
            return "";
        });

        return files.Count > 0 ? files : null;
    }

    // Contexto de cena: ;(When the player is nearby)
    public static bool TryExtractDialogueContext(string line, out string context)
    {
        context = string.Empty;
        string trimmed = line.Trim();
        if (!trimmed.StartsWith(';')) return false;

        string body = trimmed[1..].TrimStart();
        if (body.Length <= 2 || body[0] != '(' || body[^1] != ')') return false;

        context = body[1..^1];
        return context.Length > 0;
    }

    // Conteúdo de uma linha de diálogo, sem a marcação de recuo da wiki (":", "::", ":;")
    public static bool TryExtractDialogueBody(string line, out string body)
    {
        body = string.Empty;
        string trimmed = line.Trim();
        if (!trimmed.StartsWith(':')) return false;

        body = trimmed.TrimStart(':', ';', ' ', '\t');
        return true;
    }

    public static bool StartsWithDialogueIcon(string text) => DialoguePatterns.DialogueIconStart().IsMatch(text);

    public static bool ContainsDialogueIcon(string text) => DialoguePatterns.DialogueIcon().IsMatch(text);

    public static string RemoveDialogueIcons(string text) => DialoguePatterns.DialogueIcon().Replace(text, "");

    public static decimal? ToDecimal(string? s)
        => decimal.TryParse((s ?? "").Trim(), System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out decimal n) ? n : null;

    public static int? ToInt(string? s)
        => int.TryParse((s ?? "").Trim(), out int n) ? n : null;

    public static decimal? ToPercent(Dictionary<string,string> f, string key)
    {
        if (!f.TryGetValue(key, out string? raw) || string.IsNullOrWhiteSpace(raw)) return null;
        raw = raw.Trim().TrimEnd('%');
        return ToDecimal(raw);
    }

    public static string? ExtractFileFromCell(string cell)
    {
        // procura [[File:...]]
        Match m = TableCellPatterns.FileCell().Match(cell);
        if (m.Success) return m.Groups[1].Value.Trim();
        return CleanCell(cell);
    }

    public static string CleanCell(string s)
    {
        string t = s;

        // <br> vira " - " pra juntar partes
        t = TableCellPatterns.CellBreak().Replace(t, " - ");

        // remove <small>...</small>
        t = HtmlPatterns.SmallTag().Replace(t, "$1");

        // remove itálico/bold wiki ''...''
        t = TextCleanupPatterns.WikiApostropheMarkup().Replace(t, "");

        // tira refs
        t = HtmlPatterns.RefTagOrSelfClosing().Replace(t, "");

        // desmarca link simples [[A|B]] / [[A]]
        t = TableCellPatterns.CellWikiPipeLink().Replace(t, "$2");
        t = TableCellPatterns.CellWikiLink().Replace(t, "$1");

        // html entities comuns
        t = t.Replace("&mdash;", "—").Replace("&ndash;", "–");

        return CleanInline(t);
    }
    
    public static int? TryInt(string? s) => int.TryParse((s ?? "").Trim(), out int n) ? n : null;

    public static string NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public static string StripNowiki(string s) => string.IsNullOrEmpty(s) ? s : HtmlPatterns.NoWikiTag().Replace(s, "");

    // Conteúdo do primeiro template com esse nome, sem as chaves e sem o nome
    public static string ExtractTemplate(string name, string text) => ExtractTemplates(name, text).FirstOrDefault();

    public static Dictionary<string, string> ParseTemplateParams(string body)
    {
        Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(body)) return dict;

        // | key = value   (para; até próximo | ou fim de template)
        foreach (Match m in TemplatePatterns.TemplateParam().Matches(body))
        {
            string k = m.Groups["k"].Value.Trim();
            string v = m.Groups["v"].Value.Trim();
            dict[k] = v;
        }
        return dict;
    }
    
    public static IEnumerable<string> ExtractTemplates(string name, string text)
    {
        Regex startRegex = DynamicPatterns.GetTemplateStartRegex(name);
        Match m = startRegex.Match(text);
        while (m.Success)
        {
            int end = FindTemplateEnd(text, m.Index, out bool closed);
            int bodyEnd = closed ? end - WikiSyntax.TemplateClose.Length : end;
            yield return text[(m.Index + m.Length)..bodyEnd];

            m = startRegex.Match(text, end);
        }
    }
}
