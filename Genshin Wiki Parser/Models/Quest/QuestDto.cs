using Genshin.Wiki.Parser.Enum;

namespace Genshin.Wiki.Parser.Models.Quest;

public sealed class QuestDto : BaseDto
{
    public QuestDto()
    {
        ObjectType = ObjectTypeEnum.Quest;
    }
    
    public int? Id { get; set; }
    public string? Type { get; set; }          // Story, Archon, World, Hangout...
    public string? Chapter { get; set; }       // ex: "Historia Antiqua Chapter"
    public int? ActNum { get; set; }          // 2
    public string? Act { get; set; }           // "No Mere Stone"
    public int? Part { get; set; }            // 1
    public string? Character { get; set; }     // "Zhongli"

    // Localização
    public string? StartLocation { get; set; }
    public string? Region { get; set; }
    public string? Area { get; set; }
    public string? Subarea { get; set; }

    // Elenco
    public List<string> Characters { get; set; } = new();

    // Conteúdo
    public string? Description { get; set; }        // {{Quest Description|...}}

    // Diálogo (estrutura leve)
    public List<DialogueSection> Dialogues { get; set; } = new();
}
