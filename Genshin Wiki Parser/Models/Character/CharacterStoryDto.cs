namespace Genshin.Wiki.Parser.Models.Character;

public sealed class CharacterStoryDto
{
    public string? Title { get; set; }
    public string? Text { get; set; }
    public int? Friendship { get; set; }
    public List<string>? Mentions { get; set; }
}