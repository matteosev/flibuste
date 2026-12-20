using Flibuste.Rules;
using static Flibuste.Rules.Tests.TestGames;

namespace Flibuste.Rules.Tests;

public class CombatTests
{
    private static Lair TheLair(Game game) => game.Lairs.Single();

    [Fact]
    public void A_ship_in_port_cannot_attack()
    {
        var game = Started(new ScriptedDice());
        Assert.Empty(game.AttackableLairs());
        Assert.Empty(game.AttackableShips());
    }

    [Fact]
    public void Attacking_reveals_the_lair_and_fills_its_chests()
    {
        var game = Started(new ScriptedDice(5, 5, 5, 5, 5));
        game.Players[0].Ship.Position = Sea2;

        game.AttackLair(LairSite);

        var lair = TheLair(game);
        Assert.True(lair.Revealed);
        Assert.Equal(5, lair.Chests.Sum());
    }

    [Fact]
    public void Each_die_destroys_the_figure_on_the_matching_slot()
    {
        // Le repaire perd son pirate (2) ; il ne peut plus riposter. Le canon sans numéro reste.
        var game = Started(new ScriptedDice(2, 5, 6));
        game.Players[0].Ship.Position = Sea2;

        var report = game.AttackLair(LairSite);

        Assert.Equal([Figure.Pirate, Figure.None, Figure.None], report.Fire.Destroyed);
        Assert.Null(report.Riposte);
        Assert.Equal(AttackOutcome.AttackerWins, report.Outcome);
    }

    [Fact]
    public void Unnumbered_lair_cannons_cannot_be_destroyed()
    {
        var game = Started(new ScriptedDice(1, 1, 1, 6, 6));
        game.Players[0].Ship.Position = Sea2;

        game.AttackLair(LairSite);

        Assert.Equal(1, TheLair(game).Cannons);
    }

    [Fact]
    public void The_lair_fires_back_while_it_has_a_pirate_and_a_cannon()
    {
        // Tir : 1 détruit le canon n°1 ; il reste le canon sans numéro et le pirate.
        // Riposte avec 1 dé : 4 détruit le pirate n°4 du bateau.
        var game = Started(new ScriptedDice(1, 3, 3, 4));
        game.Players[0].Ship.Position = Sea2;

        var report = game.AttackLair(LairSite);

        Assert.Equal([4], report.Riposte!.Dice);
        Assert.Equal(Figure.None, game.Players[0].Ship.SlotAt(4));
        Assert.Equal(AttackOutcome.Stalemate, report.Outcome);
    }

    [Fact]
    public void A_winning_ship_keeps_at_most_six_treasures_aboard()
    {
        var game = Started(new ScriptedDice(2, 6, 6), WeakLair(treasures: 9));
        game.Players[0].Ship.Position = Sea2;

        var report = game.AttackLair(LairSite);

        Assert.Equal(6, game.Players[0].Ship.Treasures);
        Assert.Equal(6, report.ChestsTaken.Sum());
        Assert.Equal(3, TheLair(game).Chests.Sum());
        Assert.False(report.LairLooted);
    }

    [Fact]
    public void A_fully_looted_lair_leaves_the_board()
    {
        var game = Started(new ScriptedDice(2, 6, 6), WeakLair(treasures: 4));
        game.Players[0].Ship.Position = Sea2;

        var report = game.AttackLair(LairSite);

        Assert.True(report.LairLooted);
        Assert.Empty(game.Lairs);
    }

    [Fact]
    public void Treasure_takes_slot_six_and_its_figure_moves_to_a_free_slot()
    {
        var game = Started(new ScriptedDice(2, 6, 6), WeakLair(treasures: 9), crews: [[C, C, _, P, P, P]]);
        game.Players[0].Ship.Position = Sea2;

        game.AttackLair(LairSite);

        var ship = game.Players[0].Ship;
        Assert.Equal(Figure.None, ship.SlotAt(6));
        Assert.Equal(Figure.Pirate, ship.SlotAt(3));
    }

    [Fact]
    public void Chests_are_never_destroyed_by_a_six()
    {
        var game = Started(new ScriptedDice(2, 6, 6), WeakLair(treasures: 9));
        var ship = game.Players[0].Ship;
        ship.Position = Sea2;
        game.AttackLair(LairSite);
        Assert.Equal(Figure.None, ship.Hit(6));
        Assert.Equal(6, ship.Treasures);
    }

    [Fact]
    public void A_lair_that_wins_takes_the_ship_chests()
    {
        // Tir raté (3). Riposte avec 2 canons : 1 détruit le seul canon du bateau, 5 tombe à vide.
        var game = Started(new ScriptedDice(3, 1, 5), crews: [[C, _, _, P, _, _]]);
        var ship = game.Players[0].Ship;
        ship.Position = Sea2;
        ship.AddChests([2]);

        var report = game.AttackLair(LairSite);

        Assert.Equal(AttackOutcome.DefenderWins, report.Outcome);
        Assert.False(ship.CarriesTreasure);
        Assert.Equal(7, TheLair(game).Chests.Sum());
    }

    [Fact]
    public void Ships_on_the_same_cell_can_fight_and_the_winner_steals()
    {
        var dice = new ScriptedDice(1, 2, 3);
        var game = Started(dice, crews: [[C, C, C, P, P, P], [C, _, _, P, P, P]]);
        game.Players[0].Ship.Position = Sea1;
        game.Players[1].Ship.Position = Sea1;
        game.Players[1].Ship.AddChests([3, 1]);

        var report = game.AttackShip(1);

        Assert.Equal(AttackOutcome.AttackerWins, report.Outcome);
        Assert.Equal(4, game.Players[0].Ship.Treasures);
        Assert.False(game.Players[1].Ship.CarriesTreasure);
    }

    [Fact]
    public void Unloading_in_port_secures_treasures_and_can_win_the_game()
    {
        var game = Started(new ScriptedDice());
        var player = game.Players[0];
        player.Secure([3, 3, 3, 3]);
        player.Ship.Position = Sea1;
        player.Ship.AddChests([3, 1]);

        game.Move(game.Board.Port);

        Assert.Equal(16, player.SecuredTreasures);
        Assert.Equal(GamePhase.Finished, game.Phase);
        Assert.Equal([player], game.Winners);
    }

    [Theory]
    [InlineData(new[] { 3, 2, 2 }, 4, 4)]
    [InlineData(new[] { 3, 3, 3 }, 6, 6)]
    [InlineData(new[] { 3 }, 2, 0)]
    [InlineData(new[] { 1, 1, 3 }, 5, 5)]
    public void Best_chests_maximise_treasure_within_capacity(int[] chests, int capacity, int expected)
    {
        Assert.Equal(expected, Game.BestChestsWithin(chests, capacity).Sum());
    }
}
