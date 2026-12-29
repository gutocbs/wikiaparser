using Genshin.Wiki.Parser.Models.Character;
using Genshin.Wiki.Parser.Models.Parse;
using Genshin.Wiki.Parser.Models.XML;
using Genshin.Wiki.Parser.Parsers.Character;

namespace Genshin.Wiki.Parser.Services;

/// <summary>
/// Cria os personagens jogáveis e associa a eles as partes que ficam em outras páginas.
/// As partes são guardadas à parte, então o resultado não depende da ordem de leitura.
/// </summary>
public class PlayableCharacterService
{
    private readonly Dictionary<string, PlayableCharacterDto> _charactersByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LoreDto> _loreByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LoreDto> _profileByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, StorylineContent> _storylineByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, VoiceOversDto> _voiceOversByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CompanionDto> _companionByKey = new(StringComparer.OrdinalIgnoreCase);
    // Chave: título completo da página, ex.: "Childe: Foul Legacy"
    private readonly Dictionary<string, NamecardDto> _namecardsByTitle = new(StringComparer.OrdinalIgnoreCase);

    public int CharacterCount => _charactersByKey.Count;

    /// <summary>Conta, para cada parte, os personagens que a têm e as que ficaram sem personagem.</summary>
    public IReadOnlyList<CharacterPartCount> CountParts()
    {
        HashSet<NamecardDto> attachedNamecards = _charactersByKey.Values.Select(c => c.Namecard).OfType<NamecardDto>().ToHashSet();

        return
        [
            new CharacterPartCount("Lore", CountCharacters(c => c.Lore), CountWithoutCharacter(_loreByKey.Keys.Union(_profileByKey.Keys, StringComparer.OrdinalIgnoreCase))),
            new CharacterPartCount("History", CountCharacters(c => c.History),
                CountWithoutCharacter(_storylineByKey.Where(s => s.Value.History is not null).Select(s => s.Key))),
            new CharacterPartCount("VoiceOvers", CountCharacters(c => c.VoiceOvers), CountWithoutCharacter(_voiceOversByKey.Keys)),
            new CharacterPartCount("Companion", CountCharacters(c => c.Companion), CountWithoutCharacter(_companionByKey.Keys)),
            new CharacterPartCount("Namecard", CountCharacters(c => c.Namecard),
                _namecardsByTitle.Values.Count(n => !attachedNamecards.Contains(n))),
        ];
    }

    private int CountCharacters(Func<PlayableCharacterDto, object?> part)
        => _charactersByKey.Values.Count(c => part(c) is not null);

    private int CountWithoutCharacter(IEnumerable<string> keys) => keys.Count(key => !_charactersByKey.ContainsKey(key));

    /// <summary>Retorna true quando a página não deve seguir para os outros services.</summary>
    public bool Set(Page page, string wikiText, string key)
    {
        // Redirecionamentos não têm conteúdo próprio e apagariam uma parte já lida
        if (wikiText.AsSpan().TrimStart().StartsWith(WikiPageMarkers.Redirect, StringComparison.OrdinalIgnoreCase))
            return false;

        // Namecards não têm abas de personagem e também são exportados como item
        if (TrySetNamecard(page, wikiText)) return false;

        if (!ContainsCharacterTabs(wikiText)) return false;

        return page.title.Contains('/') ? SetSubpage(page, wikiText, key) : SetCharacter(page, wikiText, key);
    }

    private static bool ContainsCharacterTabs(string wikiText)
        => wikiText.Contains("Character Tabs", StringComparison.OrdinalIgnoreCase)
           || wikiText.Contains("CharacterTabs", StringComparison.OrdinalIgnoreCase);

