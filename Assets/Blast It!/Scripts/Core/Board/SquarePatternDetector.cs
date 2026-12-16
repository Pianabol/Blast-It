
using UnityEngine;

public static class SquarePatternDetector
{
    /// <summary>
    /// Checks whether the clicked cell belongs to
    /// at least one 2x2 square of identical normal items.
    /// </summary>
    public static bool IsPartOfSquare(Cell clickedCell)
    {
        BoardManager board = BoardManager.Instance;

        if (board == null ||
            clickedCell == null ||
            !clickedCell.IsPlayable ||
            !clickedCell.HasItem)
        {
            return false;
        }

        ItemType targetType = clickedCell.CurrentItem.Type;

        // The clicked cell can occupy four different
        // positions within a 2x2 square.
        for (int dx = -1; dx <= 0; dx++)
        {
            for (int dy = -1; dy <= 0; dy++)
            {
                int startX = clickedCell.X + dx;
                int startY = clickedCell.Y + dy;

                if (IsMatchingSquare(
                    board,
                    startX,
                    startY,
                    targetType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static bool HasAnySquare()
    {
        BoardManager board = BoardManager.Instance;

        if (board == null ||
            board.Width < 2 ||
            board.Height < 2)
        {
            return false;
        }

        // Scan each possible 2x2 square exactly once.
        for (int x = 0; x < board.Width - 1; x++)
        {
            for (int y = 0; y < board.Height - 1; y++)
            {
                Cell topLeft = board.GetCell(x, y);

                if (topLeft == null ||
                    !topLeft.IsPlayable ||
                    !topLeft.HasItem)
                {
                    continue;
                }

                if (IsMatchingSquare(
                    board,
                    x,
                    y,
                    topLeft.CurrentItem.Type))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsMatchingSquare(
        BoardManager board,
        int startX,
        int startY,
        ItemType targetType)
    {
        // Avoid out-of-bounds access.
        if (startX < 0 ||
            startY < 0 ||
            startX + 1 >= board.Width ||
            startY + 1 >= board.Height)
        {
            return false;
        }

        // Check all four cells.
        for (int x = startX; x <= startX + 1; x++)
        {
            for (int y = startY; y <= startY + 1; y++)
            {
                Cell cell = board.GetCell(x, y);

                if (cell == null ||
                    !cell.IsPlayable ||
                    !cell.HasItem ||
                    cell.CurrentItem.Type != targetType)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
