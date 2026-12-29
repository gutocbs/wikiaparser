using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Artifacts;

namespace Genshin.Wiki.Parser.Parsers.Artifact;

public static class ArtifactParser
{

    public static ArtifactPieceDto? TryParse(string? wikitext)
    {
        if (string.IsNullOrWhiteSpace(wikitext)) return null;
        if (!TextHelper.ContainsTemplate(wikitext, WikiTemplates.ArtifactInfobox))
            return null;

        string? box = TextHelper.ExtractTemplateBlock(wikitext, WikiTemplates.ArtifactInfobox);
        if (box is null) return null;

        Dictionary<string, string> f = TextHelper.ParseTemplateFields(box, WikiTemplates.ArtifactInfobox);

        // Campos básicos do infobox
        string? set   = TextHelper.CleanInline(TextHelper.Get(f, ArtifactFieldNames.Set));
        string? piece = TextHelper.CleanInline(TextHelper.Get(f, ArtifactFieldNames.Piece));

        // Descrições
        string? shortDesc = ExtractDescriptionTemplate(wikitext);
        string? longDesc  = ExtractLongDescription(wikitext);

        ArtifactPieceDto dto = new ArtifactPieceDto
        {
            Title      = TextHelper.CleanInline(TextHelper.Get(f, CommonFieldNames.Title) ?? ""),
            Set        = string.IsNullOrWhiteSpace(set) ? null : set,
            Piece      = string.IsNullOrWhiteSpace(piece) ? null : piece,
            ShortDescription = shortDesc,
            LongDescription  = longDesc
        };

        // sanity: precisa pelo menos Set e Piece
        if (dto.Set is null && dto.Piece is null && dto.Title is null)
            return null;

        return dto;
    }

    // ----------------- helpers específicos -----------------

    private static string? ExtractDescriptionTemplate(string text)
    {
        return TextHelper.ExtractDescriptionTemplate(text);
    }

    private static string? ExtractLongDescription(string text)
    {
        return TextHelper.ExtractDescriptionSection(text);
    }
}
