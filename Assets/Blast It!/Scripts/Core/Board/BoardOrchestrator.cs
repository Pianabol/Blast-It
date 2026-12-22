using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardOrchestrator : MonoBehaviour
{
    public static BoardOrchestrator Instance { get; private set; }

    [Header("Swap Settings")]
    [SerializeField] private float swapDuration = 0.3f;
    [SerializeField] private float selectionLiftHeight = 1.0f;

    private Cell firstSelectedCell;

    [Header("Special Item Spawn Tuning")]
    [SerializeField] private SpecialSpawnTuning specialSpawnTuning =
        new SpecialSpawnTuning();
    
    // GameManager'ın durumu okuyabilmesi için public property yaptık
    public bool IsAnimating { get; private set; } 

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    
    public void OnCellClicked(int x, int y)
    {
        if (GameManager.Instance != null &&
            !GameManager.Instance.CanPlay())
            return;

        if (IsAnimating)
            return;

        Cell clickedCell =
            BoardManager.Instance.GetCell(x, y);

        
        if (clickedCell == null || !clickedCell.IsPlayable)
            return;

        // SPECIAL ITEM ACTIVATION
        // Prioritize special items before normal item selection.
        if (clickedCell.HasSpecialItem)
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.CurrentMoves > 0)
            {
                StartCoroutine(
                    ExecuteSpecialItemRoutine(clickedCell)
                );
            }

            return;
        }

        // Normal item selection.
        if (!clickedCell.HasItem)
            return;


        // SQUARE BLAST
        // Prioritize square activation over normal selection.
        if (SquarePatternDetector.IsPartOfSquare(clickedCell))
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.CurrentMoves > 0)
            {
                StartCoroutine(
                    ExecuteSquareBlastRoutine(x, y)
                );
            }

            return;
        }

        // NORMAL ITEM SELECTION / SWAP
        if (firstSelectedCell == null)
        {
            firstSelectedCell = clickedCell;
            SelectVisuals(firstSelectedCell);
        }
        else
        {
            if (firstSelectedCell == clickedCell)
            {
                DeselectVisuals(firstSelectedCell);
                firstSelectedCell = null;
                return;
            }

            int dx = Mathf.Abs(firstSelectedCell.X - x);
            int dy = Mathf.Abs(firstSelectedCell.Y - y);

            if ((dx == 1 && dy == 0) ||
                (dx == 0 && dy == 1))
            {
                StartCoroutine(
                    SwapRoutine(firstSelectedCell, clickedCell)
                );
            }
            else
            {
                DeselectVisuals(firstSelectedCell);

                firstSelectedCell = clickedCell;
                SelectVisuals(firstSelectedCell);
            }
        }
    }


    private void SelectVisuals(Cell cell)
    {
        GameObject itemObj = cell.CurrentItem.gameObject;
        LeanTween.cancel(itemObj);

        Vector3 targetPos = BoardManager.Instance.GridToWorldPosition(cell.X, cell.Y);
        targetPos.y = selectionLiftHeight;

        LeanTween.move(itemObj, targetPos, 0.15f).setEaseOutQuad();
        LeanTween.scale(itemObj, Vector3.one * 1.15f, 0.15f).setEaseOutQuad();
    }

    private void DeselectVisuals(Cell cell)
    {
        GameObject itemObj = cell.CurrentItem.gameObject;
        LeanTween.cancel(itemObj);

        Vector3 targetPos = BoardManager.Instance.GridToWorldPosition(cell.X, cell.Y);
        targetPos.y = 0.5f;

        LeanTween.move(itemObj, targetPos, 0.15f).setEaseInQuad();
        LeanTween.scale(itemObj, Vector3.one, 0.15f).setEaseInQuad();
    }

    /// <summary>
    /// Patlatma, Yerçekimi ve Zincirleme Reaksiyon (Cascade) döngüsünü yönetir.
    /// </summary>
  
    private IEnumerator ProcessBoardRoutine(List<Cell> matchesToResolve)
    {
        List<Cell> currentMatches = matchesToResolve;

        // ==========================================
        // MATCH & CASCADE RESOLUTION
        // ==========================================

        while (currentMatches.Count > 0)
        {
            // Resolve matches and create SpecialItems
            // when a valid T/L/Cross pattern exists.
            yield return StartCoroutine(
                BoardMatchResolver.ResolveRoutine(currentMatches, specialSpawnTuning)
            );

            // Apply gravity and refill empty cells.
            yield return StartCoroutine(
                BoardGravity.Instance.ApplyGravityRoutine()
            );

            // Check for new matches after gravity.
            currentMatches =
                MatchDetector.Instance.FindAllMatches();

            if (currentMatches.Count > 0)
            {
                Debug.Log(
                    $"<color=magenta>[Cascade]</color> " +
                    $"{currentMatches.Count} more items matched."
                );
            }
        }

        // ==========================================
        // DEADLOCK & SHUFFLE RESOLUTION
        // ==========================================

        while (!MatchDetector.Instance.HasAvailableMove())
        {
            // Shuffle normal items using the existing system.
            yield return StartCoroutine(
                BoardManager.Instance.ShuffleBoardRoutine()
            );

            // Shuffling may create new matches.
            currentMatches =
                MatchDetector.Instance.FindAllMatches();

            if (currentMatches.Count > 0)
            {
                Debug.Log(
                    "<color=magenta>[Shuffle Cascade]</color> " +
                    "New matches detected after shuffle."
                );

                while (currentMatches.Count > 0)
                {
                    // Shuffle cascades can also create SpecialItems.
                    // No preferred cell: use the pattern pivot.
                    yield return StartCoroutine(
                        BoardMatchResolver.ResolveRoutine(currentMatches, specialSpawnTuning)
                    );

                    yield return StartCoroutine(
                        BoardGravity.Instance.ApplyGravityRoutine()
                    );

                    currentMatches =
                        MatchDetector.Instance.FindAllMatches();
                }
            }
        }
    }

    private IEnumerator ResolveBoardAfterRemovalRoutine()
    {
        // Fill empty cells after item removal.
        yield return StartCoroutine(
            BoardGravity.Instance.ApplyGravityRoutine()
        );

        // Find matches created by gravity.
        List<Cell> matches =
            MatchDetector.Instance.FindAllMatches();

        // Resolve cascades and deadlocks.
        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
        );
    }

