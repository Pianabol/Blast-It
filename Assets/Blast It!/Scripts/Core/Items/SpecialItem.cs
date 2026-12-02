
using UnityEngine;

[DisallowMultipleComponent]
public class SpecialItem : MonoBehaviour
{
    [Header("Special Item Properties")]
    [SerializeField]
    private SpecialItemType specialType =
        SpecialItemType.None;

    // Read-only properties.
    public SpecialItemType Type => specialType;

    public int X { get; private set; }
    public int Y { get; private set; }

    /// <summary>
    /// Called whenever this item is retrieved from the pool.
    /// Resets its state before reuse.
    /// </summary>
    public void Initialize(SpecialItemType newType)
    {
        LeanTween.cancel(gameObject);

        specialType = newType;

        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Updates the item's logical board coordinates.
    /// </summary>
    public void UpdateCoordinates(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>
    /// Moves the item to a world position.
    /// Used by spawning, gravity and board operations.
    /// </summary>
    public void MoveTo(
        Vector3 targetPosition,
        float duration = 0.35f)
    {
        LeanTween.cancel(gameObject);

        if (duration <= 0f)
        {
            transform.position = targetPosition;
            return;
        }

        LeanTween.move(
            gameObject,
            targetPosition,
            duration
        ).setEaseInOutQuad();
    }

    /// <summary>
    /// Stops running tweens when the item is disabled.
    /// </summary>
    private void OnDisable()
    {
        LeanTween.cancel(gameObject);
    }
}
