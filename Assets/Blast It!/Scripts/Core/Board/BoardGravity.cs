
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardGravity : MonoBehaviour
{
    public static BoardGravity Instance { get; private set; }

    [Header("Gravity Settings")]
    [SerializeField] private float dropDuration = 0.35f;

    [Header("Goal Drop Settings")]
    [Tooltip("Yukarıdan düşen bir nesnenin GoalItem olma ihtimali (0-100)")]
    [Range(0, 100)]
    [SerializeField] private int goalDropChance = 15;

    [Tooltip("Bir cascade dalgasında üretilebilecek maksimum GoalItem sayısı.")]
    [SerializeField] private int maxGoalsPerCascade = 1;

    // Cache enum values once instead of allocating
    // a new array during every Goal spawn attempt.
    private static readonly GoalType[] CachedGoalTypes =
        (GoalType[])System.Enum.GetValues(typeof(GoalType));

    // Reuse one buffer for eligible GoalTypes.
    // Gravity operations are serialized by BoardOrchestrator.
    private readonly List<GoalType> spawnableGoals =
        new List<GoalType>(4);

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public IEnumerator ApplyGravityRoutine()
    {
        bool gravityApplied = false;
        int goalsSpawnedThisCascade = 0;

        for (int x = 0; x < BoardManager.Instance.Width; x++)
        {
            int spawnCount = 0;

            for (int y = 0; y < BoardManager.Instance.Height; y++)
            {
                Cell currentCell =
                    BoardManager.Instance.GetCell(x, y);

                if (!currentCell.IsPlayable)
                    continue;

                if (!currentCell.IsEmpty)
                    continue;

                bool itemFell = false;

                // Look for an object above the empty cell.
                for (int upperY = y + 1;
                     upperY < BoardManager.Instance.Height;
                     upperY++)
                {
                    Cell upperCell =
                        BoardManager.Instance.GetCell(x, upperY);

                    if (!upperCell.IsPlayable)
                        continue;

                    if (upperCell.HasItem)
                    {
                        Item item = upperCell.ExtractItem();

                        currentCell.SetItem(item);
                        item.UpdateCoordinates(x, y);

                        Vector3 targetPos =
                            BoardManager.Instance
                                .GridToWorldPosition(x, y);

                        targetPos.y = 0.5f;

                        item.MoveTo(targetPos, dropDuration);

                        gravityApplied = true;
                        itemFell = true;
                        break;
                    }
                    else if (upperCell.HasGoalItem)
                    {
                        GoalItem goal =
                            upperCell.ExtractGoalItem();

                        currentCell.SetGoalItem(goal);
                        goal.UpdateCoordinates(x, y);

                        Vector3 targetPos =
                            BoardManager.Instance
                                .GridToWorldPosition(x, y);

                        targetPos.y = 0.5f;

                        goal.MoveTo(targetPos, dropDuration);

                        gravityApplied = true;
                        itemFell = true;
                        break;
                    }

                    else if (upperCell.HasSpecialItem)
                    {
                        SpecialItem special =
                            upperCell.ExtractSpecialItem();

                        currentCell.SetSpecialItem(special);
                        special.UpdateCoordinates(x, y);

                        Vector3 targetPos =
                            BoardManager.Instance.GridToWorldPosition(x, y);

                        targetPos.y = 0.5f;

                        special.MoveTo(targetPos, dropDuration);

                        gravityApplied = true;
                        itemFell = true;
                        break;
                    }

                }

                // Spawn a new object when nothing can fall.
                if (!itemFell)
                {
                    MonoBehaviour spawnedObject = null;

                    // Preserve the existing Goal spawn
                    // probability and per-cascade limit.
                    if (goalsSpawnedThisCascade < maxGoalsPerCascade &&
                        Random.Range(0, 100) < goalDropChance &&
                        GoalManager.Instance != null)
                    {
                        // Reuse the list instead of
                        // allocating a new one.
                        spawnableGoals.Clear();

                        foreach (GoalType type in CachedGoalTypes)
                        {
                            if (type != GoalType.None &&
                                GoalManager.Instance.CanSpawnGoal(type))
                            {
                                spawnableGoals.Add(type);
                            }
                        }

                        if (spawnableGoals.Count > 0)
                        {
                            GoalType selectedGoalType =
                                spawnableGoals[
                                    Random.Range(
                                        0,
                                        spawnableGoals.Count
                                    )
                                ];

                            GoalItem newGoal =
                                GoalItemPool.Instance.GetItem(
                                    selectedGoalType
                                );

                            currentCell.SetGoalItem(newGoal);
                            newGoal.UpdateCoordinates(x, y);

                            spawnedObject = newGoal;

                            GoalManager.Instance.NotifyGoalSpawned(
                                selectedGoalType
                            );

                            goalsSpawnedThisCascade++;
                        }
                    }

                    // Spawn a normal item if no Goal was chosen.
                    if (spawnedObject == null)
                    {
                        Item newItem =
                            ItemPool.Instance.GetRandomItem();

                        currentCell.SetItem(newItem);
                        newItem.UpdateCoordinates(x, y);

                        spawnedObject = newItem;
                    }

                    Vector3 targetPosition =
                        BoardManager.Instance
                            .GridToWorldPosition(x, y);

                    targetPosition.y = 0.5f;

                    Vector3 spawnPosition =
                        BoardManager.Instance
                            .GridToWorldPosition(
                                x,
                                BoardManager.Instance.Height +
                                spawnCount
                            );

                    spawnPosition.y = 0.5f;

                    spawnedObject.transform.position =
                        spawnPosition;

                    if (spawnedObject is Item itemObj)
                    {
                        itemObj.MoveTo(
                            targetPosition,
                            dropDuration
                        );
                    }
                    else if (spawnedObject is GoalItem goalObj)
                    {
                        goalObj.MoveTo(
                            targetPosition,
                            dropDuration
                        );
                    }

                    gravityApplied = true;
                    spawnCount++;
                }
            }
        }

        if (gravityApplied)
        {
            yield return new WaitForSeconds(dropDuration);
        }
    }
}
