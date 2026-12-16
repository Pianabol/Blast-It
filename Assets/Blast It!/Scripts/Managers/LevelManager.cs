
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Levels")]
    [SerializeField] private LevelData[] allLevels;

    private int currentLevelIndex = 0;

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

    public void LoadCurrentLevel()
    {
        if (allLevels == null ||
            allLevels.Length == 0 ||
            currentLevelIndex >= allLevels.Length)
        {
            Debug.LogError("[LevelManager] Invalid level!");
            return;
        }

        LevelData level = allLevels[currentLevelIndex];

        // 1. Prepare goal data before spawning objects.
        if (GoalManager.Instance != null)
        {
            GoalManager.Instance.SetGoals(level.levelGoals);
        }

        // 2. Create the board and spawn its objects.
        if (BoardManager.Instance != null)
        {
            BoardManager.Instance.InitializeBoard(level);
        }

        // 3. Initialize gameplay move count.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetMoves(level.totalMoves);
        }
    }

        
    public bool HasNextLevel
    {
        get
        {
            return allLevels != null &&
                currentLevelIndex + 1 < allLevels.Length &&
                allLevels[currentLevelIndex + 1] != null;
        }
    }

    public void LoadNextLevel()
    {
        // Do not increase the index if no valid level exists.
        if (!HasNextLevel)
        {
            Debug.Log(
                "[LevelManager] No next level available."
            );
            return;
        }

        currentLevelIndex++;

        LoadCurrentLevel();
    }

}
