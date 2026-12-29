using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Character;

namespace Genshin.Wiki.Parser.Parsers.Character;

/// <summary>Lê os campos de família do infobox de personagem, iguais para jogáveis e NPCs.</summary>
internal static class FamilyExtractor
{
    private static readonly HashSet<string> FamilyKeys = new(StringComparer.OrdinalIgnoreCase)
        { "father", "sibling", "mother", "spouse", "child", "relative" };

    /// <summary>Devolve null quando o infobox não tem campos de família e lista vazia quando nenhum está preenchido.</summary>
    public static List<DetailDto>? Extract(Dictionary<string, string> fields)
    {
        List<string> keys = fields.Keys
            .Where(key => FamilyKeys.Any(t => key.Contains(t, StringComparison.OrdinalIgnoreCase)) && !key.Contains("Ref"))
            .ToList();
        if (keys.Count == 0) return null;

        List<DetailDto> family = new List<DetailDto>();
        foreach (string key in keys)
        {
            string? value = TextHelper.Get(fields, key);
            if (string.IsNullOrWhiteSpace(key) || value is null) continue;

            family.Add(new DetailDto
            {
                Title = TextHelper.CleanInline(key),
                Note = TextHelper.CleanInline(value)
            });
        }

        return family;
    }
}