#region PowerUps
    // shuffle sistemi

#region Shuffle PowerUp
    public IEnumerator ExecuteShuffle()
    {
        if (IsAnimating)
            yield break;

        // Lock the board during the entire operation.
        IsAnimating = true;

        // Clear any previously selected tile.
        ClearSelectionForBoardChange();

        // Shuffle existing items.
        yield return StartCoroutine(
            BoardManager.Instance.ShuffleBoardRoutine()
        );

        // Resolve matches, gravity, cascades and deadlocks.
        List<Cell> matches = MatchDetector.Instance.FindAllMatches();

        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
        );

        // Unlock only after everything is finished.
        IsAnimating = false;

        if (GameManager.Instance != null)
            GameManager.Instance.EvaluateGameEnd();
    }

    private void ClearSelectionForBoardChange()
    {
        if (firstSelectedCell == null)
            return;

        if (firstSelectedCell.HasItem)
        {
            Item item = firstSelectedCell.CurrentItem;

            LeanTween.cancel(item.gameObject);

            item.transform.localScale = Vector3.one;

            Vector3 position = BoardManager.Instance
                .GridToWorldPosition(
                    firstSelectedCell.X,
                    firstSelectedCell.Y
                );

            position.y = 0.5f;
            item.transform.position = position;
        }

        firstSelectedCell = null;
    }

    //Hammer power up

    public void CancelCurrentSelection()
    {
        if (IsAnimating) return;

        ClearSelectionForBoardChange();
    }


    public void PrepareForLevelReload()
    {
        // Stop active Swap, Match, Cascade and
        // SpecialItem activation coroutines.
        StopAllCoroutines();

        // Clear the selected cell and restore
        // its normal visual state.
        ClearSelectionForBoardChange();

        // Reset the board operation lock.
        IsAnimating = false;

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            "[BoardOrchestrator] Board operations stopped for level reload."
        );
    #endif
    }


#endregion

