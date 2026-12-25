
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Executes T-Blast waves over time.
/// Supports chained T-Blast and L-Blast activations.
///
/// Board destruction is delegated to BoardExplosionResolver
/// so existing pooling and interrupted-reload cleanup remain intact.
/// </summary>
public static class TBlastSweepResolver
{
    private struct BlastWave
    {
        public SpecialItemType Type;
        public int X;
        public int Y;
        public int StartStep;
        public int MaxStep;

        public BlastWave(
            SpecialItemType type,
            int x,
            int y,
            int startStep,
            BoardManager board)
        {
            Type = type;
            X = x;
            Y = y;
            StartStep = startStep;

            MaxStep = type == SpecialItemType.TBlast
                ? TBlastSweepPlanner.GetMaxStep(board, x, y)
                : 1;
        }
    }

    public static IEnumerator ExecuteRoutine(
        Cell origin,
        BoardOrchestrator coroutineHost,
        float stepInterval)
    {
        BoardManager board = BoardManager.Instance;

        if (board == null ||
            coroutineHost == null ||
            origin == null ||
            !origin.IsPlayable ||
            !origin.HasSpecialItem ||
            origin.CurrentSpecialItem.Type !=
                SpecialItemType.TBlast)
        {
            yield break;
        }

        // Every SpecialItem creates at most one wave.
        List<BlastWave> waves = new List<BlastWave>(4);

        HashSet<Cell> activatedSpecials =
            new HashSet<Cell>();

        // Prevent duplicate destruction and effects.
        HashSet<Cell> processedCells =
            new HashSet<Cell>();

        // Reusable buffer for each wave step.
        List<Cell> stepBuffer = new List<Cell>(9);

        BlastWave initialWave = new BlastWave(
            SpecialItemType.TBlast,
            origin.X,
            origin.Y,
            0,
            board
        );

        waves.Add(initialWave);
        activatedSpecials.Add(origin);

        int lastStep = initialWave.MaxStep;

        WaitForSeconds stepWait = new WaitForSeconds(
            Mathf.Max(0.01f, stepInterval)
        );

        // Track the latest removal Coroutine.
        // Older batches begin earlier and use the same duration.
        Coroutine lastRemoval = null;

        for (int step = 0; step <= lastStep; step++)
        {
            // Created only when at least one cell is hit.
            HashSet<Cell> currentBatch = null;

            // New chain waves are processed from the next step.
            int waveCount = waves.Count;

            for (int i = 0; i < waveCount; i++)
            {
                BlastWave wave = waves[i];

                int localStep = step - wave.StartStep;

                if (localStep < 0 ||
                    localStep > wave.MaxStep)
                {
                    continue;
                }

                stepBuffer.Clear();

                if (wave.Type == SpecialItemType.TBlast)
                {
                    TBlastSweepPlanner.CollectStep(
                        board,
                        wave.X,
                        wave.Y,
                        localStep,
                        stepBuffer
                    );
                }
                else if (
                    wave.Type == SpecialItemType.LBlast &&
                    localStep == 1)
                {
                    CollectLBlastTargets(
                        board,
                        wave.X,
                        wave.Y,
                        stepBuffer
                    );
                }

                foreach (Cell cell in stepBuffer)
                {
                    // Each cell is destroyed at most once.
                    if (!processedCells.Add(cell))
                        continue;

                    // Check SpecialItem type BEFORE removal.
                    if (cell.HasSpecialItem &&
                        activatedSpecials.Add(cell))
                    {
                        SpecialItemType type =
                            cell.CurrentSpecialItem.Type;

                        if (type == SpecialItemType.TBlast ||
                            type == SpecialItemType.LBlast)
                        {
                            BlastWave chainWave =
                                new BlastWave(
                                    type,
                                    cell.X,
                                    cell.Y,
                                    step,
                                    board
                                );

                            waves.Add(chainWave);

                            lastStep = Mathf.Max(
                                lastStep,
                                step + chainWave.MaxStep
                            );
                        }
                    }

                    if (currentBatch == null)
                    {
                        currentBatch =
                            new HashSet<Cell>();
                    }

                    currentBatch.Add(cell);
                }
            }

             
            if (currentBatch != null &&
                currentBatch.Count > 0)
            {
                // Emit pink dust for every affected cell.
                TBlastSweepFX sweepFX =
                    TBlastSweepFX.Instance;

                if (sweepFX != null)
                {
                    foreach (Cell cell in currentBatch)
                    {
                        Vector3 position =
                            board.GridToWorldPosition(
                                cell.X,
                                cell.Y
                            );

                        position.y = 0.5f;

                        sweepFX.EmitCellHit(position);
                    }
                }
                else
                {
                    Debug.LogWarning(
                        "[TBlastFX] Instance missing during sweep!"
                    );
                }

                // Remove affected objects using existing
                // pooling and interruption-safe cleanup.
                //
                // Disable NormalMatchBurst only for this
                // sweep because it has its own particle FX.
                lastRemoval = coroutineHost.StartCoroutine(
                    BoardExplosionResolver
                        .RemoveAffectedCellsRoutine(
                            currentBatch,
                            true
                        )
                );

            #if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log(
                    $"[TBlast Sweep] Step {step}: " +
                    $"{currentBatch.Count} cells hit."
                );
            #endif
            }


            // Even when no playable cell is hit,
            // the sweep continues to the next distance.
            if (step < lastStep)
            {
                yield return stepWait;
            }
        }

        // Wait until the final removal batch has
        // finished before starting gravity.
        if (lastRemoval != null)
        {
            yield return lastRemoval;
        }
    }

    /// <summary>
    /// Collects L-Blast's 3x3 area when an L-Blast
    /// is triggered by the T-Blast chain.
    /// </summary>
    private static void CollectLBlastTargets(
        BoardManager board,
        int centerX,
        int centerY,
        List<Cell> results)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = board.GetCell(
                    centerX + dx,
                    centerY + dy
                );

                if (cell == null ||
                    !cell.IsPlayable ||
                    cell.IsEmpty)
                {
                    continue;
                }

                results.Add(cell);
            }
        }
    }
}
