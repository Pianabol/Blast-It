
using System.Collections.Generic;
using UnityEngine;

public class SpecialItemManager : MonoBehaviour
{
    public static SpecialItemManager Instance { get; private set; }

    // Create each behavior once.
    // No allocations per activation.
    private readonly ISpecialItemBehavior tBehavior =
        new TSpecialBehavior();

    private readonly ISpecialItemBehavior lBehavior =
        new LSpecialBehavior();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    /// <summary>
    /// Converts a detected match shape into a special item type.
    /// </summary>
    public SpecialItemType GetTypeForPattern(
        MatchPatternShape shape)
    {
        switch (shape)
        {
            case MatchPatternShape.T:
            case MatchPatternShape.Cross:
                return SpecialItemType.TBlast;

            case MatchPatternShape.L:
                return SpecialItemType.LBlast;

            default:
                return SpecialItemType.None;
        }
    }

    /// <summary>
    /// Collects the cells affected by a special item.
    /// Does not destroy or modify any board objects.
    /// </summary>
    public bool TryCollectTargets(
        Cell origin,
        HashSet<Cell> targets)
    {
        if (origin == null ||
            !origin.IsPlayable ||
            !origin.HasSpecialItem ||
            targets == null)
        {
            return false;
        }

        ISpecialItemBehavior behavior;

        switch (origin.CurrentSpecialItem.Type)
        {
            case SpecialItemType.TBlast:
                behavior = tBehavior;
                break;

            case SpecialItemType.LBlast:
                behavior = lBehavior;
                break;

            default:
                return false;
        }

        behavior.CollectTargets(origin, targets);

        return true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
