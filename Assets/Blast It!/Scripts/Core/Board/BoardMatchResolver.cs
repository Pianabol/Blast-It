using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Resolves one match wave: shape detection, match VFX/removal,
/// adjacent Goal collection, SpecialItem placement and spawn animation.
/// Does not perform gravity, cascade scanning, move spending, or deadlock checks.
/// </summary>
public static class BoardMatchResolver
{
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public static IEnumerator ResolveRoutine(
        List<Cell> matches,
        SpecialSpawnTuning tuning)
    {
        if (matches == null || matches.Count == 0)
            yield break;

        BoardManager board = BoardManager.Instance;
        if (board == null)
        {
            Debug.LogError("[BoardMatchResolver] BoardManager missing.");
            yield break;
        }

        if (tuning == null)
            tuning = new SpecialSpawnTuning();

        // Detect patterns exactly once, before modifying any cell data.
        List<MatchPatternResult> patterns = PrepareMatchResolution(matches);
        List<SpecialItemSpawnPlan> spawnPlans =
            SpecialItemSpawnPlanner.CreatePlans(patterns);

        // Step 1: lift / slightly enlarge matched normal items.
        foreach (Cell cell in matches)
        {
            if (cell == null || !cell.HasItem) continue;
            Item item = cell.CurrentItem;
            LeanTween.cancel(item.gameObject);

            Vector3 up = item.transform.position;
            up.y += 0.5f;
            LeanTween.move(item.gameObject, up, 0.15f).setEaseOutQuad();
            LeanTween.scale(item.gameObject, Vector3.one * 1.15f, 0.15f)
                .setEaseOutQuad();
        }

        yield return new WaitForSeconds(0.15f);

        // Hold only special-producing patterns: make the L/T obvious.
        if (spawnPlans.Count > 0 && tuning.patternHold > 0f)
            yield return new WaitForSeconds(tuning.patternHold);

        // Step 2: play bursts and shrink matched items.
        foreach (Cell cell in matches)
        {
            if (cell == null || !cell.HasItem) continue;
            Item item = cell.CurrentItem;

            if (VFXManager.Instance != null)
            {
                Vector3 position = board.GridToWorldPosition(cell.X, cell.Y);
                position.y = 0.5f;
                VFXManager.Instance.Play(VFXType.NormalMatchBurst, position);
            }

            LeanTween.scale(item.gameObject, Vector3.zero, 0.2f)
                .setEaseInBack();
        }

        yield return new WaitForSeconds(0.2f);

        // Step 3: collect adjacent GoalItems, once each.
        HashSet<GoalItem> collectedGoals = new HashSet<GoalItem>();
        foreach (Cell cell in matches)
        {
            if (cell == null) continue;
            foreach (Vector2Int direction in Directions)
            {
                Cell neighbor = board.GetCell(
                    cell.X + direction.x,
                    cell.Y + direction.y);

                if (neighbor != null && neighbor.HasGoalItem)
                    collectedGoals.Add(neighbor.CurrentGoalItem);
            }
        }

        foreach (GoalItem goal in collectedGoals)
        {
            Cell goalCell = board.GetCell(goal.X, goal.Y);
            if (goalCell != null)
                goalCell.ExtractGoalItem();
            goal.Collect();
        }

        // Step 4: return matched normal items to the existing pool.
        foreach (Cell cell in matches)
        {
            if (cell == null) continue;
            Item item = cell.ExtractItem();
            if (item == null) continue;
            item.transform.localScale = Vector3.one;
            ItemPool.Instance.ReturnItem(item);
        }

        // Step 5: place special items in the vacated pivot cells.
        // Gravity is paused while we yield their appearance animation.
        if (spawnPlans.Count > 0)
        {
            List<SpecialItem> spawned = SpecialItemSpawner.SpawnAll(spawnPlans);
            if (spawned.Count > 0)
                yield return SpecialItemSpawnAnimator.PlayRoutine(spawned, tuning);
        }
    }

    private static List<MatchPatternResult> PrepareMatchResolution(
        List<Cell> matches)
    {
        List<MatchPatternResult> patterns = MatchPatternAnalyzer.Analyze(matches);
        if (patterns.Count == 0)
            return patterns;

        // A swap match may contain only part of a T/L/Cross shape.
        HashSet<Cell> uniqueCells = new HashSet<Cell>(matches);
        foreach (MatchPatternResult pattern in patterns)
        {
            foreach (Cell cell in pattern.Cells)
            {
                if (cell != null && uniqueCells.Add(cell))
                    matches.Add(cell);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(
                $"[MatchPattern] Shape: {pattern.Shape} | " +
                $"Pivot: ({pattern.Pivot.X}, {pattern.Pivot.Y}) | " +
                $"Type: {pattern.ItemType} | " +
                $"Cells: {pattern.Cells.Count}");
#endif
        }
        return patterns;
    }
}
