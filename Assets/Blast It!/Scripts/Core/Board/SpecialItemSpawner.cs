using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Applies already-calculated spawn plans to empty board cells.
/// Does not detect matches, animate the spawn, or run gravity.
/// </summary>
public static class SpecialItemSpawner
{
    public static List<SpecialItem> SpawnAll(
        IReadOnlyList<SpecialItemSpawnPlan> plans)
    {
        List<SpecialItem> spawned = new List<SpecialItem>(
            plans == null ? 0 : plans.Count);

        if (plans == null || plans.Count == 0)
            return spawned;

        BoardManager board = BoardManager.Instance;
        SpecialItemPool pool = SpecialItemPool.Instance;

        if (board == null || pool == null)
        {
            Debug.LogError("[SpecialItemSpawner] BoardManager or SpecialItemPool missing.");
            return spawned;
        }

        foreach (SpecialItemSpawnPlan plan in plans)
        {
            if (plan == null || plan.Type == SpecialItemType.None)
                continue;

            Cell cell = plan.SpawnCell;
            if (cell == null || !cell.IsPlayable || !cell.IsEmpty)
            {
                Debug.LogWarning("[SpecialItemSpawner] Planned cell is not empty/playable.");
                continue;
            }

            SpecialItem special = pool.GetItem(plan.Type);
            if (special == null)
                continue;

            cell.SetSpecialItem(special);
            if (cell.CurrentSpecialItem != special)
            {
                pool.ReturnItem(special);
                Debug.LogError("[SpecialItemSpawner] Could not register special in cell.");
                continue;
            }

            special.UpdateCoordinates(cell.X, cell.Y);

            Vector3 position = board.GridToWorldPosition(cell.X, cell.Y);
            position.y = 0.5f;
            special.MoveTo(position, 0f);

            spawned.Add(special);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[SpecialItem Spawn] {plan.Type} created at ({cell.X}, {cell.Y})");
#endif
        }

        return spawned;
    }
}
