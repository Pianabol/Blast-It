
using UnityEngine;

public class VFXTest : MonoBehaviour
{
    [Header("Test Settings")]
    [SerializeField] private VFXType effectType = VFXType.BombPoof;
    [SerializeField] private KeyCode testKey = KeyCode.P;

    private void Update()
    {
        if (Input.GetKeyDown(testKey))
        {
            PlayTestEffect();
        }
    }

    private void PlayTestEffect()
    {
        if (VFXManager.Instance == null)
        {
            Debug.LogWarning("[VFXTest] VFXManager missing!");
            return;
        }

        Vector3 position = Vector3.zero;

        // Spawn at the center of the board if available.
        if (BoardManager.Instance != null &&
            BoardManager.Instance.Width > 0 &&
            BoardManager.Instance.Height > 0)
        {
            int centerX = BoardManager.Instance.Width / 2;
            int centerY = BoardManager.Instance.Height / 2;

            position = BoardManager.Instance.GridToWorldPosition(
                centerX, centerY
            );

            position.y = 0.5f;
        }

        bool success = VFXManager.Instance.Play(
            effectType,
            position
        );

        Debug.Log(
            $"[VFXTest] {effectType} played: {success}"
        );
    }
}
