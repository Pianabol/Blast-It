using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls only the visual appearance and timing of newly spawned SpecialItems.
/// Yielding this routine keeps gravity/cascade paused until animation completes.
/// </summary>
public static class SpecialItemSpawnAnimator
{
    public static IEnumerator PlayRoutine(
        IReadOnlyList<SpecialItem> spawned,
        SpecialSpawnTuning settings)
    {
        if (spawned == null || spawned.Count == 0)
            yield break;

        if (settings == null)
            settings = new SpecialSpawnTuning();

        float baseScale = Mathf.Max(0.01f, settings.baseScale);
        float startScale = baseScale * Mathf.Clamp01(settings.startScaleMultiplier);
        float peakScale = baseScale * Mathf.Max(1f, settings.peakScaleMultiplier);

        // Set initial scale before any visual transition.
        foreach (SpecialItem special in spawned)
        {
            if (special == null) continue;
            LeanTween.cancel(special.gameObject);
            special.transform.localScale = Vector3.one * startScale;
        }

        if (settings.anticipation > 0f)
            yield return new WaitForSeconds(settings.anticipation);

        foreach (SpecialItem special in spawned)
        {
            if (special == null) continue;
            LeanTween.scale(
                special.gameObject,
                Vector3.one * peakScale,
                settings.growDuration
            ).setEaseOutBack();
        }

        yield return new WaitForSeconds(settings.growDuration);

        foreach (SpecialItem special in spawned)
        {
            if (special == null) continue;
            LeanTween.cancel(special.gameObject);
            LeanTween.scale(
                special.gameObject,
                Vector3.one * baseScale,
                settings.settleDuration
            ).setEaseInOutQuad();
        }

        yield return new WaitForSeconds(settings.settleDuration);

        // Avoid small tween completion drift: establish exact final scale.
        foreach (SpecialItem special in spawned)
        {
            if (special == null) continue;
            LeanTween.cancel(special.gameObject);
            special.transform.localScale = Vector3.one * baseScale;
        }

        if (settings.finalHold > 0f)
            yield return new WaitForSeconds(settings.finalHold);
    }
}