#region Hammer PowerUp
    public bool CanHammerTarget(int x, int y)
    {
        if (IsAnimating || BoardManager.Instance == null)
            return false;

        Cell cell = BoardManager.Instance.GetCell(x, y);

        return cell != null &&
            cell.IsPlayable &&
            (cell.HasItem || cell.HasGoalItem);
    }

    
    
    public IEnumerator ExecuteHammer(int x, int y)
    {
        if (!CanHammerTarget(x, y))
            yield break;

        // Lock the board throughout the hammer sequence.
        IsAnimating = true;
        ClearSelectionForBoardChange();

        Cell targetCell = BoardManager.Instance.GetCell(x, y);

        Item targetItem = targetCell.CurrentItem;
        GoalItem targetGoal = targetCell.CurrentGoalItem;

        Transform targetTransform = targetItem != null
            ? targetItem.transform
            : targetGoal.transform;

        GameObject targetObject = targetTransform.gameObject;

        LeanTween.cancel(targetObject);

        Vector3 originalScale = targetTransform.localScale;

        Vector3 impactWorldPosition =
            BoardManager.Instance.GridToWorldPosition(x, y);

        impactWorldPosition.y = 0.5f;

        const int totalHits = 3;
        const float shrinkDuration = 0.12f;

        int completedHits = 0;

        // Called by HammerScreenFX at each visual impact.
        void HandleImpact(int hitNumber)
        {
            if (hitNumber != completedHits + 1 ||
                hitNumber > totalHits)
                return;

            completedHits = hitNumber;

            // Spawn the impact particle effect.
            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.Play(
                    VFXType.HammerHit,
                    impactWorldPosition
                );
            }

            // Scale: 100% -> 67% -> 33% -> 0%.
            float scaleMultiplier =
                (totalHits - hitNumber) / (float)totalHits;

            LeanTween.cancel(targetObject);

            LeanTween.scale(
                targetObject,
                originalScale * scaleMultiplier,
                shrinkDuration
            ).setEaseInBack();
        }

        // Animate the 2D hammer and receive its impacts.
        if (HammerScreenFX.Instance != null)
        {
            yield return StartCoroutine(
                HammerScreenFX.Instance.PlayRoutine(
                    impactWorldPosition,
                    HandleImpact
                )
            );
        }
        else
        {
            Debug.LogWarning(
                "[Hammer] HammerScreenFX missing. Using fallback."
            );
        }

        // Fallback if the screen effect was unavailable
        // or could not complete all three impacts.
        for (int hit = completedHits + 1; hit <= totalHits; hit++)
        {
            HandleImpact(hit);
            yield return new WaitForSeconds(0.2f);
        }

        // Remove the target only after all three impacts.
        if (targetItem != null)
        {
            targetCell.ExtractItem();

            targetTransform.localScale = originalScale;
            ItemPool.Instance.ReturnItem(targetItem);
        }
        else if (targetGoal != null)
        {
            targetCell.ExtractGoalItem();

            targetTransform.localScale = originalScale;
            targetGoal.Collect();
        }

        // Resolve gravity, cascades and deadlocks.
        yield return StartCoroutine(
            ResolveBoardAfterRemovalRoutine()
        );

        IsAnimating = false;

        if (GameManager.Instance != null)
            GameManager.Instance.EvaluateGameEnd();
    }


#endregion
    //Bomb ile alakalı
