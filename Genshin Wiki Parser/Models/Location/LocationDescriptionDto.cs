namespace Genshin.Wiki.Parser.Models.Location;

public sealed class LocationDescriptionDto
{
    public string Text { get; set; } = string.Empty;
    public string? Source { get; set; }        // ex: "Blacksmith, Map description"
}