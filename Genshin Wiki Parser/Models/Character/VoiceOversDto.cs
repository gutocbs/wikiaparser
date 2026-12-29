namespace Genshin.Wiki.Parser.Models.Character;

public sealed class VoiceOversDto
{
    public string? Character { get; set; }
    public List<VoStoryLineDto>? Story { get; set; }
    public Dictionary<string, List<VoCueDto>>? Combat { get; set; }
}