namespace Flibuste.Rules;

public enum GamePhase
{
    /// <summary>Chaque joueur répartit canons et pirates sur son bateau, au port.</summary>
    Setup,
    Playing,
    Finished,
}

/// <summary>
/// Une partie. Toutes les règles passent par cette classe : l'interface ne fait qu'appeler ses méthodes
/// et lire son état. Une action interdite lève une <see cref="RuleViolationException"/>.
/// </summary>
public sealed class Game
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 6;

    private readonly IDice _dice;
    private readonly List<Player> _players;
    private readonly List<Lair> _lairs;
    private readonly HashSet<int> _configured = [];
    private readonly List<string> _log = [];
    private readonly List<Player> _winners = [];

    public Game(IReadOnlyList<string> playerNames, IDice dice, Random? shuffle = null, Board? board = null,
        IReadOnlyList<LairTile>? tiles = null)
    {
        if (playerNames.Count is < MinPlayers or > MaxPlayers)
            throw new ArgumentException($"Il faut entre {MinPlayers} et {MaxPlayers} joueurs.", nameof(playerNames));

        _dice = dice;
        Board = board ?? Board.Standard();
        _players = playerNames.Select((name, i) => new Player(i, name, Board.Port)).ToList();

        var sites = Board.LairSites.ToList();
        var deck = (tiles ?? LairTile.Placeholders).ToList();
        if (deck.Count < sites.Count)
            throw new ArgumentException("Pas assez de tuiles repaire pour le plateau.", nameof(tiles));
        (shuffle ?? Random.Shared).Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(deck));
        _lairs = sites.Select((site, i) => new Lair(site, deck[i])).ToList();
    }

    public Board Board { get; }

    public Reserve Reserve { get; } = new();

    public IReadOnlyList<Player> Players => _players;

    /// <summary>Repaires encore sur le plateau (un repaire pillé de tous ses coffres est retiré).</summary>
    public IReadOnlyList<Lair> Lairs => _lairs;

    public GamePhase Phase { get; private set; } = GamePhase.Setup;

    public int CurrentPlayerIndex { get; private set; }

    public Player CurrentPlayer => _players[CurrentPlayerIndex];

    /// <summary>1 ou 2 : l'action en cours du joueur actif.</summary>
    public int ActionNumber { get; private set; } = 1;

    public IReadOnlyList<Player> Winners => _winners;

    /// <summary>Journal des événements, en français, pour l'affichage.</summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>Trésors à mettre de côté (devant soi) pour gagner, selon le nombre de joueurs.</summary>
    public int TreasuresToWin => _players.Count switch
    {
        2 => 16,
        3 => 13,
        4 => 11,
        5 => 10,
        _ => 9,
    };

    public bool IsConfigured(int playerIndex) => _configured.Contains(playerIndex);

    // ---------- Préparation ----------

    public void ConfigureShip(int playerIndex, IReadOnlyList<Figure> slots)
    {
        RequirePhase(GamePhase.Setup);
        var ship = _players[playerIndex].Ship;
        ApplyCrew(ship, slots, maxChanges: Ship.SlotCount);
        _configured.Add(playerIndex);
    }

    public void Start()
    {
        RequirePhase(GamePhase.Setup);
        if (_configured.Count != _players.Count)
            throw new RuleViolationException("Tous les joueurs doivent d'abord équiper leur bateau.");
        Phase = GamePhase.Playing;
        _log.Add($"La partie commence. {CurrentPlayer.Name} joue en premier.");
    }

    // ---------- Ce que le joueur actif peut faire ----------

    public bool CanMove => Phase == GamePhase.Playing && ActionNumber == 1;

    public bool CanAttack => Phase == GamePhase.Playing && CurrentPlayer.Ship.CanFight && !InPort(CurrentPlayer.Ship);

    public bool CanRepair => Phase == GamePhase.Playing && ActionNumber == 2;

    /// <summary>Cases où le bateau actif peut se rendre, avec leur distance.</summary>
    public IReadOnlyDictionary<Hex, int> ReachableHexes()
    {
        if (!CanMove) return new Dictionary<Hex, int>();
        var ship = CurrentPlayer.Ship;
        return Board.SeaDistancesFrom(ship.Position, ship.MoveRange)
            .Where(kv => kv.Value > 0)
            .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    public IEnumerable<Lair> AttackableLairs() =>
        CanAttack ? _lairs.Where(l => l.Position.IsAdjacentTo(CurrentPlayer.Ship.Position)) : [];

    public IEnumerable<Player> AttackableShips() =>
        CanAttack
            ? _players.Where(p => p != CurrentPlayer && p.Ship.Position == CurrentPlayer.Ship.Position)
            : [];

    // ---------- Actions ----------

    public void Move(Hex destination)
    {
        if (!CanMove) throw new RuleViolationException("Se déplacer n'est possible qu'en 1re action.");
        if (!ReachableHexes().ContainsKey(destination))
            throw new RuleViolationException($"La case {destination} n'est pas atteignable.");

        var player = CurrentPlayer;
        player.Ship.Position = destination;
        _log.Add($"{player.Name} se déplace en {destination}.");

        if (InPort(player.Ship) && player.Ship.CarriesTreasure)
        {
            var chests = player.Ship.TakeAllChests();
            player.Secure(chests);
            _log.Add($"{player.Name} décharge {chests.Sum()} trésor(s) au port.");
            if (CheckEndOfGame()) return;
        }
        NextAction();
    }

    public AttackReport AttackLair(Hex lairPosition)
    {
        var lair = AttackableLairs().FirstOrDefault(l => l.Position == lairPosition)
                   ?? throw new RuleViolationException("Ce repaire ne peut pas être attaqué d'ici.");
        var attacker = CurrentPlayer;

        if (!lair.Revealed)
        {
            lair.Reveal(Reserve);
            _log.Add($"Le repaire {lair.Tile.Name} est révélé : {lair.Chests.Sum()} trésor(s).");
        }

        var fire = Fire(attacker.Ship.Cannons, lair.Hit);
        Volley? riposte = null;
        if (lair.CanFight) riposte = Fire(lair.Cannons, attacker.Ship.Hit);

        var outcome = Resolve(attacker.Ship.CanFight, lair.CanFight);
        List<int> taken = [];
        var looted = false;
        switch (outcome)
        {
            case AttackOutcome.AttackerWins:
                taken = BoardChests(attacker.Ship, lair.Chests);
                lair.RemoveChests(taken);
                if (lair.Chests.Count == 0)
                {
                    lair.ReturnFiguresTo(Reserve);
                    _lairs.Remove(lair);
                    looted = true;
                }
                break;
            case AttackOutcome.DefenderWins:
                taken = attacker.Ship.TakeAllChests();
                lair.AddChests(taken);
                break;
        }

        _log.Add(Describe(attacker.Name, $"le repaire {lair.Tile.Name}", fire, riposte, outcome, taken)
                 + (looted ? " Le repaire est entièrement pillé." : ""));
        FinishAttack();
        return new AttackReport(fire, riposte, outcome, taken, looted);
    }

    public AttackReport AttackShip(int targetPlayerIndex)
    {
        var target = AttackableShips().FirstOrDefault(p => p.Index == targetPlayerIndex)
                     ?? throw new RuleViolationException("Ce bateau ne peut pas être attaqué d'ici.");
        var attacker = CurrentPlayer;

        var fire = Fire(attacker.Ship.Cannons, target.Ship.Hit);
        Volley? riposte = null;
        if (target.Ship.CanFight) riposte = Fire(target.Ship.Cannons, attacker.Ship.Hit);

        var outcome = Resolve(attacker.Ship.CanFight, target.Ship.CanFight);
        List<int> taken = outcome switch
        {
            AttackOutcome.AttackerWins => Steal(target.Ship, attacker.Ship),
            AttackOutcome.DefenderWins => Steal(attacker.Ship, target.Ship),
            _ => [],
        };

        _log.Add(Describe(attacker.Name, $"le bateau de {target.Name}", fire, riposte, outcome, taken));
        FinishAttack();
        return new AttackReport(fire, riposte, outcome, taken, false);
    }

    /// <summary>
    /// Réparer (2e action) : au port, le bateau peut être entièrement rééquipé ;
    /// en mer, seuls 2 emplacements peuvent changer.
    /// </summary>
    public void Repair(IReadOnlyList<Figure> slots)
    {
        if (!CanRepair) throw new RuleViolationException("Réparer n'est possible qu'en 2e action.");
        var ship = CurrentPlayer.Ship;
        ApplyCrew(ship, slots, InPort(ship) ? Ship.SlotCount : 2);
        _log.Add($"{CurrentPlayer.Name} répare son bateau.");
        NextAction();
    }

    /// <summary>Renoncer à l'action en cours.</summary>
    public void Pass()
    {
        RequirePhase(GamePhase.Playing);
        _log.Add($"{CurrentPlayer.Name} passe son action {ActionNumber}.");
        NextAction();
    }

    // ---------- Mécanique interne ----------

    private bool InPort(Ship ship) => ship.Position == Board.Port;

    private Volley Fire(int cannons, Func<int, Figure> hit)
    {
        var dice = new List<int>();
        var destroyed = new List<Figure>();
        for (var i = 0; i < cannons; i++)
        {
            var face = _dice.Roll();
            dice.Add(face);
            var figure = hit(face);
            destroyed.Add(figure);
            Reserve.Return(figure);
        }
        return new Volley(dice, destroyed);
    }

    private static AttackOutcome Resolve(bool attackerCanFight, bool defenderCanFight) =>
        (attackerCanFight, defenderCanFight) switch
        {
            (true, false) => AttackOutcome.AttackerWins,
            (false, true) => AttackOutcome.DefenderWins,
            _ => AttackOutcome.Stalemate,
        };

    private List<int> Steal(Ship from, Ship to)
    {
        var taken = BoardChests(to, from.Chests);
        var remaining = from.TakeAllChests();
        foreach (var chest in taken) remaining.Remove(chest);
        from.AddChests(remaining);
        return taken;
    }

    /// <summary>
    /// Met à bord du bateau vainqueur le meilleur choix de coffres sans dépasser 6 trésors à bord,
    /// puis libère l'emplacement 6 pour les coffres.
    /// </summary>
    private List<int> BoardChests(Ship ship, IReadOnlyList<int> available)
    {
        var taken = BestChestsWithin(available, Ship.MaxTreasuresAboard - ship.Treasures);
        if (taken.Count == 0) return taken;
        ship.AddChests(taken);

        var displaced = ship.SlotAt(Ship.TreasureSlot);
        if (displaced != Figure.None)
        {
            ship.SetSlot(Ship.TreasureSlot, Figure.None);
            var free = Enumerable.Range(1, Ship.SlotCount - 1).FirstOrDefault(n => ship.SlotAt(n) == Figure.None);
            if (free != 0) ship.SetSlot(free, displaced);
            else Reserve.Return(displaced);
        }
        return taken;
    }

    /// <summary>Sous-ensemble de coffres de plus grande valeur totale ne dépassant pas <paramref name="capacity"/>.</summary>
    internal static List<int> BestChestsWithin(IReadOnlyList<int> chests, int capacity)
    {
        int Count(int v) => chests.Count(c => c == v);
        var (threes, twos, ones) = (Count(3), Count(2), Count(1));
        (int a, int b, int c, int sum) best = (0, 0, 0, 0);
        for (var a = 0; a <= threes; a++)
        for (var b = 0; b <= twos; b++)
        for (var c = 0; c <= ones; c++)
        {
            var sum = 3 * a + 2 * b + c;
            // À valeur égale, on préfère moins de coffres (plus de place pour « faire la monnaie » plus tard).
            if (sum > capacity || sum < best.sum || (sum == best.sum && a + b + c >= best.a + best.b + best.c)) continue;
            best = (a, b, c, sum);
        }
        return [.. Enumerable.Repeat(3, best.a), .. Enumerable.Repeat(2, best.b), .. Enumerable.Repeat(1, best.c)];
    }

    private void ApplyCrew(Ship ship, IReadOnlyList<Figure> slots, int maxChanges)
    {
        if (slots.Count != Ship.SlotCount)
            throw new RuleViolationException($"Un bateau a {Ship.SlotCount} emplacements.");
        if (slots.Count(f => f == Figure.Cannon) > Ship.MaxCannons)
            throw new RuleViolationException($"Pas plus de {Ship.MaxCannons} canons à bord.");
        if (slots.Count(f => f == Figure.Pirate) > Ship.MaxPirates)
            throw new RuleViolationException($"Pas plus de {Ship.MaxPirates} pirates à bord.");
        if (ship.CarriesTreasure && slots[Ship.TreasureSlot - 1] != Figure.None)
            throw new RuleViolationException("L'emplacement 6 est occupé par les coffres.");

        var changes = Enumerable.Range(1, Ship.SlotCount).Count(n => ship.SlotAt(n) != slots[n - 1]);
        if (changes > maxChanges)
            throw new RuleViolationException($"Seuls {maxChanges} emplacements peuvent être modifiés ici.");

        foreach (var figure in new[] { Figure.Cannon, Figure.Pirate })
        {
            var needed = slots.Count(f => f == figure) - ship.Slots.Count(f => f == figure);
            if (needed > Reserve.Count(figure))
                throw new RuleViolationException("La réserve n'a plus assez de figurines.");
        }

        for (var n = 1; n <= Ship.SlotCount; n++)
        {
            var old = ship.SlotAt(n);
            if (old == slots[n - 1]) continue;
            Reserve.Return(old);
            Reserve.TryTake(slots[n - 1]);
            ship.SetSlot(n, slots[n - 1]);
        }
    }

    private void FinishAttack()
    {
        if (!CheckEndOfGame()) NextAction();
    }

    private bool CheckEndOfGame()
    {
        var champion = _players.FirstOrDefault(p => p.SecuredTreasures >= TreasuresToWin);
        if (champion is not null)
        {
            _winners.Add(champion);
        }
        else if (_lairs.Count == 0)
        {
            var best = _players.Max(p => p.TotalTreasures);
            _winners.AddRange(_players.Where(p => p.TotalTreasures == best));
        }
        else
        {
            return false;
        }

        Phase = GamePhase.Finished;
        _log.Add($"Fin de la partie. Victoire : {string.Join(", ", _winners.Select(w => w.Name))}.");
        return true;
    }

    private void NextAction()
    {
        if (ActionNumber == 1)
        {
            ActionNumber = 2;
            return;
        }
        ActionNumber = 1;
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % _players.Count;
    }

    private void RequirePhase(GamePhase phase)
    {
        if (Phase != phase) throw new RuleViolationException("Action impossible à ce moment de la partie.");
    }

    private static string Describe(string attacker, string target, Volley fire, Volley? riposte,
        AttackOutcome outcome, IReadOnlyList<int> taken)
    {
        var text = $"{attacker} attaque {target} ({string.Join(" ", fire.Dice)})";
        if (riposte is not null) text += $", riposte ({string.Join(" ", riposte.Dice)})";
        text += outcome switch
        {
            AttackOutcome.AttackerWins => $". {attacker} l'emporte et prend {taken.Sum()} trésor(s).",
            AttackOutcome.DefenderWins => $". La défense l'emporte et prend {taken.Sum()} trésor(s).",
            _ => ". Personne ne l'emporte.",
        };
        return text;
    }
}
