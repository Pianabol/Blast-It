
using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour, IGameStateListener
{
    [Header("Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Level Popup Elements")]
    [SerializeField] private GameObject levelPopupContainer;
    [SerializeField] private TextMeshProUGUI levelPopupText;

    private int popupTweenId = -1;


    // =====================================================
    // UNITY LIFECYCLE
    // =====================================================

    private void OnEnable()
    {
        // Register if GameManager is already initialized.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterListener(this);
        }
    }

    private void Start()
    {
        // Ensure registration regardless of Awake order.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterListener(this);
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UnregisterListener(this);
        }
    }


    // =====================================================
    // GAME STATE & UI PANELS
    // =====================================================

    public void OnGameStateChanged(GameState gameState)
    {
        if (menuPanel != null)
            menuPanel.SetActive(gameState == GameState.Menu);

        if (gamePanel != null)
            gamePanel.SetActive(gameState == GameState.Playing);

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(
                gameState == GameState.LevelComplete
            );

        if (gameOverPanel != null)
            gameOverPanel.SetActive(
                gameState == GameState.GameOver
            );

        if (gameState == GameState.Playing)
        {
            ShowLevelPopup();
        }
    }


    // =====================================================
    // LEVEL POPUP
    // =====================================================

    private void ShowLevelPopup()
    {
        if (levelPopupContainer == null ||
            levelPopupText == null)
        {
            return;
        }

        levelPopupText.text = "LEVEL STARTED";

        // Cancel previous popup animations.
        if (LeanTween.isTweening(popupTweenId))
        {
            LeanTween.cancel(popupTweenId);
        }

        LeanTween.cancel(levelPopupContainer);

        levelPopupContainer.SetActive(true);
        levelPopupContainer.transform.localScale =
            Vector3.zero;

        // Show popup.
        popupTweenId = LeanTween.scale(
                levelPopupContainer,
                Vector3.one,
                0.4f
            )
            .setEaseOutBack()
            .setOnComplete(() =>
            {
                // Hide popup after a short delay.
                popupTweenId = LeanTween.scale(
                        levelPopupContainer,
                        Vector3.zero,
                        0.3f
                    )
                    .setDelay(1.5f)
                    .setEaseInBack()
                    .setOnComplete(() =>
                    {
                        levelPopupContainer.SetActive(false);
                    }).id;
            }).id;
    }


    // =====================================================
    // SHARED BOARD TRANSITION PREPARATION
    // =====================================================

    /// <summary>
    /// Stops active board operations and cleans up
    /// pending explosion objects before a transition.
    ///
    /// Does not clear or rebuild the board.
    /// </summary>


    private void PrepareForBoardTransition()
    {
        // 1. Cancel active PowerUps and release input lock.
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.CancelForBoardTransition();
        }

        // 2. Stop board operations and clean pending objects.
        if (BoardOrchestrator.Instance != null)
        {
            BoardOrchestrator.Instance.PrepareForLevelReload();
        }

        // 3. Hide interrupted Bomb animation.
        if (BombScreenFX.Instance != null)
        {
            BombScreenFX.Instance.ResetVisual();
        }

        // 4. Hide interrupted Hammer animation.
        if (HammerScreenFX.Instance != null)
        {
            HammerScreenFX.Instance.ResetVisual();
        }
        
        // Clear particles from the previous board.
        if (TBlastSweepFX.Instance != null)
        {
            TBlastSweepFX.Instance.ClearForBoardTransition();
        }

    }




    // =====================================================
    // PLAY
    // =====================================================

    public void Btn_Play()
    {
        // 1. Load current level, board, goals and moves.
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.LoadCurrentLevel();
        }

        // 2. Enter gameplay state.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ChangeState(
                GameState.Playing
            );
        }
    }


    // =====================================================
    // NEXT LEVEL
    // =====================================================

    [ContextMenu("Debug/Next Level")]
    public void Btn_NextLevel()
    {
        LevelManager levelManager =
            LevelManager.Instance;

        GameManager gameManager =
            GameManager.Instance;

        if (levelManager == null ||
            gameManager == null)
        {
            Debug.LogError(
                "[UIManager] Required managers are missing."
            );
            return;
        }

        // Do not transition beyond the final level.
        if (!levelManager.HasNextLevel)
        {
            Debug.Log(
                "[UIManager] All levels completed."
            );
            return;
        }

        // 1. Stop active board operations.
        PrepareForBoardTransition();

        // 2. Load the next level.
        // InitializeBoard clears the previous board.
        levelManager.LoadNextLevel();

        // 3. Restore gameplay state.
        gameManager.ChangeState(
            GameState.Playing
        );

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[UIManager] Next level loaded safely."
        );
#endif
    }


    // =====================================================
    // RESTART
    // =====================================================

    [ContextMenu("Debug/Restart Current Level")]
    public void Btn_Restart()
    {
        LevelManager levelManager =
            LevelManager.Instance;

        GameManager gameManager =
            GameManager.Instance;

        if (levelManager == null ||
            gameManager == null)
        {
            Debug.LogError(
                "[UIManager] Required managers are missing."
            );
            return;
        }

        // 1. Stop active board operations.
        PrepareForBoardTransition();

        // 2. Reload the current level.
        // Reset board, goals and moves.
        levelManager.LoadCurrentLevel();

        // 3. Restore gameplay state.
        gameManager.ChangeState(
            GameState.Playing
        );

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[UIManager] Current level restarted."
        );
#endif
    }


    // =====================================================
    // HOME
    // =====================================================

    [ContextMenu("Debug/Return Home")]
    public void Btn_Home()
    {
        // 1. Stop active board operations.
        PrepareForBoardTransition();

        // 2. Clear current board.
        if (BoardManager.Instance != null)
        {
            BoardManager.Instance.ClearBoard();
        }

        // 3. Return to main menu.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ChangeState(
                GameState.Menu
            );
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[UIManager] Returned to main menu safely."
        );
#endif
    }
}
