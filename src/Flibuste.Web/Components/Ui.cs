using Flibuste.Rules;

namespace Flibuste.Web.Components;

/// <summary>Petits utilitaires d'affichage partagés par les composants.</summary>
public static class Ui
{
    public static readonly string[] PlayerColors = ["#d64545", "#3b6fd6", "#2f9e57", "#d6a32b", "#8a4fd6", "#e07a2e"];

    public static string ColorOf(int playerIndex) => PlayerColors[playerIndex % PlayerColors.Length];

    public const string Coin = "🪙";

    public static string Symbol(Figure figure) => figure switch
    {
        Figure.Cannon => "💣",
        Figure.Pirate => "☠",
        _ => "·",
    };

    public static string Label(Figure figure) => figure switch
    {
        Figure.Cannon => "canon",
        Figure.Pirate => "pirate",
        _ => "vide",
    };

    public static string Die(int face) => face switch
    {
        1 => "⚀", 2 => "⚁", 3 => "⚂", 4 => "⚃", 5 => "⚄", _ => "⚅",
    };

    public static string Chests(IEnumerable<int> chests)
    {
        var list = chests.OrderByDescending(c => c).ToList();
        return list.Count == 0 ? "aucun" : $"{string.Join(" + ", list)} = {list.Sum()}";
    }
}
