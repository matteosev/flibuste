namespace Flibuste.Rules;

/// <summary>Réserve commune : figurines et coffres disponibles à côté du plateau.</summary>
public sealed class Reserve
{
    public const int InitialCannons = 30;
    public const int InitialPirates = 30;
    public const int ChestsPerValue = 6;

    private readonly Dictionary<int, int> _chests = new() { [1] = ChestsPerValue, [2] = ChestsPerValue, [3] = ChestsPerValue };

    public int Cannons { get; private set; } = InitialCannons;

    public int Pirates { get; private set; } = InitialPirates;

    public IReadOnlyDictionary<int, int> Chests => _chests;

    public int Count(Figure figure) => figure switch
    {
        Figure.Cannon => Cannons,
        Figure.Pirate => Pirates,
        _ => int.MaxValue,
    };

    public bool TryTake(Figure figure)
    {
        switch (figure)
        {
            case Figure.Cannon when Cannons > 0: Cannons--; return true;
            case Figure.Pirate when Pirates > 0: Pirates--; return true;
            case Figure.None: return true;
            default: return false;
        }
    }

    public void Return(Figure figure)
    {
        if (figure == Figure.Cannon) Cannons++;
        else if (figure == Figure.Pirate) Pirates++;
    }

    /// <summary>
    /// Prend des coffres pour atteindre exactement <paramref name="treasures"/> si possible
    /// (sinon le plus près possible en dessous), en privilégiant les gros coffres.
    /// </summary>
    public List<int> TakeChestsFor(int treasures)
    {
        var taken = new List<int>();
        var remaining = treasures;
        foreach (var value in new[] { 3, 2, 1 })
        {
            while (remaining >= value && _chests[value] > 0)
            {
                _chests[value]--;
                taken.Add(value);
                remaining -= value;
            }
        }
        return taken;
    }
}
