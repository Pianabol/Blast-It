
using System;
using System.Collections;
using UnityEngine;

public class PooledVFX : MonoBehaviour
{
    public enum ReturnMode
    {
        WhenParticlesFinish,
        Timed
    }

    [Header("Lifetime Settings")]
    [SerializeField] private ReturnMode returnMode =
        ReturnMode.WhenParticlesFinish;

    [SerializeField, Min(0.05f)]
    private float emissionDuration = 0.8f;

    [SerializeField, Min(0.5f)]
    private float safetyTimeout = 8f;

    private ParticleSystem[] particleSystems;
    private Action<PooledVFX> onFinished;
    private Coroutine lifetimeRoutine;

    private void Awake()
    {
        // Cache all particle systems, including children.
        particleSystems =
            GetComponentsInChildren<ParticleSystem>(true);
    }

    public void Initialize(Action<PooledVFX> returnCallback)
    {
        onFinished = returnCallback;
    }

    public void Play()
    {
        if (!isActiveAndEnabled)
            return;

        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }

        if (particleSystems == null ||
            particleSystems.Length == 0)
        {
            Debug.LogWarning(
                $"[PooledVFX] No ParticleSystem: {name}", this);

            Finish();
            return;
        }

        // Restart all particle systems from a clean state.
        foreach (ParticleSystem ps in particleSystems)
        {
            if (ps == null) continue;

            ps.Stop(false,
                ParticleSystemStopBehavior.StopEmittingAndClear);

            ps.Play(false);
        }

        lifetimeRoutine = StartCoroutine(WatchLifetime());
    }

    private IEnumerator WatchLifetime()
    {
        float elapsed = 0f;
        bool emissionStopped = false;

        while (true)
        {
            // Stop looped effects after configured duration.
            if (returnMode == ReturnMode.Timed &&
                !emissionStopped &&
                elapsed >= emissionDuration)
            {
                StopEmission();
                emissionStopped = true;
            }

            bool particlesAlive = false;

            foreach (ParticleSystem ps in particleSystems)
            {
                if (ps != null && ps.IsAlive(false))
                {
                    particlesAlive = true;
                    break;
                }
            }

            if (!particlesAlive)
                break;

            // Safety against accidentally infinite effects.
            if (elapsed >= safetyTimeout)
            {
                Debug.LogWarning(
                    $"[PooledVFX] Timeout: {name}", this);

                ClearParticles();
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        lifetimeRoutine = null;
        Finish();
    }

    private void StopEmission()
    {
        foreach (ParticleSystem ps in particleSystems)
        {
            if (ps == null) continue;

            ps.Stop(false,
                ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void ClearParticles()
    {
        foreach (ParticleSystem ps in particleSystems)
        {
            if (ps == null) continue;

            ps.Stop(false,
                ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Finish()
    {
        if (onFinished != null)
            onFinished.Invoke(this);
        else
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }

        if (particleSystems != null)
            ClearParticles();
    }
}
