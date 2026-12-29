using Genshin.Wiki.Parser.Enum;

namespace Genshin.Wiki.Parser.Models.Parse;

/// <summary>Tipo exportado e prefixo dos seus arquivos, ex.: "npcs" para npcs_01.txt.</summary>
public sealed record ParserRegistration(string Key, ObjectTypeEnum ObjectType);
