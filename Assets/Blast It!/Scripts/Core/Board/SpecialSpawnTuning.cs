using System;
using UnityEngine;

/// <summary>
/// Serialized settings only. The orchestrator owns one instance;
/// spawn code receives it as a dependency (no extra Singleton).
/// </summary>
[Serializable]
public sealed class SpecialSpawnTuning
{
    [Header("Pattern Presentation")]
    [Min(0f)] public float patternHold = 0.45f;

    [Header("Spawn Scale (relative to the original prefab)")]
    [Min(0.01f)] public float baseScale = 0.80f;
    [Range(0.01f, 1f)] public float startScaleMultiplier = 0.55f;
    [Min(1f)] public float peakScaleMultiplier = 1.08f;

    [Header("Spawn Timing")]
    [Min(0f)] public float anticipation = 0.12f;
    [Min(0.01f)] public float growDuration = 0.28f;
    [Min(0.01f)] public float settleDuration = 0.20f;
    [Min(0f)] public float finalHold = 0.35f;
}