    private bool TrySetNamecard(Page page, string wikiText)
    {
        if (!page.title.Contains(':') || !wikiText.Contains(WikiPageMarkers.NamecardAcquisitionText, StringComparison.OrdinalIgnoreCase))
            return false;

        NamecardDto? namecard = NamecardParser.TryParse(wikiText, page.title);
        if (namecard is null) return false;

        _namecardsByTitle[page.title.Trim()] = namecard;
        // O dono pode ser qualquer personagem, porque o título às vezes usa um apelido
        foreach (string characterKey in _charactersByKey.Keys) AttachParts(characterKey);
        return true;
    }

    private bool SetCharacter(Page page, string wikiText, string key)
    {
        PlayableCharacterDto? character = CharacterParser.TryParse(wikiText);
        if (character is null) return false;

        page.About = character;
        _charactersByKey[key] = character;
        AttachParts(key);
        return true;
    }

    private bool SetSubpage(Page page, string wikiText, string key)
    {
        if (HasSuffix(page, WikiPageMarkers.LoreSuffix))
            return SetPart(_loreByKey, key, LoreParser.TryParse(wikiText, page.title));

        if (HasSuffix(page, WikiPageMarkers.ProfileSuffix))
            return SetPart(_profileByKey, key, LoreParser.TryParse(wikiText, page.title));

        if (HasSuffix(page, WikiPageMarkers.StorylineSuffix))
        {
            SetPart(_storylineByKey, key, StorylineParser.TryParse(wikiText, page.title));
            return true; // tem infobox de NPC, mas trata do mesmo personagem
        }

        if (HasSuffix(page, WikiPageMarkers.VoiceOversSuffix))
            return SetPart(_voiceOversByKey, key, VoiceOverParser.TryParse(wikiText, page.title));

        if (HasSuffix(page, WikiPageMarkers.CompanionSuffix))
        {
            SetPart(_companionByKey, key, CompanionParser.TryParse(wikiText, page.title));
            return false; // a mesma página também é exportada como mobília
        }

        return false;
    }

    private static bool HasSuffix(Page page, string suffix)
        => page.title.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    private bool SetPart<TPart>(Dictionary<string, TPart> partsByKey, string key, TPart? part) where TPart : class
    {
        if (part is null) return false;

        partsByKey[key] = part;
        AttachParts(key);
        return true;
    }

    // Único ponto de associação: chamado sempre que chega um personagem ou uma parte
    private void AttachParts(string key)
    {
        if (!_charactersByKey.TryGetValue(key, out PlayableCharacterDto? character)) return;

        StorylineContent? storyline = _storylineByKey.GetValueOrDefault(key);
        // /Profile é o formato atual da wiki e prevalece sobre /Lore em qualquer ordem
        LoreDto? lore = _profileByKey.GetValueOrDefault(key) ?? _loreByKey.GetValueOrDefault(key);
        character.Lore = CompleteLore(lore, storyline, key);
        character.History = storyline?.History;
        character.VoiceOvers = _voiceOversByKey.GetValueOrDefault(key);
        character.Companion = _companionByKey.GetValueOrDefault(key);
        character.Namecard = FindNamecard(key, character);
    }

    // Storyline só preenche o que falta: o valor de /Lore ou /Profile sempre prevalece
    private static LoreDto? CompleteLore(LoreDto? lore, StorylineContent? storyline, string key)
    {
        if (storyline?.Personality is null && storyline?.Appearance is null) return lore;

        lore ??= new LoreDto { Character = key };
        lore.Personality ??= storyline.Personality;
        lore.Appearance ??= storyline.Appearance;
        return lore;
    }

    private NamecardDto? FindNamecard(string key, PlayableCharacterDto character)
    {
        string? title = character.CharacterInformation?.Namecard;
        if (!string.IsNullOrWhiteSpace(title)) return _namecardsByTitle.GetValueOrDefault(title);

        // Sem o campo no infobox, resta o nome antes dos dois-pontos
        return _namecardsByTitle.Values.FirstOrDefault(n => string.Equals(n.Character, key, StringComparison.OrdinalIgnoreCase));
    }
}
