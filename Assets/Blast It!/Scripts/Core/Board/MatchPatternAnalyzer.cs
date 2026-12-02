
using System.Collections.Generic;
using UnityEngine;

// Recognized special match patterns.
public enum MatchPatternShape
{
    L,
    T,
    Cross
}

// Read-only result of a detected match pattern.
public sealed class MatchPatternResult
{
    public MatchPatternShape Shape { get; }
    public Cell Pivot { get; }
    public ItemType ItemType { get; }
    public IReadOnlyList<Cell> Cells { get; }

    public MatchPatternResult(
        MatchPatternShape shape,
        Cell pivot,
        ItemType itemType,
        List<Cell> cells)
    {
        Shape = shape;
        Pivot = pivot;
        ItemType = itemType;
        Cells = cells;
    }
}

// Pure board analysis.
// No MonoBehaviour, animations or GameObjects.
public static class MatchPatternAnalyzer
{
    public static List<MatchPatternResult> Analyze(
        IReadOnlyList<Cell> matchedCells)
    {
        List<MatchPatternResult> results = new();

        BoardManager board = BoardManager.Instance;

        if (board == null || matchedCells == null)
            return results;

        foreach (Cell pivot in matchedCells)
        {
            if (pivot == null ||
                !pivot.IsPlayable ||
                !pivot.HasItem)
                continue;

            ItemType type = pivot.CurrentItem.Type;

            // Count contiguous matching items in each direction.
            int left = CountDirection(
                board, pivot, -1, 0, type);

            int right = CountDirection(
                board, pivot, 1, 0, type);

            int up = CountDirection(
                board, pivot, 0, 1, type);

            int down = CountDirection(
                board, pivot, 0, -1, type);

            int horizontalLength = left + 1 + right;
            int verticalLength = down + 1 + up;

            // A special intersection requires
            // at least 3 matching items on both axes.
            if (horizontalLength < 3 ||
                verticalLength < 3)
                continue;

            bool horizontalSplit = left > 0 && right > 0;
            bool verticalSplit = up > 0 && down > 0;

            MatchPatternShape shape;

            if (horizontalSplit && verticalSplit)
            {
                shape = MatchPatternShape.Cross;
            }
            else if (horizontalSplit || verticalSplit)
            {
                shape = MatchPatternShape.T;
            }
            else
            {
                shape = MatchPatternShape.L;
            }

            // Collect every cell belonging to both runs.
            // The pivot is added only once.
            List<Cell> patternCells = new(
                horizontalLength + verticalLength - 1
            );

            for (int x = pivot.X - left;
                 x <= pivot.X + right;
                 x++)
            {
                patternCells.Add(
                    board.GetCell(x, pivot.Y)
                );
            }

            for (int y = pivot.Y - down;
                 y <= pivot.Y + up;
                 y++)
            {
                if (y == pivot.Y)
                    continue;

                patternCells.Add(
                    board.GetCell(pivot.X, y)
                );
            }

            results.Add(
                new MatchPatternResult(
                    shape,
                    pivot,
                    type,
                    patternCells
                )
            );
        }

        return results;
    }

    private static int CountDirection(
        BoardManager board,
        Cell origin,
        int dx,
        int dy,
        ItemType type)
    {
        int count = 0;

        int x = origin.X + dx;
        int y = origin.Y + dy;

        while (x >= 0 && x < board.Width &&
               y >= 0 && y < board.Height)
        {
            Cell cell = board.GetCell(x, y);

            if (cell == null ||
                !cell.IsPlayable ||
                !cell.HasItem ||
                cell.CurrentItem.Type != type)
                break;

            count++;

            x += dx;
            y += dy;
        }

        return count;
    }
}
