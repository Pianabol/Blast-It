
using System;
using System.Collections.Generic;
using UnityEngine;

public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    [Header("Starting Amounts")]
    [SerializeField, Min(0)] private int shuffleAmount = 2;
    [SerializeField, Min(0)] private int hammerAmount = 2;
    [SerializeField, Min(0)] private int bombAmount = 2;

    [Header("PowerUp References")]
    [SerializeField] private Shuffle shufflePowerUp;
    [SerializeField] private Hammer hammerPowerUp;
    [SerializeField] private Bomb bombPowerUp;

    public PowerUpType SelectedPowerUp { get; private set; }
        = PowerUpType.None;

    public bool IsUsingPowerUp { get; private set; }

    public event Action<PowerUpType, int> OnAmountChanged;
    public event Action<PowerUpType> OnSelectionChanged;

    private readonly Dictionary<PowerUpType, int> amounts = new();

    private PowerUpType executingPowerUp = PowerUpType.None;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        amounts[PowerUpType.Shuffle] = shuffleAmount;
        amounts[PowerUpType.Hammer] = hammerAmount;
        amounts[PowerUpType.Bomb] = bombAmount;
    }

    //terso
    
    public bool TryUseSelectedAt(int x, int y)
    {
        if (IsUsingPowerUp)
            return false;

        switch (SelectedPowerUp)
        {
            case PowerUpType.Hammer:
                return hammerPowerUp != null &&
                    hammerPowerUp.TryUseAt(x, y);

            case PowerUpType.Bomb:
                return bombPowerUp != null &&
                    bombPowerUp.TryUseAt(x, y);

            default:
                return false;
        }
    }



    public void UseShuffle()
    {
        if (shufflePowerUp != null)
            shufflePowerUp.Execute();
    }

    public void UseHammer()
    {
        if (hammerPowerUp != null)
            hammerPowerUp.Activate();
    }

    public void UseBomb()
    {
        if (bombPowerUp != null)
            bombPowerUp.Activate();
    }
    public int GetAmount(PowerUpType type)
    {
        return amounts.TryGetValue(type, out int amount)
            ? amount
            : 0;
    }

    public bool CanUse(PowerUpType type)
    {
        if (IsUsingPowerUp) return false;

        if (GameManager.Instance == null ||
            !GameManager.Instance.CanPlay())
            return false;

        if (BoardOrchestrator.Instance == null ||
            BoardOrchestrator.Instance.IsAnimating)
            return false;

        return GetAmount(type) > 0;
    }

    public void SelectPowerUp(PowerUpType type)
    {
        if (type != PowerUpType.Hammer &&
            type != PowerUpType.Bomb)
            return;

        if (SelectedPowerUp == type)
        {
            CancelSelection();
            return;
        }

        if (!CanUse(type)) return;

        // Clear previously selected board item.
        BoardOrchestrator.Instance.CancelCurrentSelection();

        SelectedPowerUp = type;
        OnSelectionChanged?.Invoke(type);
    }

    public void CancelSelection()
    {
        if (SelectedPowerUp == PowerUpType.None) return;

        SelectedPowerUp = PowerUpType.None;
        OnSelectionChanged?.Invoke(PowerUpType.None);
    }

    public bool TryBeginUse(PowerUpType type)
    {
        if (!CanUse(type)) return false;

        IsUsingPowerUp = true;
        executingPowerUp = type;

        CancelSelection();

        return true;
    }

    public void FinishUse(bool success)
    {
        if (!IsUsingPowerUp) return;

        if (success && amounts[executingPowerUp] > 0)
        {
            amounts[executingPowerUp]--;

            OnAmountChanged?.Invoke(
                executingPowerUp,
                amounts[executingPowerUp]
            );
        }

        executingPowerUp = PowerUpType.None;
        IsUsingPowerUp = false;
    }


    public void CancelForBoardTransition()
    {
        bool wasUsingPowerUp = IsUsingPowerUp;

        // Stop independent PowerUp coroutines.
        if (bombPowerUp != null)
        {
            bombPowerUp.StopAllCoroutines();
        }

        if (hammerPowerUp != null)
        {
            hammerPowerUp.StopAllCoroutines();
        }

        if (shufflePowerUp != null)
        {
            shufflePowerUp.StopAllCoroutines();
        }

        // Release execution lock without consuming a charge.
        FinishUse(false);

        // Clear any pending PowerUp selection.
        CancelSelection();

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[PowerUpManager] Board transition cleanup. " +
            $"WasUsing={wasUsingPowerUp}, " +
            $"IsUsingNow={IsUsingPowerUp}"
        );
    #endif
    }

    public void ResetAmountsForLevelStart()
    {
        // Reset any unfinished execution state.
        FinishUse(false);
        CancelSelection();

        // Restore Inspector-configured starting amounts.
        amounts[PowerUpType.Shuffle] =
            Mathf.Max(0, shuffleAmount);

        amounts[PowerUpType.Hammer] =
            Mathf.Max(0, hammerAmount);

        amounts[PowerUpType.Bomb] =
            Mathf.Max(0, bombAmount);

        // Notify UI so counters and buttons are refreshed.
        OnAmountChanged?.Invoke(
            PowerUpType.Shuffle,
            amounts[PowerUpType.Shuffle]
        );

        OnAmountChanged?.Invoke(
            PowerUpType.Hammer,
            amounts[PowerUpType.Hammer]
        );

        OnAmountChanged?.Invoke(
            PowerUpType.Bomb,
            amounts[PowerUpType.Bomb]
        );

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[PowerUpManager] Level starting amounts restored. " +
            $"Shuffle={amounts[PowerUpType.Shuffle]}, " +
            $"Hammer={amounts[PowerUpType.Hammer]}, " +
            $"Bomb={amounts[PowerUpType.Bomb]}"
        );
    #endif
    }



    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
