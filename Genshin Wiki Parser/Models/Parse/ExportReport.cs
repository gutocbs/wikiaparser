namespace Genshin.Wiki.Parser.Models.Parse;

/// <summary>Quantidade de itens exportados de um tipo e de arquivos gravados.</summary>
public sealed record TypeCount(string Key, int Count, int Files = 0);

/// <summary>Personagens que têm a parte e partes que ficaram sem personagem.</summary>
public sealed record CharacterPartCount(string Name, int Attached, int WithoutCharacter);

/// <summary>Contagens de uma exportação, usadas para o resumo e os avisos no console.</summary>
public sealed record ExportReport(
    int PagesRead,
    int PagesExported,
    int Characters,
    IReadOnlyList<TypeCount> Types,
    IReadOnlyList<CharacterPartCount> Parts)
{
    /// <summary>Partes de execuções anteriores apagadas da pasta de saída.</summary>
    public IReadOnlyList<string> OldFilesRemoved { get; init; } = [];

    /// <summary>Partes de execuções anteriores que não puderam ser apagadas, por exemplo por estarem em uso.</summary>
    public IReadOnlyList<string> OldFilesNotRemoved { get; init; } = [];
}
