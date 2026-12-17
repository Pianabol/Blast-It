using System.Collections.Generic;

/// <summary>
/// Read-only decision describing where a SpecialItem should spawn.
/// No GameObject or board changes are performed here.
/// </summary>
public sealed class SpecialItemSpawnPlan
{
    public SpecialItemType Type { get; }
    public MatchPatternShape Shape { get; }
    public Cell SpawnCell { get; }

    public SpecialItemSpawnPlan(
        SpecialItemType type,
        MatchPatternShape shape,
        Cell spawnCell)
    {
        Type = type;
        Shape = shape;
        SpawnCell = spawnCell;
    }
}

/// <summary>
/// Groups overlapping T/L/Cross matches and produces one spawn plan
/// per independent pattern group. Does not instantiate any objects.
/// </summary>
public static class SpecialItemSpawnPlanner
{
    public static List<SpecialItemSpawnPlan> CreatePlans(
        IReadOnlyList<MatchPatternResult> patterns,
        Cell preferredCell = null)
    {
        List<SpecialItemSpawnPlan> plans =
            new List<SpecialItemSpawnPlan>();

        if (patterns == null || patterns.Count == 0)
            return plans;

        bool[] processed = new bool[patterns.Count];

        for (int i = 0; i < patterns.Count; i++)
        {
            MatchPatternResult seed = patterns[i];

            if (processed[i] || !IsValid(seed))
                continue;

            processed[i] = true;

            HashSet<Cell> groupCells = new HashSet<Cell>();
            AddCells(seed, groupCells);

            MatchPatternResult strongest = seed;
            bool groupExpanded;

            // Repeat until every transitively overlapping pattern is grouped.
            do
            {
                groupExpanded = false;

                for (int j = 0; j < patterns.Count; j++)
                {
                    MatchPatternResult candidate = patterns[j];

                    if (processed[j] ||
                        !IsValid(candidate) ||
                        candidate.ItemType != seed.ItemType ||
                        !Overlaps(candidate, groupCells))
                    {
                        continue;
                    }

                    processed[j] = true;
                    AddCells(candidate, groupCells);

                    if (IsStronger(candidate, strongest))
                        strongest = candidate;

                    groupExpanded = true;
                }
            }
            while (groupExpanded);

            Cell spawnCell = strongest.Pivot;

            // For a player swap, prefer its destination if it belongs
            // to this pattern group. Cascades use the intersection pivot.
            if (preferredCell != null &&
                groupCells.Contains(preferredCell) &&
                preferredCell.IsPlayable &&
                preferredCell.HasItem &&
                preferredCell.CurrentItem.Type == seed.ItemType)
            {
                spawnCell = preferredCell;
            }

            SpecialItemType type = ToSpecialType(strongest.Shape);

            if (type != SpecialItemType.None)
            {
                plans.Add(new SpecialItemSpawnPlan(
                    type, strongest.Shape, spawnCell));
            }
        }

        return plans;
    }

    private static bool IsValid(MatchPatternResult pattern)
    {
        return pattern != null &&
               pattern.Pivot != null &&
               pattern.Pivot.IsPlayable &&
               pattern.Pivot.HasItem &&
               pattern.Cells != null &&
               pattern.Cells.Count > 0;
    }

    private static void AddCells(
        MatchPatternResult pattern,
        HashSet<Cell> cells)
    {
        foreach (Cell cell in pattern.Cells)
        {
            if (cell != null)
                cells.Add(cell);
        }
    }

    private static bool Overlaps(
        MatchPatternResult pattern,
        HashSet<Cell> groupCells)
    {
        foreach (Cell cell in pattern.Cells)
        {
            if (cell != null && groupCells.Contains(cell))
                return true;
        }

        return false;
    }

    private static bool IsStronger(
        MatchPatternResult candidate,
        MatchPatternResult current)
    {
        int candidateRank = Rank(candidate.Shape);
        int currentRank = Rank(current.Shape);

        if (candidateRank != currentRank)
            return candidateRank > currentRank;

        if (candidate.Cells.Count != current.Cells.Count)
            return candidate.Cells.Count > current.Cells.Count;

        // Stable tie-breaker independent of pattern enumeration order.
        if (candidate.Pivot.X != current.Pivot.X)
            return candidate.Pivot.X < current.Pivot.X;

        return candidate.Pivot.Y < current.Pivot.Y;
    }

    private static int Rank(MatchPatternShape shape)
    {
        switch (shape)
        {
            case MatchPatternShape.Cross: return 3;
            case MatchPatternShape.T: return 2;
            case MatchPatternShape.L: return 1;
            default: return 0;
        }
    }

    private static SpecialItemType ToSpecialType(
        MatchPatternShape shape)
    {
        switch (shape)
        {
            case MatchPatternShape.Cross:
            case MatchPatternShape.T:
                return SpecialItemType.TBlast;

            case MatchPatternShape.L:
                return SpecialItemType.LBlast;

            default:
                return SpecialItemType.None;
        }
    }
}
