namespace Flibuste.Rules;

public enum CellKind
{
    Sea,
    Port,
    Lair,
}

/// <summary>Plateau : cases Mer, le port et les emplacements de repaires.</summary>
public sealed class Board
{
    private readonly Dictionary<Hex, CellKind> _cells;

    public Board(IReadOnlyDictionary<Hex, CellKind> cells)
    {
        _cells = new Dictionary<Hex, CellKind>(cells);
        Port = _cells.Single(c => c.Value == CellKind.Port).Key;
    }

    public Hex Port { get; }

    public IReadOnlyDictionary<Hex, CellKind> Cells => _cells;

    public int Columns => _cells.Keys.Max(h => h.Col) + 1;

    public int Rows => _cells.Keys.Max(h => h.Row) + 1;

    public IEnumerable<Hex> LairSites => _cells.Where(c => c.Value == CellKind.Lair).Select(c => c.Key);

    public CellKind? KindOf(Hex hex) => _cells.TryGetValue(hex, out var kind) ? kind : null;

    /// <summary>Le port compte comme une case Mer pour les déplacements.</summary>
    public bool IsNavigable(Hex hex) => KindOf(hex) is CellKind.Sea or CellKind.Port;

    /// <summary>Distance en nombre de cases Mer depuis <paramref name="from"/>, pour chaque case atteignable.</summary>
    public IReadOnlyDictionary<Hex, int> SeaDistancesFrom(Hex from, int maxSteps)
    {
        var distances = new Dictionary<Hex, int> { [from] = 0 };
        var queue = new Queue<Hex>([from]);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var d = distances[current];
            if (d == maxSteps) continue;
            foreach (var next in current.Neighbors())
            {
                if (!IsNavigable(next) || distances.ContainsKey(next)) continue;
                distances[next] = d + 1;
                queue.Enqueue(next);
            }
        }
        return distances;
    }

    /// <summary>
    /// Carte originale (pas celle du jeu de société) : 1 port, 26 cases Mer, 10 repaires.
    /// P = port, ~ = mer, L = repaire, . = terre.
    /// Le port n'a qu'un seul passage entre les récifs, vers la case (0,1).
    /// </summary>
    public static Board Standard() => Parse(
        "P.~L~L~..",
        "~~~~~~~~L",
        "~~~~L~~L~",
        "L~~L~~~~L",
        "L.~.L~...");

    public static Board Parse(params string[] rows)
    {
        var cells = new Dictionary<Hex, CellKind>();
        for (var row = 0; row < rows.Length; row++)
        for (var col = 0; col < rows[row].Length; col++)
        {
            CellKind? kind = rows[row][col] switch
            {
                'P' => CellKind.Port,
                '~' => CellKind.Sea,
                'L' => CellKind.Lair,
                '.' => null,
                var c => throw new ArgumentException($"Caractère de carte inconnu : '{c}'"),
            };
            if (kind is not null) cells[new Hex(col, row)] = kind.Value;
        }
        return new Board(cells);
    }
}