#region Bomb PowerUp

    public bool CanBombTarget(int x, int y)
    {
        if (IsAnimating || BoardManager.Instance == null)
            return false;

        Cell cell = BoardManager.Instance.GetCell(x, y);

        return cell != null &&
               cell.IsPlayable &&
               (cell.HasItem || cell.HasGoalItem);
    }

    /// <summary>
    /// Shared 3x3 explosion logic.
    /// Used by Bomb PowerUp and future Square Blast.
    /// Does not handle board locking, gravity or cascades.
    /// </summary>
    private IEnumerator Explode3x3AreaRoutine(
        int centerX,
        int centerY)
    {
        BoardManager board = BoardManager.Instance;

        List<Item> itemsToDestroy = new List<Item>(9);
        List<GoalItem> goalsToCollect = new List<GoalItem>(9);

        // 1. Collect affected objects within the 3x3 area.
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = board.GetCell(
                    centerX + dx,
                    centerY + dy
                );

                if (cell == null || !cell.IsPlayable)
                    continue;

                if (cell.HasItem)
                {
                    itemsToDestroy.Add(
                        cell.ExtractItem()
                    );
                }
                else if (cell.HasGoalItem)
                {
                    goalsToCollect.Add(
                        cell.ExtractGoalItem()
                    );
                }
            }
        }

        // 2. Play explosion VFX.
        if (VFXManager.Instance != null)
        {
            Vector3 explosionPosition =
                board.GridToWorldPosition(
                    centerX,
                    centerY
                );

            explosionPosition.y = 0.5f;

            VFXManager.Instance.Play(
                VFXType.BombPoof,
                explosionPosition
            );

            VFXManager.Instance.Play(
                VFXType.BombSmoke,
                explosionPosition
            );
        }

        // 3. Animate affected objects.
        const float destroyDuration = 0.2f;

        foreach (Item item in itemsToDestroy)
        {
            LeanTween.cancel(item.gameObject);

            LeanTween.scale(
                item.gameObject,
                Vector3.zero,
                destroyDuration
            ).setEaseInBack();
        }

        foreach (GoalItem goal in goalsToCollect)
        {
            LeanTween.cancel(goal.gameObject);

            LeanTween.scale(
                goal.gameObject,
                Vector3.zero,
                destroyDuration
            ).setEaseInBack();
        }

        yield return new WaitForSeconds(destroyDuration);

        // 4. Return normal items to their pool.
        foreach (Item item in itemsToDestroy)
        {
            item.transform.localScale = Vector3.one;

            ItemPool.Instance.ReturnItem(item);
        }

        // 5. Collect GoalItems using existing goal logic.
        foreach (GoalItem goal in goalsToCollect)
        {
            goal.Collect();
        }
    }

    private IEnumerator ExecuteSpecialItemRoutine(Cell origin)
    {
        GameManager gameManager = GameManager.Instance;
        SpecialItemManager specialManager =
            SpecialItemManager.Instance;

        if (IsAnimating ||
            origin == null ||
            !origin.HasSpecialItem ||
            gameManager == null ||
            !gameManager.CanPlay() ||
            gameManager.CurrentMoves <= 0 ||
            specialManager == null ||
            SpecialItemPool.Instance == null)
        {
            yield break;
        }

        IsAnimating = true;
        ClearSelectionForBoardChange();

        // Collect affected cells, including chain reactions.
        HashSet<Cell> affectedCells = new HashSet<Cell>();
        HashSet<Cell> activatedSpecials = new HashSet<Cell>();
        Queue<Cell> pendingSpecials = new Queue<Cell>();

        pendingSpecials.Enqueue(origin);

        while (pendingSpecials.Count > 0)
        {
            Cell specialCell = pendingSpecials.Dequeue();

            if (!specialCell.HasSpecialItem ||
                !activatedSpecials.Add(specialCell))
            {
                continue;
            }

            HashSet<Cell> localTargets = new HashSet<Cell>();

            if (!specialManager.TryCollectTargets(
                    specialCell,
                    localTargets))
            {
                continue;
            }

            affectedCells.Add(specialCell);

            foreach (Cell target in localTargets)
            {
                affectedCells.Add(target);

                // Activate any other SpecialItems hit
                // by this explosion.
                if (target.HasSpecialItem &&
                    !activatedSpecials.Contains(target))
                {
                    pendingSpecials.Enqueue(target);
                }
            }
        }

        if (affectedCells.Count == 0)
        {
            IsAnimating = false;
            yield break;
        }

        // Spend exactly one move for the activation.
        gameManager.DecreaseMove();

        List<Item> normalItems = new List<Item>();
        List<GoalItem> goalItems = new List<GoalItem>();
        List<SpecialItem> specialItems =
            new List<SpecialItem>();

        const float destroyDuration = 0.2f;

        // Remove affected objects from the board
        // and play their destruction animations.
        foreach (Cell cell in affectedCells)
        {
            Vector3 effectPosition =
                BoardManager.Instance.GridToWorldPosition(
                    cell.X,
                    cell.Y
                );

            effectPosition.y = 0.5f;

            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.Play(
                    VFXType.NormalMatchBurst,
                    effectPosition
                );
            }

            if (cell.HasItem)
            {
                Item item = cell.ExtractItem();
                normalItems.Add(item);

                LeanTween.cancel(item.gameObject);

                LeanTween.scale(
                    item.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }
            else if (cell.HasGoalItem)
            {
                GoalItem goal = cell.ExtractGoalItem();
                goalItems.Add(goal);

                LeanTween.cancel(goal.gameObject);

                LeanTween.scale(
                    goal.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }
            else if (cell.HasSpecialItem)
            {
                SpecialItem special =
                    cell.ExtractSpecialItem();

                specialItems.Add(special);

                LeanTween.cancel(special.gameObject);

                LeanTween.scale(
                    special.gameObject,
                    Vector3.zero,
                    destroyDuration
                ).setEaseInBack();
            }
        }

        yield return new WaitForSeconds(destroyDuration);

        // Return normal items to their pool.
        foreach (Item item in normalItems)
        {
            item.transform.localScale = Vector3.one;
            ItemPool.Instance.ReturnItem(item);
        }

        // Collect goals through the existing goal system.
        foreach (GoalItem goal in goalItems)
        {
            goal.transform.localScale = Vector3.one;
            goal.Collect();
        }

        // Return activated SpecialItems to their pool.
        foreach (SpecialItem special in specialItems)
        {
            SpecialItemPool.Instance.ReturnItem(special);
        }

        // Apply gravity and resolve cascades/deadlocks.
        yield return StartCoroutine(
            ResolveBoardAfterRemovalRoutine()
        );

        IsAnimating = false;

        gameManager.EvaluateGameEnd();
    }

    private IEnumerator ExecuteSquareBlastRoutine(
        int centerX,
        int centerY)
    {
        if (IsAnimating ||
            BoardManager.Instance == null ||
            GameManager.Instance == null ||
            !GameManager.Instance.CanPlay() ||
            GameManager.Instance.CurrentMoves <= 0)
        {
            yield break;
        }

        Cell centerCell =
            BoardManager.Instance.GetCell(centerX, centerY);

        // Validate the square again before activation.
        if (!SquarePatternDetector.IsPartOfSquare(centerCell))
            yield break;

        // 1. Lock the board immediately.
        IsAnimating = true;

        ClearSelectionForBoardChange();

        // 2. Spend exactly one Move.
        // Do NOT touch PowerUpManager inventory.
        GameManager.Instance.DecreaseMove();

        Debug.Log(
            $"<color=cyan>[Square Blast]</color> " +
            $"Activated at ({centerX}, {centerY})"
        );

        // 3. Calculate target position.
        Vector3 targetWorldPosition =
            BoardManager.Instance.GridToWorldPosition(
                centerX,
                centerY
            );

        targetWorldPosition.y = 0.5f;

        // 4. Fly Bomb2D from the top of the screen.
        if (BombScreenFX.Instance != null)
        {
            yield return StartCoroutine(
                BombScreenFX.Instance.PlayRoutine(
                    targetWorldPosition,
                    true
                )
            );
        }
        else
        {
            Debug.LogWarning(
                "[Square Blast] BombScreenFX unavailable. " +
                "Explosion will continue without screen animation."
            );
        }

        // 5. Execute the shared 3x3 explosion.
        yield return StartCoroutine(
            Explode3x3AreaRoutine(
                centerX,
                centerY
            )
        );

        // 6. Resolve gravity, cascades and deadlocks.
        yield return StartCoroutine(
            ResolveBoardAfterRemovalRoutine()
        );

        // 8. Unlock board.
        IsAnimating = false;

        // 9. Check Win / Lose.
        GameManager.Instance.EvaluateGameEnd();
    }


    /// <summary>
    /// Bomb PowerUp execution.
    /// Plays screen animation, explodes the area,
    /// applies gravity and resolves cascades.
    /// </summary>
    public IEnumerator ExecuteBomb(int centerX, int centerY)
    {
        if (!CanBombTarget(centerX, centerY))
            yield break;

        // 1. Lock the board.
        IsAnimating = true;
        ClearSelectionForBoardChange();

        // 2. Calculate the target world position.
        Vector3 targetWorldPosition =
            BoardManager.Instance.GridToWorldPosition(
                centerX,
                centerY
            );

        targetWorldPosition.y = 0.5f;

        // 3. Play BombScreenFX before the explosion.
        if (BombScreenFX.Instance != null)
        {
            yield return StartCoroutine(
                BombScreenFX.Instance.PlayRoutine(
                    targetWorldPosition
                )
            );
        }
        else
        {
            Debug.LogWarning(
                "[Bomb] BombScreenFX missing. " +
                "Executing explosion without screen animation."
            );
        }

        // 4. Execute shared 3x3 explosion logic.
        yield return StartCoroutine(
            Explode3x3AreaRoutine(
                centerX,
                centerY
            )
        );

        // 5. Resolve gravity, cascades and deadlocks.
        yield return StartCoroutine(
            ResolveBoardAfterRemovalRoutine()
        );

        // 7. Unlock the board.
        IsAnimating = false;

        // 8. Evaluate win / lose conditions.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.EvaluateGameEnd();
        }
    }

