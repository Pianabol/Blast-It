using UnityEngine;
using UnityEngine.EventSystems;

public class InputManager : MonoBehaviour
{
    [Header("Raycast Settings")]
    [SerializeField] private LayerMask boardLayer;
    [SerializeField] private float rayDistance = 100f;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            bool pointerOverUI = false;

            if (EventSystem.current != null)
            {
                pointerOverUI = Input.touchCount > 0
                    ? EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
                    : EventSystem.current.IsPointerOverGameObject();
            }

            if (!pointerOverUI)
                HandleClick(Input.mousePosition);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Manual Shuffle shortcut for development only.
        if (Input.GetKeyDown(KeyCode.S))
            TriggerManualShuffle();
#endif
    }

    private void HandleClick(Vector3 screenPosition)
    {
        CameraManager cameraManager = CameraManager.Instance;
        BoardManager boardManager = BoardManager.Instance;

        if (cameraManager == null || boardManager == null)
            return;

        Ray ray = cameraManager.GetScreenRay(screenPosition);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.DrawRay(ray.origin, ray.direction * rayDistance, Color.red, 2f);
#endif

        if (!Physics.Raycast(ray, out RaycastHit hit, rayDistance, boardLayer))
            return;

        Vector2Int gridCoordinate = boardManager.WorldToGridPosition(hit.point);

        if (!boardManager.IsValidCoordinate(gridCoordinate.x, gridCoordinate.y))
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("<color=grey>[INPUT]</color> Tahta sınırları dışına tıklandı.");
#endif
            return;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"<color=yellow>[INPUT]</color> Tıklanan Hücre: [{gridCoordinate.x}, {gridCoordinate.y}]");
#endif

        PowerUpManager powerUpManager = PowerUpManager.Instance;

        if (powerUpManager != null)
        {
            // Ignore input while a PowerUp is being executed.
            if (powerUpManager.IsUsingPowerUp)
                return;

            if (powerUpManager.SelectedPowerUp != PowerUpType.None)
            {
                powerUpManager.TryUseSelectedAt(gridCoordinate.x, gridCoordinate.y);
                return; // Do not forward PowerUp clicks to normal swapping.
            }
        }

        BoardOrchestrator orchestrator = BoardOrchestrator.Instance;

        if (orchestrator != null)
        {
            orchestrator.OnCellClicked(gridCoordinate.x, gridCoordinate.y);
        }
        else
        {
            Debug.LogError("[InputManager] BoardOrchestrator bulunamadı!");
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void TriggerManualShuffle()
    {
        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.UseShuffle();
    }
#endif
}
