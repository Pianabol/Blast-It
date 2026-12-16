
using System.Collections.Generic;

public sealed class LSpecialBehavior : ISpecialItemBehavior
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

        // 3x3 area centered on the special item.
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = board.GetCell(
                    origin.X + dx,
                    origin.Y + dy
                );

                if (cell != null &&
                    cell.IsPlayable &&
                    (cell.HasItem ||
                     cell.HasGoalItem ||
                     cell.HasSpecialItem))
                {
                    targets.Add(cell);
                }
            }
        }
    }
}
