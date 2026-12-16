
using System.Collections.Generic;

public sealed class TSpecialBehavior : ISpecialItemBehavior
{
    public void CollectTargets(
        Cell origin,
        HashSet<Cell> targets)
    {
        if (origin == null || targets == null)
            return;

        BoardManager board = BoardManager.Instance;
        if (board == null)
            return;

        // Entire horizontal row.
        for (int x = 0; x < board.Width; x++)
        {
            AddTarget(board.GetCell(x, origin.Y), targets);
        }

        // Entire vertical column.
        for (int y = 0; y < board.Height; y++)
        {
            AddTarget(board.GetCell(origin.X, y), targets);
        }
    }

    private static void AddTarget(
        Cell cell,
        HashSet<Cell> targets)
    {
        if (cell != null && cell.IsPlayable &&
            (cell.HasItem ||
             cell.HasGoalItem ||
             cell.HasSpecialItem))
        {
            targets.Add(cell);
        }
    }
}
