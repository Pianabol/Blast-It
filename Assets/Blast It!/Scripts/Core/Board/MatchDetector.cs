
using System.Collections.Generic;
using UnityEngine;

public class MatchDetector : MonoBehaviour
{
    public static MatchDetector Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ==========================================
    // MATCH DETECTION
    // ==========================================

    /// <summary>
    /// Finds matches produced by swapping two cells.
    /// Each matched cell appears only once.
    /// </summary>
    public List<Cell> FindMatches(Cell cellA, Cell cellB)
    {
        List<Cell> matches = new List<Cell>();
        HashSet<Cell> seen = new HashSet<Cell>();

        AppendMatchesForCell(cellA, matches, seen);
        AppendMatchesForCell(cellB, matches, seen);

        return matches;
    }

    /// <summary>
    /// Finds horizontal and vertical matches
    /// passing through a single cell.
    /// Allocates only the returned List.
    /// </summary>
    public List<Cell> GetMatchesForCell(Cell startCell)
    {
        List<Cell> matches = new List<Cell>();

        AppendMatchesForCell(
            startCell,
            matches,
            null
        );

        return matches;
    }

    /// <summary>
    /// Adds matching runs without creating
    /// intermediate collections.
    /// </summary>
    private void AppendMatchesForCell(
        Cell startCell,
        List<Cell> results,
        HashSet<Cell> seen)
    {
        if (startCell == null ||
            !startCell.HasItem)
        {
            return;
        }

        BoardManager board = BoardManager.Instance;

        if (board == null)
            return;

        ItemType type = startCell.CurrentItem.Type;

        int left = CountDirection(
            board, startCell.X, startCell.Y,
            -1, 0, type
        );

        int right = CountDirection(
            board, startCell.X, startCell.Y,
            1, 0, type
        );

        int down = CountDirection(
            board, startCell.X, startCell.Y,
            0, -1, type
        );

        int up = CountDirection(
            board, startCell.X, startCell.Y,
            0, 1, type
        );

        bool horizontalMatch = left + right + 1 >= 3;
        bool verticalMatch = down + up + 1 >= 3;

        if (horizontalMatch)
        {
            for (int x = startCell.X - left;
                 x <= startCell.X + right;
                 x++)
            {
                AddUnique(
                    board.GetCell(x, startCell.Y),
                    results,
                    seen
                );
            }
        }

        if (verticalMatch)
        {
            for (int y = startCell.Y - down;
                 y <= startCell.Y + up;
                 y++)
            {
                // The pivot was already added
                // by the horizontal match.
                if (horizontalMatch && y == startCell.Y)
                    continue;

                AddUnique(
                    board.GetCell(startCell.X, y),
                    results,
                    seen
                );
            }
        }
    }

    // ==========================================
    // FULL BOARD SCAN
    // ==========================================

    /// <summary>
    /// Scans horizontal and vertical runs once.
    /// Avoids calling GetMatchesForCell
    /// for every board cell.
    /// </summary>
    public List<Cell> FindAllMatches()
    {
        List<Cell> matches = new List<Cell>();

        BoardManager board = BoardManager.Instance;

        if (board == null)
            return matches;

        HashSet<Cell> seen = new HashSet<Cell>();

        int width = board.Width;
        int height = board.Height;

        // 1. Scan horizontal runs.
        for (int y = 0; y < height; y++)
        {
            int x = 0;

            while (x < width)
            {
                Cell start = board.GetCell(x, y);

                if (start == null ||
                    !start.IsPlayable ||
                    !start.HasItem)
                {
                    x++;
                    continue;
                }

                ItemType type = start.CurrentItem.Type;

                int end = x + 1;

                while (end < width)
                {
                    Cell next = board.GetCell(end, y);

                    if (next == null ||
                        !next.IsPlayable ||
                        !IsSameType(next, type))
                    {
                        break;
                    }

                    end++;
                }

                if (end - x >= 3)
                {
                    for (int matchX = x;
                         matchX < end;
                         matchX++)
                    {
                        AddUnique(
                            board.GetCell(matchX, y),
                            matches,
                            seen
                        );
                    }
                }

                x = end;
            }
        }

        // 2. Scan vertical runs.
        for (int x = 0; x < width; x++)
        {
            int y = 0;

            while (y < height)
            {
                Cell start = board.GetCell(x, y);

                if (start == null ||
                    !start.IsPlayable ||
                    !start.HasItem)
                {
                    y++;
                    continue;
                }

                ItemType type = start.CurrentItem.Type;

                int end = y + 1;

                while (end < height)
                {
                    Cell next = board.GetCell(x, end);

                    if (next == null ||
                        !next.IsPlayable ||
                        !IsSameType(next, type))
                    {
                        break;
                    }

                    end++;
                }

                if (end - y >= 3)
                {
                    for (int matchY = y;
                         matchY < end;
                         matchY++)
                    {
                        AddUnique(
                            board.GetCell(x, matchY),
                            matches,
                            seen
                        );
                    }
                }

                y = end;
            }
        }

        return matches;
    }

