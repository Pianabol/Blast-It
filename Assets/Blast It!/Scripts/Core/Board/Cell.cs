
using UnityEngine;

public enum CellType
{
    Normal,
    Obstacle,
    Void
}

public class Cell
{
    public int X { get; private set; }
    public int Y { get; private set; }

    public CellType Type { get; set; }
    public bool IsPlayable { get; set; }

    // Normal Item
    public Item CurrentItem { get; private set; }

    // Goal Item
    public GoalItem CurrentGoalItem { get; private set; }

    // Special Item
    public SpecialItem CurrentSpecialItem { get; private set; }

    public Cell(int x, int y, CellType type = CellType.Normal)
    {
        X = x;
        Y = y;
        Type = type;

        CurrentItem = null;
        CurrentGoalItem = null;
        CurrentSpecialItem = null;

        IsPlayable = (type == CellType.Normal);
    }

    // ==========================================
    // CELL STATE
    // ==========================================

    public bool HasItem => CurrentItem != null;

    public bool HasGoalItem => CurrentGoalItem != null;

    public bool HasSpecialItem =>
        CurrentSpecialItem != null;

    public bool IsEmpty =>
        !HasItem &&
        !HasGoalItem &&
        !HasSpecialItem;

    // ==========================================
    // NORMAL ITEM
    // ==========================================

    public void SetItem(Item newItem)
    {
        if (newItem == null || !CanPlaceObject())
            return;

        CurrentItem = newItem;
    }

    public Item ExtractItem()
    {
        Item extracted = CurrentItem;
        CurrentItem = null;

        return extracted;
    }

    // ==========================================
    // GOAL ITEM
    // ==========================================

    public void SetGoalItem(GoalItem newGoal)
    {
        if (newGoal == null || !CanPlaceObject())
            return;

        CurrentGoalItem = newGoal;
    }

    public GoalItem ExtractGoalItem()
    {
        GoalItem extracted = CurrentGoalItem;
        CurrentGoalItem = null;

        return extracted;
    }

    // ==========================================
    // SPECIAL ITEM
    // ==========================================

    public void SetSpecialItem(SpecialItem newSpecialItem)
    {
        if (newSpecialItem == null || !CanPlaceObject())
            return;

        CurrentSpecialItem = newSpecialItem;
    }

    public SpecialItem ExtractSpecialItem()
    {
        SpecialItem extracted = CurrentSpecialItem;
        CurrentSpecialItem = null;

        return extracted;
    }

    // ==========================================
    // VALIDATION
    // ==========================================

    private bool CanPlaceObject()
    {
        if (IsEmpty)
            return true;

        Debug.LogError(
            $"[Cell] ({X}, {Y}) is already occupied! " +
            "Cannot place another object."
        );

        return false;
    }
}
