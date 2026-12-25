
using System;
using System.Collections;
using UnityEngine;

public class BombScreenFX : MonoBehaviour
{
    public static BombScreenFX Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private RectTransform bombRoot;
    [SerializeField] private RectTransform bomb2D;
    [SerializeField] private RectTransform sourceIcon;

    [Header("Position Settings")]
    [SerializeField] private Vector2 dropStartOffset =
        new Vector2(0f, 45f);

    [SerializeField] private Vector2 impactOffset =
        Vector2.zero;

    [Header("Animation Timing")]
    [SerializeField, Min(0.01f)]
    private float flightDuration = 0.25f;

    [SerializeField, Min(0.01f)]
    private float dropDuration = 0.18f;

    [Header("Scale Settings")]
    [SerializeField, Range(0.05f, 1f)]
    private float impactScale = 0.2f;

    private RectTransform fxLayer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        fxLayer = transform as RectTransform;

        if (bombRoot != null)
            bombRoot.gameObject.SetActive(false);
    }

    
    public IEnumerator PlayRoutine(
        Vector3 targetWorldPosition,
        bool spawnFromTop = false)
    {
        if (bombRoot == null ||
            bomb2D == null ||
            fxLayer == null ||
            Camera.main == null ||
            (!spawnFromTop && sourceIcon == null))
        {
            Debug.LogError(
                "[BombScreenFX] Missing references or camera!"
            );

            yield break;
        }

        Canvas fxCanvas = GetComponentInParent<Canvas>();

        Camera fxCamera =
            fxCanvas != null &&
            fxCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? fxCanvas.worldCamera
                : null;

        Vector2 sourceScreenPosition;

        if (spawnFromTop)
        {
            // Square Blast:
            // Start just outside the top-center screen edge.
            const float extraPixels = 60f;

            sourceScreenPosition = new Vector2(
                Screen.width * 0.5f,
                Screen.height + extraPixels
            );
        }
        else
        {
            // Normal Bomb PowerUp:
            // Start from the existing PowerUp button.
            Canvas sourceCanvas =
                sourceIcon.GetComponentInParent<Canvas>();

            Camera sourceCamera =
                sourceCanvas != null &&
                sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? sourceCanvas.worldCamera
                    : null;

            Vector3 sourceWorldPosition =
                sourceIcon.TransformPoint(sourceIcon.rect.center);

            sourceScreenPosition =
                RectTransformUtility.WorldToScreenPoint(
                    sourceCamera,
                    sourceWorldPosition
                );
        }

        // Convert the selected board cell to screen space.
        Vector3 targetScreenPosition =
            Camera.main.WorldToScreenPoint(targetWorldPosition);

        if (targetScreenPosition.z <= 0f)
            yield break;

        bool sourceValid =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                fxLayer,
                sourceScreenPosition,
                fxCamera,
                out Vector2 startPosition
            );

        bool targetValid =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                fxLayer,
                targetScreenPosition,
                fxCamera,
                out Vector2 targetPosition
            );

        if (!sourceValid || !targetValid)
            yield break;

        Vector2 dropPosition =
            targetPosition + dropStartOffset;

        Vector2 impactPosition =
            targetPosition + impactOffset;

        // Reset animation state.
        bombRoot.anchoredPosition = startPosition;
        bombRoot.localRotation = Quaternion.identity;
        bombRoot.localScale = Vector3.one;

        bomb2D.anchoredPosition = Vector2.zero;
        bomb2D.localRotation = Quaternion.identity;
        bomb2D.localScale = Vector3.one;

        bomb2D.gameObject.SetActive(true);
        bombRoot.gameObject.SetActive(true);

        bombRoot.SetAsLastSibling();

        // 1. Fly toward the target.
        yield return Animate(
            flightDuration,
            t =>
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);

                bombRoot.anchoredPosition =
                    Vector2.Lerp(
                        startPosition,
                        dropPosition,
                        eased
                    );
            }
        );

        // 2. Drop and shrink.
        yield return Animate(
            dropDuration,
            t =>
            {
                float eased = t * t;

                bombRoot.anchoredPosition =
                    Vector2.Lerp(
                        dropPosition,
                        impactPosition,
                        eased
                    );

                float scale = Mathf.Lerp(
                    1f,
                    impactScale,
                    eased
                );

                bomb2D.localScale = Vector3.one * scale;
            }
        );

        // 3. Hide the visual before gameplay explosion.
        bombRoot.gameObject.SetActive(false);
    }


    private IEnumerator Animate(
        float duration,
        Action<float> onUpdate)
    {
        duration = Mathf.Max(0.01f, duration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            onUpdate?.Invoke(t);

            yield return null;
        }

        onUpdate?.Invoke(1f);
    }

    public void ResetVisual()
    {
        if (bombRoot == null)
            return;

        // Hide interrupted screen animation.
        bombRoot.gameObject.SetActive(false);

        // Restore default visual state.
        bombRoot.localScale = Vector3.one;
        bombRoot.localRotation = Quaternion.identity;

        if (bomb2D != null)
        {
            bomb2D.localScale = Vector3.one;
            bomb2D.localRotation = Quaternion.identity;
        }
    }


    private void OnDisable()
    {
        if (bombRoot != null)
            bombRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
