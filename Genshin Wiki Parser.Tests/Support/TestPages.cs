using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.XML;
using Genshin.Wiki.Parser.Services;

namespace Genshin.Wiki.Parser.Tests.Support;

/// <summary>Cria páginas em memória e as entrega ao service como o pipeline faz.</summary>
public static class TestPages
{
    public static Page Create(string title, string text)
        => new() { title = title, revision = new Revision { text = new Text { content = text } } };

    public static bool Set(PlayableCharacterService service, Page page)
        => service.Set(page, page.revision.text.content, TextHelper.GetBaseKey(page.title));
}
