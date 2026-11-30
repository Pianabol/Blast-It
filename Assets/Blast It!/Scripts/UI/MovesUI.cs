
using TMPro;
using UnityEngine;

public class MovesUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI movesText;

    [Header("Pop Animation")]
    [SerializeField] private float popScale = 1.2f;
    [SerializeField] private float popDuration = 0.12f;

    private GameManager subscribedManager;
    private Vector3 originalScale = Vector3.one;
    private int previousMoves;

    private void Awake()
    {
        if (movesText != null)
            originalScale = movesText.transform.localScale;
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        // Fallback for initialization order.
        Subscribe();
    }

    private void Subscribe()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null)
            return;

        if (subscribedManager != manager)
        {
            Unsubscribe();

            subscribedManager = manager;
            subscribedManager.OnMovesChanged += HandleMovesChanged;
        }

        // Always read current data when UI becomes active.
        previousMoves = manager.CurrentMoves;
        UpdateText(previousMoves);
    }

    private void HandleMovesChanged(int remainingMoves)
    {
        bool decreased = remainingMoves < previousMoves;

        previousMoves = remainingMoves;

        UpdateText(remainingMoves);

        if (decreased)
            PlayPopAnimation();
    }

    private void UpdateText(int amount)
    {
        if (movesText == null)
            return;

        movesText.text = amount.ToString();
    }

    private void PlayPopAnimation()
    {
        if (movesText == null)
            return;

        GameObject textObject = movesText.gameObject;

        LeanTween.cancel(textObject);

        movesText.transform.localScale = originalScale;

        LeanTween.scale(
            textObject,
            originalScale * popScale,
            popDuration
        )
        .setEaseOutBack()
        .setOnComplete(() =>
        {
            LeanTween.scale(
                textObject,
                originalScale,
                popDuration
            ).setEaseInOutQuad();
        });
    }

    private void Unsubscribe()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnMovesChanged -= HandleMovesChanged;
            subscribedManager = null;
        }
    }

    private void OnDisable()
    {
        Unsubscribe();

        if (movesText != null)
        {
            LeanTween.cancel(movesText.gameObject);
            movesText.transform.localScale = originalScale;
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }
}
