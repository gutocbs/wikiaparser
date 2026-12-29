namespace Genshin.Wiki.Parser.Models.Character;

public sealed class VoCueDto
{
    public int Index { get; set; }            // 1,2,3...
    public string? Text { get; set; }
    public List<string>? Files { get; set; }
}