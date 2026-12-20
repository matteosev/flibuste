namespace Flibuste.Rules;

/// <summary>
/// Case hexagonale en coordonnées « offset » (colonnes décalées, hexagones à sommet plat) :
/// les colonnes impaires sont décalées d'une demi-case vers le bas.
/// </summary>
public readonly record struct Hex(int Col, int Row)
{
    private static readonly (int dc, int dr)[] EvenColOffsets = [(+1, -1), (+1, 0), (0, -1), (0, +1), (-1, -1), (-1, 0)];
    private static readonly (int dc, int dr)[] OddColOffsets = [(+1, 0), (+1, +1), (0, -1), (0, +1), (-1, 0), (-1, +1)];

    public IEnumerable<Hex> Neighbors()
    {
        var offsets = (Col & 1) == 0 ? EvenColOffsets : OddColOffsets;
        foreach (var (dc, dr) in offsets)
            yield return new Hex(Col + dc, Row + dr);
    }

    public bool IsAdjacentTo(Hex other) => Neighbors().Contains(other);

    public override string ToString() => $"({Col},{Row})";
}
