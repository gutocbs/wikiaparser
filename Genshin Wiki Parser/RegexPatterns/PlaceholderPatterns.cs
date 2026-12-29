using System.Text.RegularExpressions;

namespace Genshin.Wiki.Parser.RegexPatterns;

/// <summary>Avisos e instruções do modelo de página que a wiki deixa em seções ainda não escritas.</summary>
internal static partial class PlaceholderPatterns
{
    // "(To be added.)" em qualquer ponto; sem parênteses, só quando é o texto inteiro
    [GeneratedRegex(@"\(\s*to be added\.?\s*\)|^\s*to be added\.?\s*$", RegexOptions.IgnoreCase)]
    public static partial Regex ToBeAdded();

    [GeneratedRegex(@"Detailed story/lore information goes here\.?|Keep (?:the )?appearance section short and concise[^\n]*?sentences each\.?", RegexOptions.IgnoreCase)]
    public static partial Regex EditorInstruction();

    // Fim de comentário que sobra quando a abertura "<!--" ficou fora da seção
    [GeneratedRegex(@"\s*-->\s*$")]
    public static partial Regex TrailingCommentClose();
}
