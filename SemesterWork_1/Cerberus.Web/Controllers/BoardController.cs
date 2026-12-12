using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("board")]
public class BoardController : SiteController
{
    private static readonly BoardGroup[] Groups =
    [
        new("base-parts", "Части базовой игры",
        [
            new("Стартовый участок", "start", "start-back", 1194),
            new("Промежуточный участок 1", "route-1", "route-1-back"),
            new("Промежуточный участок 2", "route-2", "route-2-back"),
            new("Промежуточный участок 3", "base-3-front", "base-3-back"),
            new("Пристань", "pier", "pier-back", 1194)
        ]),
        new("expansion-parts", "Сокровища преисподней",
        [
            new("Участок дополнения 1", "expansion-1-front", "expansion-1-back"),
            new("Участок дополнения 2", "expansion-2-front", "expansion-2-back"),
            new("Участок дополнения 3", "expansion-3-front", "expansion-3-back")
        ])
    ];

    [Get("index")]
    public IHttpResult Index() => View("Board/Index.html", "Игровое поле", new { Groups });

    private sealed record BoardGroup(string Id, string Title, BoardPart[] Parts);

    private sealed record BoardPart(string Title, string Front, string Back, int Height = 600);
}