#endregion

#endregion

    
    private IEnumerator SwapRoutine(Cell cellA, Cell cellB)
    {
        IsAnimating = true;

        Item itemA = cellA.CurrentItem;
        Item itemB = cellB.CurrentItem;

        Vector3 posA =
            BoardManager.Instance.GridToWorldPosition(
                cellA.X, cellA.Y
            );
        posA.y = 0.5f;

        Vector3 posB =
            BoardManager.Instance.GridToWorldPosition(
                cellB.X, cellB.Y
            );
        posB.y = 0.5f;

        // Swap logical item data.
        BoardManager.Instance.SwapItemsData(
            cellA.X, cellA.Y,
            cellB.X, cellB.Y
        );

        // Animate the swap.
        LeanTween.cancel(itemA.gameObject);
        LeanTween.scale(
            itemA.gameObject,
            Vector3.one,
            swapDuration
        ).setEaseInOutQuad();

        LeanTween.move(
            itemA.gameObject,
            posB,
            swapDuration
        ).setEaseInOutQuad();

        LeanTween.cancel(itemB.gameObject);
        LeanTween.scale(
            itemB.gameObject,
            Vector3.one,
            swapDuration
        ).setEaseInOutQuad();

        LeanTween.move(
            itemB.gameObject,
            posA,
            swapDuration
        ).setEaseInOutQuad();

        yield return new WaitForSeconds(swapDuration);

        List<Cell> matches =
            MatchDetector.Instance.FindMatches(
                cellA,
                cellB
            );

        // ==========================================
        // INVALID SWAP
        // ==========================================

        if (matches.Count == 0)
        {
            // Restore original logical positions.
            BoardManager.Instance.SwapItemsData(
                cellA.X, cellA.Y,
                cellB.X, cellB.Y
            );

            // Animate both items back.
            LeanTween.move(
                itemA.gameObject,
                posA,
                swapDuration
            ).setEaseInOutQuad();

            LeanTween.move(
                itemB.gameObject,
                posB,
                swapDuration
            ).setEaseInOutQuad();

            yield return new WaitForSeconds(swapDuration);

            firstSelectedCell = null;
            IsAnimating = false;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.EvaluateGameEnd();
            }

            yield break;
        }

        // ==========================================
        // VALID SWAP
        // ==========================================

        // Consume exactly one move.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.DecreaseMove();
        }

        // Resolve matches and possible SpecialItem spawns.
        // Prefer the player's swap destination (cellB).
        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
        );

        firstSelectedCell = null;
        IsAnimating = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.EvaluateGameEnd();
        }
    }



    #if UNITY_EDITOR

    [ContextMenu("Debug/Spawn TBlast")]
    private void DebugSpawnTBlast()
    {
        DebugSpawnSpecial(SpecialItemType.TBlast);
    }

    [ContextMenu("Debug/Spawn LBlast")]
    private void DebugSpawnLBlast()
    {
        DebugSpawnSpecial(SpecialItemType.LBlast);
    }

    private void DebugSpawnSpecial(SpecialItemType type)
    {
        if (!Application.isPlaying || IsAnimating)
            return;

        BoardManager board = BoardManager.Instance;
        SpecialItemPool pool = SpecialItemPool.Instance;

        if (board == null ||
            pool == null ||
            ItemPool.Instance == null)
        {
            Debug.LogError(
                "[Special Debug] Required manager is missing."
            );
            return;
        }

        ClearSelectionForBoardChange();

        for (int y = 0; y < board.Height; y++)
        {
            for (int x = 0; x < board.Width; x++)
            {
                Cell cell = board.GetCell(x, y);

                if (cell == null ||
                    !cell.IsPlayable ||
                    !cell.HasItem)
                {
                    continue;
                }

                SpecialItem special = pool.GetItem(type);

                if (special == null)
                    return;

                Item normalItem = cell.ExtractItem();
                ItemPool.Instance.ReturnItem(normalItem);

                cell.SetSpecialItem(special);

                if (!cell.HasSpecialItem)
                {
                    pool.ReturnItem(special);
                    return;
                }

                special.UpdateCoordinates(x, y);

                Vector3 position =
                    board.GridToWorldPosition(x, y);

                position.y = 0.5f;

                special.MoveTo(position, 0f);

                Debug.Log(
                    $"[Special Debug] Spawned {type} at ({x}, {y})"
                );

                return;
            }
        }

        Debug.LogWarning(
            "[Special Debug] No suitable cell found."
        );
    }

    #endif
}