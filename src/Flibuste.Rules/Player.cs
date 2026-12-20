namespace Flibuste.Rules;

public sealed class Player
{
    private readonly List<int> _securedChests = [];

    public Player(int index, string name, Hex port)
    {
        Index = index;
        Name = name;
        Ship = new Ship(port);
    }

    public int Index { get; }

    public string Name { get; }

    public Ship Ship { get; }

    /// <summary>Coffres déchargés au port : posés devant le joueur, ils ne peuvent plus être perdus.</summary>
    public IReadOnlyList<int> SecuredChests => _securedChests;

    public int SecuredTreasures => _securedChests.Sum();

    public int TotalTreasures => SecuredTreasures + Ship.Treasures;

    internal void Secure(IEnumerable<int> chests) => _securedChests.AddRange(chests);
}
