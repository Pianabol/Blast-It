
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class BoardExplosionResolver
{
    // =====================================================
    // PENDING REMOVAL TRACKING
    // =====================================================

    private static readonly HashSet<Item> pendingItems =
        new HashSet<Item>();

    private static readonly HashSet<GoalItem> pendingGoals =
        new HashSet<GoalItem>();

    private static readonly HashSet<SpecialItem> pendingSpecialItems =
        new HashSet<SpecialItem>();


    /// <summary>
    /// Cleans up objects detached from board cells when an
    /// explosion coroutine is interrupted by level restart.
    ///
    /// Must be called after stopping board coroutines
    /// and before rebuilding the board.
    ///
    /// Goals are returned without being collected.
    /// </summary>
    public static void CleanupPendingRemovals()
    {
        foreach (Item item in pendingItems)
        {
            if (item == null)
                continue;

            LeanTween.cancel(item.gameObject);
            item.transform.localScale = Vector3.one;

            if (ItemPool.Instance != null)
            {
                ItemPool.Instance.ReturnItem(item);
            }
        }

        foreach (GoalItem goal in pendingGoals)
        {
            if (goal == null)
                continue;

            LeanTween.cancel(goal.gameObject);
            goal.transform.localScale = Vector3.one;

            // Do not call Collect() during restart.
            if (GoalItemPool.Instance != null)
            {
                GoalItemPool.Instance.ReturnItem(goal);
            }
        }

        foreach (SpecialItem special in pendingSpecialItems)
        {
            if (special == null)
                continue;

            LeanTween.cancel(special.gameObject);
            special.transform.localScale = Vector3.one;

            if (SpecialItemPool.Instance != null)
            {
                SpecialItemPool.Instance.ReturnItem(special);
            }
        }

        pendingItems.Clear();
        pendingGoals.Clear();
        pendingSpecialItems.Clear();
    }


    // =====================================================
    // 3x3 EXPLOSION - BOMB / SQUARE BLAST
    // =====================================================

    /// <summary>
    /// Removes normal items and goal items in a 3x3 area.
    /// Does not handle moves, board locks, gravity or cascades.
    /// </summary>
    public static IEnumerator Explode3x3AreaRoutine(
        int centerX,
        int centerY)
    {
        BoardManager board = BoardManager.Instance;

        List<Item> itemsToDestroy = new List<Item>(9);
        List<GoalItem> goalsToCollect =
            new List<GoalItem>(9);

        // Collect affected objects.
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = board.GetCell(
                    centerX + dx,
                    centerY + dy
                );

                if (cell == null || !cell.IsPlayable)
                    continue;

                if (cell.HasItem)
                {
                    Item item = cell.ExtractItem();

                    itemsToDestroy.Add(item);

                    // Track detached item until pooled.
                    pendingItems.Add(item);
                }
                else if (cell.HasGoalItem)
                {
                    GoalItem goal =
                        cell.ExtractGoalItem();

                    goalsToCollect.Add(goal);

                    // Track detached goal until collected.
                    pendingGoals.Add(goal);
                }
            }
        }

        // Play explosion effects.
        if (VFXManager.Instance != null)
        {
            Vector3 explosionPosition =
                board.GridToWorldPosition(
                    centerX,
                    centerY
                );

            explosionPosition.y = 0.5f;

            VFXManager.Instance.Play(
                VFXType.BombPoof,
                explosionPosition
            );

            VFXManager.Instance.Play(
                VFXType.BombSmoke,
                explosionPosition
            );
        }

        const float destroyDuration = 0.2f;

        // Animate normal items.
        foreach (Item item in itemsToDestroy)
        {
            LeanTween.cancel(item.gameObject);

            LeanTween.scale(
                item.gameObject,
                Vector3.zero,
                destroyDuration
            ).setEaseInBack();
        }

        // Animate goal items.
        foreach (GoalItem goal in goalsToCollect)
        {
            LeanTween.cancel(goal.gameObject);

            LeanTween.scale(
                goal.gameObject,
                Vector3.zero,
                destroyDuration
            ).setEaseInBack();
        }

        yield return new WaitForSeconds(destroyDuration);

        // Return normal items to the pool.
        foreach (Item item in itemsToDestroy)
        {
            pendingItems.Remove(item);

            item.transform.localScale = Vector3.one;

            ItemPool.Instance.ReturnItem(item);
        }

        // Collect goals through the existing goal system.
        foreach (GoalItem goal in goalsToCollect)
        {
            pendingGoals.Remove(goal);

            goal.transform.localScale = Vector3.one;

            goal.Collect();
        }
    }


    // =====================================================
    // SPECIAL ITEM CHAIN TARGET COLLECTION
    // =====================================================

    /// <summary>
    /// Calculates every cell affected by a SpecialItem,
    /// including chain reactions with other SpecialItems.
    ///
    /// Does not remove objects or consume moves.
    /// </summary>
    public static HashSet<Cell> CollectSpecialChainTargets(
        Cell origin,
        SpecialItemManager specialManager)
    {
        HashSet<Cell> affectedCells =
            new HashSet<Cell>();

        HashSet<Cell> activatedSpecials =
            new HashSet<Cell>();

        Queue<Cell> pendingSpecialCells =
            new Queue<Cell>();

        pendingSpecialCells.Enqueue(origin);

        while (pendingSpecialCells.Count > 0)
        {
            Cell specialCell =
                pendingSpecialCells.Dequeue();

            if (!specialCell.HasSpecialItem ||
                !activatedSpecials.Add(specialCell))
            {
                continue;
            }

            HashSet<Cell> localTargets =
                new HashSet<Cell>();

            if (!specialManager.TryCollectTargets(
                    specialCell,
                    localTargets))
            {
                continue;
            }

            affectedCells.Add(specialCell);

            foreach (Cell target in localTargets)
            {
                affectedCells.Add(target);

                // Activate other SpecialItems hit
                // by the current explosion.
                if (target.HasSpecialItem &&
                    !activatedSpecials.Contains(target))
                {
                    pendingSpecialCells.Enqueue(target);
                }
            }
        }

        return affectedCells;
    }


    // =====================================================
    // SPECIAL ITEM REMOVAL AND ANIMATION
    // =====================================================

    /// <summary>
    /// Removes objects from affected cells, plays
    /// destruction animations and returns objects to pools.
    ///
    /// Also tracks objects during the removal delay
    /// so interrupted operations can be cleaned up.
    /// </summary>
    public static IEnumerator RemoveAffectedCellsRoutine(
    HashSet<Cell> affectedCells,
    bool playNormalMatchVFX = true)
    {
        List<Item> normalItems = new List<Item>();
        List<GoalItem> goalItems = new List<GoalItem>();
        List<SpecialItem> specialItems =
            new List<SpecialItem>();

        const float destroyDuration = 0.2f;

        // Extract affected objects and animate removal.
        foreach (Cell cell in affectedCells)
        {
            Vector3 effectPosition =
                BoardManager.Instance.GridToWorldPosition(
                    cell.X,
                    cell.Y
                );

            effectPosition.y = 0.5f;

            if (playNormalMatchVFX &&
                VFXManager.Instance != null)
            {
                VFXManager.Instance.Play(
                    VFXType.NormalMatchBurst,
                    effectPosition
                );
            }

            // NORMAL ITEM
            if (cell.HasItem)
            {
                Item item = cell.ExtractItem();

                normalItems.Add(item);
                pendingItems.Add(item);

                LeanTween.cancel(item.gameObject);

                LeanTween.scale(
                    item.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }

            // GOAL ITEM
            else if (cell.HasGoalItem)
            {
                GoalItem goal = cell.ExtractGoalItem();

                goalItems.Add(goal);
                pendingGoals.Add(goal);

                LeanTween.cancel(goal.gameObject);

                LeanTween.scale(
                    goal.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }

            // SPECIAL ITEM
            else if (cell.HasSpecialItem)
            {
                SpecialItem special =
                    cell.ExtractSpecialItem();

                specialItems.Add(special);
                pendingSpecialItems.Add(special);

                LeanTween.cancel(special.gameObject);

                LeanTween.scale(
                    special.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }
        }

        yield return new WaitForSeconds(destroyDuration);

        // Return normal items to their pool.
        foreach (Item item in normalItems)
        {
            pendingItems.Remove(item);

            item.transform.localScale = Vector3.one;

            ItemPool.Instance.ReturnItem(item);
        }

        // Collect goals using the existing goal system.
        foreach (GoalItem goal in goalItems)
        {
            pendingGoals.Remove(goal);

            goal.transform.localScale = Vector3.one;

            goal.Collect();
        }

        // Return SpecialItems to their pool.
        foreach (SpecialItem special in specialItems)
        {
            pendingSpecialItems.Remove(special);

            SpecialItemPool.Instance.ReturnItem(special);
        }
    }
}
