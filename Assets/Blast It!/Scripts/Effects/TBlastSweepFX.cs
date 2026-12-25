
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TBlastSweepFX : MonoBehaviour
{
    public static TBlastSweepFX Instance { get; private set; }

    [SerializeField]
    private ParticleSystem dustParticles;

    // Temporary prominent values for visual validation.
    private const int ParticlesPerCell = 32;
    private const float ParticleLifetime = 1.0f;
    private const float ParticleSize = 0.38f;
    private const float HeightOffset = 1.0f;

    private static readonly Color SparkColor =
        new Color(1f, 0.3f, 0.8f, 1f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dustParticles == null)
        {
            Debug.LogError(
                "[TBlastFX] ParticleSystem missing."
            );
            enabled = false;
            return;
        }

        ConfigureParticleSystem();
    }

    private void ConfigureParticleSystem()
    {
        var main = dustParticles.main;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = ParticleLifetime;
        main.startSize = ParticleSize;
        main.startSpeed = 0.65f;
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.maxParticles = 512;

        var emission = dustParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;

        var shape = dustParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        // Control fading entirely from code.
        var colorOverLifetime =
            dustParticles.colorOverLifetime;

        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // Remain visible for most of the lifetime,
        // then shrink smoothly.
        var sizeOverLifetime =
            dustParticles.sizeOverLifetime;

        sizeOverLifetime.enabled = true;

        AnimationCurve sizeCurve =
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.65f, 0.9f),
                new Keyframe(1f, 0f)
            );

        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(
                1f,
                sizeCurve
            );

        dustParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        dustParticles.Play(true);
    }

    public void EmitCellHit(Vector3 worldPosition)
    {
        if (!isActiveAndEnabled ||
            dustParticles == null)
        {
            return;
        }

        if (!dustParticles.isPlaying)
            dustParticles.Play(true);

        worldPosition.y += HeightOffset;

        ParticleSystem.EmitParams parameters =
            new ParticleSystem.EmitParams
            {
                position = worldPosition,
                applyShapeToPosition = true,
                startLifetime = ParticleLifetime,
                startSize = ParticleSize,
                startColor = SparkColor
            };

        dustParticles.Emit(parameters, ParticlesPerCell);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[TBlastFX] EmitCellHit called. " +
            $"Position={worldPosition}, " +
            $"Alive={dustParticles.particleCount}"
        );
#endif
    }

    public void ClearForBoardTransition()
    {
        if (dustParticles != null)
            dustParticles.Clear(true);
    }

#if UNITY_EDITOR
    [ContextMenu("Debug/Emit Center Dust")]
    private void DebugEmitCenterDust()
    {
        if (!Application.isPlaying)
            return;

        BoardManager board = BoardManager.Instance;

        if (board == null ||
            board.Width == 0 ||
            board.Height == 0)
            return;

        Vector3 position =
            board.GridToWorldPosition(
                board.Width / 2,
                board.Height / 2
            );

        position.y = 0.5f;

        EmitCellHit(position);
    }
#endif

    private void OnDisable()
    {
        ClearForBoardTransition();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
