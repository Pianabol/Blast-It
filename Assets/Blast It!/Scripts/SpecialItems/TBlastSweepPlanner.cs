using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Calculates the cells visited by four T-Blast sweep
/// directions at a given distance from the origin.
///
/// Does not create objects, play effects, or modify cells.
/// </summary>
public static class TBlastSweepPlanner
{
    public static int GetMaxStep(
        BoardManager board,
        int originX,
        int originY)
    {
        if (board == null ||
            originX < 0 || originX >= board.Width ||
            originY < 0 || originY >= board.Height)
        {
            return 0;
        }

        return Mathf.Max(
            originX,
            board.Width - 1 - originX,
            originY,
            board.Height - 1 - originY
        );
    }

    /// <summary>
    /// Collects up to four occupied, playable cells
    /// at the requested sweep distance.
    ///
    /// Step 0 = origin.
    /// Step 1 = four adjacent cells.
    /// Step 2 = four cells two units away.
    ///
    /// Obstacles, voids and empty cells are ignored,
    /// but they never stop propagation.
    ///
    /// Reuses the provided buffer without allocating
    /// a new collection for every step.
    /// </summary>
    public static void CollectStep(
        BoardManager board,
        int originX,
        int originY,
        int step,
        List<Cell> results)
    {
        if (results == null)
            return;

        results.Clear();

        if (board == null ||
            step < 0 ||
            originX < 0 || originX >= board.Width ||
            originY < 0 || originY >= board.Height)
        {
            return;
        }

        if (step == 0)
        {
            TryAddCell(
                board,
                originX,
                originY,
                results
            );

            return;
        }

        // RIGHT
        TryAddCell(
            board,
            originX + step,
            originY,
            results
        );

        // LEFT
        TryAddCell(
            board,
            originX - step,
            originY,
            results
        );

        // UP
        TryAddCell(
            board,
            originX,
            originY + step,
            results
        );

        // DOWN
        TryAddCell(
            board,
            originX,
            originY - step,
            results
        );
    }

    private static void TryAddCell(
        BoardManager board,
        int x,
        int y,
        List<Cell> results)
    {
        // Outside board boundaries.
        if (x < 0 || x >= board.Width ||
            y < 0 || y >= board.Height)
        {
            return;
        }

        Cell cell = board.GetCell(x, y);

        if (cell == null)
            return;

        // Ignore obstacles and voids.
        // The next step will still be processed.
        if (!cell.IsPlayable)
            return;

        // No explosion or particles on empty cells.
        if (cell.IsEmpty)
            return;

        results.Add(cell);
    }
}
