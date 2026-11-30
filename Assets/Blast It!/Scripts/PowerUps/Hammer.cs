
using System.Collections;
using UnityEngine;

public class Hammer : MonoBehaviour
{
    public void Activate()
    {
        PowerUpManager manager = PowerUpManager.Instance;

        if (manager == null)
            return;

        manager.SelectPowerUp(PowerUpType.Hammer);
    }

    public bool TryUseAt(int x, int y)
    {
        PowerUpManager manager = PowerUpManager.Instance;
        BoardOrchestrator board = BoardOrchestrator.Instance;

        if (manager == null || board == null)
            return false;

        if (manager.SelectedPowerUp != PowerUpType.Hammer)
            return false;

        if (!board.CanHammerTarget(x, y))
            return false;

        // Prevent simultaneous PowerUp usage.
        if (!manager.TryBeginUse(PowerUpType.Hammer))
            return false;

        StartCoroutine(ExecuteRoutine(x, y));

        return true;
    }

    private IEnumerator ExecuteRoutine(int x, int y)
    {
        yield return StartCoroutine(
            BoardOrchestrator.Instance.ExecuteHammer(x, y)
        );

        // Consume exactly one Hammer after execution.
        PowerUpManager.Instance.FinishUse(true);
    }
}
