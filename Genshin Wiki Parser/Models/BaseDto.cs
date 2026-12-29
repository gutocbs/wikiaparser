using Genshin.Wiki.Parser.Enum;

namespace Genshin.Wiki.Parser.Models;

public class BaseDto
{
    public ObjectTypeEnum ObjectType { get; set; }
    public string? Title { get; set; }
} 