using System.Text.RegularExpressions;

namespace Cerberus.Web.Services;

internal sealed record HeroActionChoice(string Cost, string Effect);

internal sealed record HeroActionDetails(string Id, HeroActionChoice First, HeroActionChoice Second);

internal static class HeroActionEffects
{
    private const string Free = "Без платы.";
    private const string MoveDie = "Сдвиньте кубик скорости на 1 клетку вперёд по шкале ярости.";
    private const string IncreaseSpeed = "Увеличьте число на кубике скорости на 1.";
    private const string DecreaseSpeed = "Уменьшите число на кубике скорости на 1.";
    private const string ReturnActions = "Верните на руку все свои карты действий, включая эту.";

    private static readonly Regex ImageName = new(
        @"/(?<hero>scholar|adventurer|bowler|corgi|military|pink|green)-0(?<number>[1-4])-(?<side>front|back)\.webp\z");

    // The backs of the adventurer and pink hero scans show actions in this order.
    private static readonly int[] AlternateBackOrder = [1, 3, 4, 2];

    public static IReadOnlyList<HeroActionDetails> All { get; } =
    [
        new("front-1",
            new(MoveDie, "Возьмите 2 карты поддержки."),
            new(MoveDie, "Вы и двое выбранных вами других героев берёте по 1 карте поддержки.")),
        new("front-2",
            new(MoveDie, "Ваш герой идёт на 2 клетки вперёд."),
            new(MoveDie, "Переместите двух других героев вперёд: одного на 3 клетки, второго на 1.")),
        new("front-3",
            new(IncreaseSpeed, "Ваш герой идёт на 2 клетки вперёд, другой выбранный герой — на 1."),
            new("Сбросьте 1 карту поддержки.", "Ваш герой идёт на 1 клетку вперёд, другой выбранный герой — на 2.")),
        new("front-4",
            new(MoveDie, $"Возьмите 1 карту поддержки. {ReturnActions}"),
            new(MoveDie, $"{ReturnActions} Затем тайно посмотрите одну закрытую лодку или вслепую поменяйте две закрытые лодки местами.")),
        new("back-1",
            new(Free, IncreaseSpeed),
            new(DecreaseSpeed, "Возьмите 2 карты коварства. Другой выбранный сторонник Цербера берёт 1 карту коварства.")),
        new("back-2",
            new("Переместите одного героя на 1 клетку вперёд.", "Переместите трёх других героев на 1 клетку назад каждого."),
            new(Free, MoveDie)),
        new("back-3",
            new(Free, "Переместите Цербера на 1 клетку вперёд."),
            new(Free, "Возьмите 1 карту коварства.")),
        new("back-4",
            new(Free, ReturnActions),
            new("Переместите одного героя на 2 клетки вперёд.", $"Возьмите 1 карту коварства. {ReturnActions}"))
    ];

    public static string GetId(string path)
    {
        Match image = ImageName.Match(path);
        if (!image.Success)
            return "";

        string side = image.Groups["side"].Value;
        int number = int.Parse(image.Groups["number"].Value);
        if (side == "back" && image.Groups["hero"].Value is "adventurer" or "pink")
            number = AlternateBackOrder[number - 1];

        return $"{side}-{number}";
    }
}
