using Flibuste.Rules;

namespace Flibuste.Rules.Tests;

public class BoardTests
{
    private readonly Board _board = Board.Standard();

    [Fact]
    public void Standard_board_has_one_port_26_sea_cells_and_10_lairs()
    {
        Assert.Single(_board.Cells, c => c.Value == CellKind.Port);
        Assert.Equal(26, _board.Cells.Count(c => c.Value == CellKind.Sea));
        Assert.Equal(10, _board.LairSites.Count());
    }

    [Fact]
    public void Port_has_a_single_passage_to_the_sea()
    {
        Assert.Single(_board.Port.Neighbors(), _board.IsNavigable);
    }

    [Fact]
    public void Every_sea_cell_is_reachable_from_the_port()
    {
        var reachable = _board.SeaDistancesFrom(_board.Port, int.MaxValue);
        Assert.All(_board.Cells.Where(c => c.Value == CellKind.Sea), c => Assert.Contains(c.Key, reachable.Keys));
    }

    [Fact]
    public void Every_lair_can_be_attacked_from_the_sea()
    {
        Assert.All(_board.LairSites, lair => Assert.Contains(lair.Neighbors(), n => _board.KindOf(n) == CellKind.Sea));
    }

    [Fact]
    public void Placeholder_tiles_fit_the_chest_supply()
    {
        Assert.Equal(10, LairTile.Placeholders.Count);
        Assert.True(LairTile.Placeholders.Sum(t => t.Treasures) <= 36);
    }
}
