using Flibuste.Rules;

namespace Flibuste.Rules.Tests;

/// <summary>Dés pipés : renvoient les valeurs prévues, dans l'ordre.</summary>
public sealed class ScriptedDice(params int[] faces) : IDice
{
    private readonly Queue<int> _faces = new(faces);

    public int Roll() => _faces.Count > 0 ? _faces.Dequeue() : throw new InvalidOperationException("Plus de dés prévus.");
}

public static class TestGames
{
    public const Figure C = Figure.Cannon;
    public const Figure P = Figure.Pirate;
    public const Figure _ = Figure.None;

    /// <summary>Port en (0,0), mer en (1,0) et (2,0), repaire en (3,0).</summary>
    public static Board LineBoard() => Board.Parse("P~~L");

    public static readonly Hex Sea1 = new(1, 0);
    public static readonly Hex Sea2 = new(2, 0);
    public static readonly Hex LairSite = new(3, 0);

    public static LairTile WeakLair(int treasures = 5) =>
        LairTile.Tile("Test", treasures, (1, Figure.Cannon), (2, Figure.Pirate), (null, Figure.Cannon));

    public static Game Started(IDice dice, LairTile? tile = null, int players = 2, params Figure[][] crews)
    {
        var names = Enumerable.Range(1, players).Select(i => $"J{i}").ToList();
        var game = new Game(names, dice, new Random(0), LineBoard(), [tile ?? WeakLair()]);
        for (var i = 0; i < players; i++)
            game.ConfigureShip(i, i < crews.Length ? crews[i] : [C, C, C, P, P, P]);
        game.Start();
        return game;
    }
}
