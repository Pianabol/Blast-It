
using System;
using System.Collections;
using UnityEngine;

public class HammerScreenFX : MonoBehaviour
{
    public static HammerScreenFX Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private RectTransform hammerRoot;
    [SerializeField] private RectTransform hammer2D;
    [SerializeField] private RectTransform sourceIcon;

    [Header("Position Settings")]
    [SerializeField] private Vector2 readyOffset =
        new Vector2(65f, 75f);

    [SerializeField] private Vector2 impactOffset =
        Vector2.zero;

    [Header("Animation Timing")]
    [SerializeField] private float flightDuration = 0.25f;
    [SerializeField] private float swingDuration = 0.11f;
    [SerializeField] private float recoilDuration = 0.15f;
    [SerializeField] private float hitInterval = 0.05f;

    [Header("Rotation")]
    [SerializeField] private float readyAngle = -25f;
    [SerializeField] private float impactAngle = 35f;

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

        if (hammerRoot != null)
            hammerRoot.gameObject.SetActive(false);
    }

    public IEnumerator PlayRoutine(
        Vector3 targetWorldPosition,
        Action<int> onImpact)
    {
        if (hammerRoot == null ||
            hammer2D == null ||
            sourceIcon == null ||
            fxLayer == null ||
            Camera.main == null)
        {
            Debug.LogError(
                "[HammerScreenFX] Missing references or camera!"
            );

            yield break;
        }

        Canvas fxCanvas = GetComponentInParent<Canvas>();

        Canvas sourceCanvas =
            sourceIcon.GetComponentInParent<Canvas>();

        Camera fxCamera =
            fxCanvas != null &&
            fxCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? fxCanvas.worldCamera
                : null;

        Camera sourceCamera =
            sourceCanvas != null &&
            sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? sourceCanvas.worldCamera
                : null;

        // Convert the source UI icon to screen space.
        Vector3 sourceWorldPosition =
            sourceIcon.TransformPoint(sourceIcon.rect.center);

        Vector2 sourceScreenPosition =
            RectTransformUtility.WorldToScreenPoint(
                sourceCamera,
                sourceWorldPosition
            );

        // Convert the 3D target position to screen space.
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

        // The root will stay at this position during all strikes.
        Vector2 hammerPosition =
            targetPosition + readyOffset + impactOffset;

        // Reset the root and image.
        hammerRoot.anchoredPosition = startPosition;
        hammerRoot.localRotation = Quaternion.identity;
        hammerRoot.localScale = Vector3.one;

        hammer2D.anchoredPosition = Vector2.zero;
        hammer2D.localRotation = Quaternion.identity;
        hammer2D.localScale = Vector3.one;

        hammer2D.gameObject.SetActive(true);
        hammerRoot.gameObject.SetActive(true);

        hammerRoot.SetAsLastSibling();

        // 1. Fly the root from the UI button to the target.
        yield return Animate(
            flightDuration,
            t =>
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);

                hammerRoot.anchoredPosition =
                    Vector2.Lerp(
                        startPosition,
                        hammerPosition,
                        eased
                    );

                hammer2D.localRotation =
                    Quaternion.Euler(
                        0f,
                        0f,
                        Mathf.Lerp(0f, readyAngle, eased)
                    );
            }
        );

        // Fix the root position before striking.
        hammerRoot.anchoredPosition = hammerPosition;

        // 2. Perform three synchronized strikes.
        for (int hit = 1; hit <= 3; hit++)
        {
            // Swing the hammer image only.
            yield return Animate(
                swingDuration,
                t =>
                {
                    float eased = t * t;

                    float angle = Mathf.Lerp(
                        readyAngle,
                        impactAngle,
                        eased
                    );

                    hammer2D.localRotation =
                        Quaternion.Euler(0f, 0f, angle);
                }
            );

            // Notify BoardOrchestrator at the exact impact.
            onImpact?.Invoke(hit);

            // 3. Recoil the hammer image only.
            yield return Animate(
                recoilDuration,
                t =>
                {
                    float eased = Mathf.SmoothStep(0f, 1f, t);

                    float angle = Mathf.Lerp(
                        impactAngle,
                        readyAngle,
                        eased
                    );

                    hammer2D.localRotation =
                        Quaternion.Euler(0f, 0f, angle);
                }
            );

            if (hit < 3)
                yield return new WaitForSeconds(hitInterval);
        }

        // 4. Hide the visual after all three impacts.
        hammerRoot.gameObject.SetActive(false);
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
        if (hammerRoot == null)
            return;

        // Hide interrupted screen animation.
        hammerRoot.gameObject.SetActive(false);

        // Restore default visual state.
        hammerRoot.localScale = Vector3.one;
        hammerRoot.localRotation = Quaternion.identity;

        if (hammer2D != null)
        {
            hammer2D.localScale = Vector3.one;
            hammer2D.localRotation = Quaternion.identity;
        }
    }


    private void OnDisable()
    {
        if (hammerRoot != null)
            hammerRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
