namespace Flibuste.Rules;

/// <summary>Emplacement d'une tuile repaire. <see cref="Number"/> null : canon indestructible.</summary>
public sealed record LairSlotDefinition(int? Number, Figure Figure);

/// <summary>Face cachée d'une tuile repaire : sa force et son nombre de trésors.</summary>
public sealed record LairTile(string Name, int Treasures, IReadOnlyList<LairSlotDefinition> Slots)
{
    /// <summary>
    /// Les 10 tuiles du jeu, relevées sur la boîte. Les numéros suivent l'ordre des emplacements sur la tuile
    /// (1 à 4 au plus) ; null = canon sans numéro, indestructible. Total des trésors : 36, soit tous les coffres.
    /// Les noms sont propres à cette adaptation.
    /// </summary>
    public static IReadOnlyList<LairTile> Standard { get; } =
    [
        Tile("Crique", 2, (1, Figure.Cannon), (2, Figure.Pirate)),
        Tile("Grotte", 2, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Pirate)),
        Tile("Récif", 3, (1, Figure.Pirate), (null, Figure.Cannon), (null, Figure.Cannon)),
        Tile("Lagon", 3, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Pirate), (4, Figure.Pirate)),
        Tile("Falaise", 3, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Pirate), (4, Figure.Pirate)),
        Tile("Comptoir", 4, (1, Figure.Pirate), (2, Figure.Pirate), (null, Figure.Cannon)),
        Tile("Tour", 4, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Cannon), (4, Figure.Pirate), (null, Figure.Cannon)),
        Tile("Repaire des Brumes", 5, (1, Figure.Pirate), (2, Figure.Pirate), (3, Figure.Pirate), (null, Figure.Cannon)),
        Tile("Citadelle", 5, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Pirate), (4, Figure.Pirate), (null, Figure.Cannon)),
        Tile("Forteresse", 5, (1, Figure.Cannon), (2, Figure.Cannon), (3, Figure.Cannon), (4, Figure.Pirate), (null, Figure.Cannon), (null, Figure.Cannon)),
    ];

    public static LairTile Tile(string name, int treasures, params (int? number, Figure figure)[] slots) =>
        new(name, treasures, slots.Select(s => new LairSlotDefinition(s.number, s.figure)).ToList());
}

/// <summary>Repaire posé sur le plateau, face cachée tant qu'il n'a pas été attaqué.</summary>
public sealed class Lair
{
    private readonly Figure[] _figures;
    private readonly List<int> _chests = [];

    public Lair(Hex position, LairTile tile)
    {
        Position = position;
        Tile = tile;
        _figures = new Figure[tile.Slots.Count];
    }

    public Hex Position { get; }

    public LairTile Tile { get; }

    public bool Revealed { get; private set; }

    /// <summary>Figurine présente sur chaque emplacement de la tuile (même ordre que <see cref="LairTile.Slots"/>).</summary>
    public IReadOnlyList<Figure> Figures => _figures;

    public IReadOnlyList<int> Chests => _chests;

    public int Cannons => _figures.Count(f => f == Figure.Cannon);

    public int Pirates => _figures.Count(f => f == Figure.Pirate);

    public bool CanFight => Cannons > 0 && Pirates > 0;

    internal void Reveal(Reserve reserve)
    {
        if (Revealed) return;
        Revealed = true;
        for (var i = 0; i < _figures.Length; i++)
        {
            var wanted = Tile.Slots[i].Figure;
            _figures[i] = reserve.TryTake(wanted) ? wanted : Figure.None;
        }
        _chests.AddRange(reserve.TakeChestsFor(Tile.Treasures));
    }

    internal Figure Hit(int number)
    {
        for (var i = 0; i < _figures.Length; i++)
        {
            if (Tile.Slots[i].Number != number || _figures[i] == Figure.None) continue;
            var figure = _figures[i];
            _figures[i] = Figure.None;
            return figure;
        }
        return Figure.None;
    }

    internal void AddChests(IEnumerable<int> chests) => _chests.AddRange(chests);

    internal void RemoveChests(IEnumerable<int> chests)
    {
        foreach (var chest in chests) _chests.Remove(chest);
    }

    internal void ReturnFiguresTo(Reserve reserve)
    {
        for (var i = 0; i < _figures.Length; i++)
        {
            reserve.Return(_figures[i]);
            _figures[i] = Figure.None;
        }
    }
}
