namespace Flibuste.Rules;

/// <summary>Bateau d'un joueur : 6 emplacements numérotés, et les coffres à bord.</summary>
public sealed class Ship
{
    public const int SlotCount = 6;
    public const int MaxCannons = 5;
    public const int MaxPirates = 5;
    public const int MaxTreasuresAboard = 6;

    /// <summary>Emplacement qui sert à ranger les coffres (le n° 6).</summary>
    public const int TreasureSlot = 6;

    private readonly Figure[] _slots = new Figure[SlotCount];
    private readonly List<int> _chests = [];

    public Ship(Hex position) => Position = position;

    public Hex Position { get; internal set; }

    /// <summary>Emplacements 1 à 6 (index 0 = emplacement 1).</summary>
    public IReadOnlyList<Figure> Slots => _slots;

    public IReadOnlyList<int> Chests => _chests;

    public int Cannons => _slots.Count(f => f == Figure.Cannon);

    public int Pirates => _slots.Count(f => f == Figure.Pirate);

    public int Treasures => _chests.Sum();

    public bool CarriesTreasure => _chests.Count > 0;

    /// <summary>Il faut au moins un pirate et un canon pour attaquer ou riposter.</summary>
    public bool CanFight => Cannons > 0 && Pirates > 0;

    /// <summary>Nombre maximal de cases de déplacement : le nombre de pirates, ou 1 (le courant).</summary>
    public int MoveRange => Math.Max(1, Pirates);

    public Figure SlotAt(int number) => _slots[number - 1];

    internal void SetSlot(int number, Figure figure) => _slots[number - 1] = figure;

    /// <summary>Un tir sur l'emplacement <paramref name="number"/> renvoie la figurine touchée, ou None.</summary>
    internal Figure Hit(int number)
    {
        // Les coffres ne sont jamais détruits : l'emplacement 6 est occupé par eux.
        if (number == TreasureSlot && CarriesTreasure) return Figure.None;
        var figure = SlotAt(number);
        SetSlot(number, Figure.None);
        return figure;
    }

    internal void AddChests(IEnumerable<int> chests) => _chests.AddRange(chests);

    internal List<int> TakeAllChests()
    {
        var all = _chests.ToList();
        _chests.Clear();
        return all;
    }
}