    // ==========================================
    // DEADLOCK DETECTION
    // ==========================================

    /// <summary>
    /// Checks whether any playable move exists:
    /// Square Blast or normal Match-3 swap.
    /// </summary>
    public bool HasAvailableMove()
    {
        BoardManager board = BoardManager.Instance;

        if (board == null)
            return false;

        // Square Blast is a valid move.
        if (SquarePatternDetector.HasAnySquare())
            return true;

        int width = board.Width;
        int height = board.Height;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Cell current = board.GetCell(x, y);


                // An activatable SpecialItem is a valid move.
                if (current != null &&
                    current.IsPlayable &&
                    current.HasSpecialItem)
                {
                    return true;
                }


                if (current == null ||
                    !current.IsPlayable ||
                    !current.HasItem)
                {
                    continue;
                }

                // Check right neighbor.
                if (x + 1 < width)
                {
                    Cell right = board.GetCell(x + 1, y);

                    if (right != null &&
                        right.IsPlayable &&
                        right.HasItem &&
                        SimulateSwapAndCheck(current, right))
                    {
                        return true;
                    }
                }

                // Check upper neighbor.
                if (y + 1 < height)
                {
                    Cell upper = board.GetCell(x, y + 1);

                    if (upper != null &&
                        upper.IsPlayable &&
                        upper.HasItem &&
                        SimulateSwapAndCheck(current, upper))
                    {
                        return true;
                    }
                }
            }
        }

        Debug.Log(
            "<color=red>[Deadlock]</color> " +
            "No available moves. Shuffle required."
        );

        return false;
    }

    /// <summary>
    /// Simulates a swap without allocating match lists.
    /// Always restores the original board data.
    /// </summary>
    private bool SimulateSwapAndCheck(
        Cell cellA,
        Cell cellB)
    {
        BoardManager board = BoardManager.Instance;

        board.SwapItemsData(
            cellA.X, cellA.Y,
            cellB.X, cellB.Y
        );

        bool hasMatch =
            HasMatchAt(cellA) ||
            HasMatchAt(cellB);

        board.SwapItemsData(
            cellA.X, cellA.Y,
            cellB.X, cellB.Y
        );

        return hasMatch;
    }

    /// <summary>
    /// Checks a match without allocating
    /// List or HashSet objects.
    /// </summary>
    private bool HasMatchAt(Cell cell)
    {
        if (cell == null || !cell.HasItem)
            return false;

        BoardManager board = BoardManager.Instance;

        if (board == null)
            return false;

        ItemType type = cell.CurrentItem.Type;

        int horizontal =
            1 +
            CountDirection(
                board, cell.X, cell.Y, -1, 0, type
            ) +
            CountDirection(
                board, cell.X, cell.Y, 1, 0, type
            );

        if (horizontal >= 3)
            return true;

        int vertical =
            1 +
            CountDirection(
                board, cell.X, cell.Y, 0, -1, type
            ) +
            CountDirection(
                board, cell.X, cell.Y, 0, 1, type
            );

        return vertical >= 3;
    }

    // ==========================================
    // SHARED HELPERS
    // ==========================================

    private static int CountDirection(
        BoardManager board,
        int startX,
        int startY,
        int dx,
        int dy,
        ItemType type)
    {
        int count = 0;

        int x = startX + dx;
        int y = startY + dy;

        while (true)
        {
            Cell cell = board.GetCell(x, y);

            if (!IsSameType(cell, type))
                break;

            count++;

            x += dx;
            y += dy;
        }

        return count;
    }

    private static bool IsSameType(
        Cell cell,
        ItemType type)
    {
        return cell != null &&
               cell.HasItem &&
               cell.CurrentItem.Type == type;
    }

    private static void AddUnique(
        Cell cell,
        List<Cell> results,
        HashSet<Cell> seen)
    {
        if (cell == null)
            return;

        // No HashSet needed for a single-cell scan:
        // the pivot is already handled separately.
        if (seen == null || seen.Add(cell))
        {
            results.Add(cell);
        }
    }
}
