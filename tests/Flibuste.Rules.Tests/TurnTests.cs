using Flibuste.Rules;
using static Flibuste.Rules.Tests.TestGames;

namespace Flibuste.Rules.Tests;

public class TurnTests
{
    [Fact]
    public void Game_cannot_start_before_every_ship_is_equipped()
    {
        var game = new Game(["A", "B"], new ScriptedDice(), new Random(0));
        game.ConfigureShip(0, [C, C, C, P, P, P]);
        Assert.Throws<RuleViolationException>(game.Start);
    }

    [Fact]
    public void Ship_cannot_carry_more_than_five_cannons()
    {
        var game = new Game(["A", "B"], new ScriptedDice(), new Random(0));
        Assert.Throws<RuleViolationException>(() => game.ConfigureShip(0, [C, C, C, C, C, C]));
    }

    [Fact]
    public void Equipping_takes_figures_from_the_reserve()
    {
        var game = new Game(["A", "B"], new ScriptedDice(), new Random(0));
        game.ConfigureShip(0, [C, C, P, P, P, _]);
        Assert.Equal(Reserve.InitialCannons - 2, game.Reserve.Cannons);
        Assert.Equal(Reserve.InitialPirates - 3, game.Reserve.Pirates);
    }

    [Fact]
    public void Each_player_takes_two_actions_then_hands_over()
    {
        var game = Started(new ScriptedDice());
        game.Move(Sea1);
        Assert.Equal(2, game.ActionNumber);
        game.Pass();
        Assert.Equal(1, game.CurrentPlayerIndex);
        Assert.Equal(1, game.ActionNumber);
    }

    [Fact]
    public void Moving_is_only_allowed_as_first_action()
    {
        var game = Started(new ScriptedDice());
        game.Pass();
        Assert.Throws<RuleViolationException>(() => game.Move(Sea1));
    }

    [Fact]
    public void Range_equals_the_number_of_pirates()
    {
        var game = Started(new ScriptedDice(), crews: [[C, C, C, C, C, P]]);
        Assert.Equal([Sea1], game.ReachableHexes().Keys);
    }

    [Fact]
    public void A_ship_without_pirates_drifts_one_cell()
    {
        var game = Started(new ScriptedDice(), crews: [[C, C, C, C, C, _]]);
        Assert.Equal([Sea1], game.ReachableHexes().Keys);
    }

    [Fact]
    public void Ships_cannot_sail_through_lairs()
    {
        var game = Started(new ScriptedDice(), crews: [[C, P, P, P, P, P]]);
        Assert.DoesNotContain(LairSite, game.ReachableHexes().Keys);
    }

    [Fact]
    public void Repair_at_sea_changes_at_most_two_slots()
    {
        var game = Started(new ScriptedDice());
        game.Move(Sea1);
        Assert.Throws<RuleViolationException>(() => game.Repair([P, P, P, C, C, C]));
        game.Repair([P, P, C, P, P, P]);
        Assert.Equal(1, game.Players[0].Ship.Cannons);
    }

    [Fact]
    public void Repair_in_port_can_change_everything()
    {
        var game = Started(new ScriptedDice());
        game.Pass();
        game.Repair([P, P, P, C, C, C]);
        Assert.Equal([P, P, P, C, C, C], game.Players[0].Ship.Slots);
    }

    [Fact]
    public void Repair_is_only_allowed_as_second_action()
    {
        var game = Started(new ScriptedDice());
        Assert.Throws<RuleViolationException>(() => game.Repair([P, P, P, C, C, C]));
    }
}
