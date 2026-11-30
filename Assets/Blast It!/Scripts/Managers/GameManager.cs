
using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; }

    // MOVE SYSTEM
    private int currentMoves;

    public int CurrentMoves => currentMoves;

    public event Action<int> OnMovesChanged;

    // GAME END FLAGS
    private bool isWinPending;
    private bool isLosePending;

    // GAME STATE OBSERVERS
    private readonly List<IGameStateListener> stateListeners =
        new List<IGameStateListener>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        ChangeState(GameState.Menu);
    }

    // ----------------------------------
    // GAME STATE MANAGEMENT
    // ----------------------------------

    public void RegisterListener(IGameStateListener listener)
    {
        if (!stateListeners.Contains(listener))
        {
            stateListeners.Add(listener);
            listener.OnGameStateChanged(CurrentState);
        }
    }

    public void UnregisterListener(IGameStateListener listener)
    {
        stateListeners.Remove(listener);
    }

    public void ChangeState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        Debug.Log(
            $"<color=cyan>[GameManager]</color> State Changed to: {newState}"
        );

        foreach (var listener in stateListeners)
        {
            listener.OnGameStateChanged(CurrentState);
        }
    }

    // ----------------------------------
    // MOVE SYSTEM
    // ----------------------------------

    public void SetMoves(int moves)
    {
        currentMoves = Mathf.Max(0, moves);

        // Reset pending game-end states.
        isWinPending = false;
        isLosePending = false;

        // Notify UI.
        OnMovesChanged?.Invoke(currentMoves);
    }

    public void DecreaseMove()
    {
        if (CurrentState != GameState.Playing ||
            currentMoves <= 0)
            return;

        currentMoves--;

        Debug.Log(
            $"<color=orange>[GameManager]</color> Moves: {currentMoves}"
        );

        // Notify UI.
        OnMovesChanged?.Invoke(currentMoves);

        if (currentMoves <= 0)
        {
            // Wait until board animations finish.
            isLosePending = true;
        }
    }

    // ----------------------------------
    // WIN / LOSE MANAGEMENT
    // ----------------------------------

    public void WinGame()
    {
        if (CurrentState != GameState.Playing)
            return;

        isWinPending = true;

        EvaluateGameEnd();
    }

    public void EvaluateGameEnd()
    {
        // Never interrupt active board animations.
        if (BoardOrchestrator.Instance != null &&
            BoardOrchestrator.Instance.IsAnimating)
            return;

        // Win always takes priority over Lose.
        if (isWinPending)
        {
            ChangeState(GameState.LevelComplete);
            isWinPending = false;
        }
        else if (isLosePending)
        {
            ChangeState(GameState.GameOver);
            isLosePending = false;
        }
    }

    public bool CanPlay()
    {
        return CurrentState == GameState.Playing;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
