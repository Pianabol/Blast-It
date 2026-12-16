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

        if (clickedCell == null || !clickedCell.HasItem)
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

        // Ekranda eşleşecek taş kalmayana kadar bu döngü dönecek (Zincirleme Kombo)
        while (currentMatches.Count > 0)
        {
            // 1. Taşları yok et
            yield return StartCoroutine(DestroyMatchesRoutine(currentMatches));

            // 2. Tahtadaki taşları düşür ve yeni taş üret
            yield return StartCoroutine(BoardGravity.Instance.ApplyGravityRoutine());

            // 3. Yerçekimi bittikten sonra tahtada yeni eşleşme oldu mu diye tara (Cascade)
            currentMatches = MatchDetector.Instance.FindAllMatches();
            
            if (currentMatches.Count > 0)
            {
                Debug.Log($"<color=magenta>[Cascade]</color> Zincirleme reaksiyon! {currentMatches.Count} taş daha patlıyor.");
            }
        }

        // ====================================================================
        // YENİ: DEADLOCK VE SHUFFLE KONTROLÜ
        // ====================================================================
        // Şelale duruldu. Peki oyuncunun yapabileceği bir hamle (Sahte Takas) var mı?
        while (!MatchDetector.Instance.HasAvailableMove())
        {
            // Hamle yoksa tahtayı karıştır
            yield return StartCoroutine(BoardManager.Instance.ShuffleBoardRoutine());
            
            // Karıştırdıktan sonra tesadüfen 3'lü eşleşme olmuş olabilir! Kontrol et.
            currentMatches = MatchDetector.Instance.FindAllMatches();
            
            if (currentMatches.Count > 0)
            {
                Debug.Log("<color=magenta>[Shuffle Cascade]</color> Karıştırma sonrası yeni eşleşmeler oluştu, patlatılıyor!");
                // Eğer eşleşme varsa tekrar aynı cascade döngüsüne gir
                while (currentMatches.Count > 0)
                {
                    yield return StartCoroutine(DestroyMatchesRoutine(currentMatches));
                    yield return StartCoroutine(BoardGravity.Instance.ApplyGravityRoutine());
                    currentMatches = MatchDetector.Instance.FindAllMatches();
                }
            }
            // Bu büyük While döngüsü, hamle kalana kadar veya oyun kazanılana kadar "Karıştır -> Varsa Patlat -> Hamle Kontrol Et" şeklinde döner.
        }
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

        // Gravity starts after the hammer sequence ends.
        yield return StartCoroutine(
            BoardGravity.Instance.ApplyGravityRoutine()
        );

        // Resolve cascades and deadlocks.
        List<Cell> matches =
            MatchDetector.Instance.FindAllMatches();

        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
        );

        IsAnimating = false;

        if (GameManager.Instance != null)
            GameManager.Instance.EvaluateGameEnd();
    }


#endregion
    //Bomb ile alakalı
/*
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


    private IEnumerator Explode3x3AreaRoutine(int centerX, int centerY)
    {
        BoardManager board = BoardManager.Instance;

        List<Item> itemsToDestroy = new List<Item>(9);
        List<GoalItem> goalsToCollect = new List<GoalItem>(9);

        // Find all affected cells.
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
                    itemsToDestroy.Add(cell.ExtractItem());
                }
                else if (cell.HasGoalItem)
                {
                    goalsToCollect.Add(cell.ExtractGoalItem());
                }
            }
        }

        // Play explosion VFX.
        if (VFXManager.Instance != null)
        {
            Vector3 position = board.GridToWorldPosition(
                centerX,
                centerY
            );

            position.y = 0.5f;

            VFXManager.Instance.Play(
                VFXType.BombPoof,
                position
            );

            VFXManager.Instance.Play(
                VFXType.BombSmoke,
                position
            );
        }

        const float destroyDuration = 0.2f;

        // Animate normal items.
        foreach (Item item in itemsToDestroy)
        {
            LeanTween.cancel(item.gameObject);

            LeanTween.scale(
                item.gameObject,
                Vector3.zero,
                destroyDuration
            ).setEaseInBack();
        }

        // Animate goal items.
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

        // Return items to their pool.
        foreach (Item item in itemsToDestroy)
        {
            item.transform.localScale = Vector3.one;
            ItemPool.Instance.ReturnItem(item);
        }

        // Collect goals through existing logic.
        foreach (GoalItem goal in goalsToCollect)
        {
            goal.Collect();
        }
    }

    public IEnumerator ExecuteBomb(int centerX, int centerY)
    {
        if (!CanBombTarget(centerX, centerY))
            yield break;

        // Lock the board during the entire operation.
        IsAnimating = true;
        ClearSelectionForBoardChange();

            // Get the selected cell's world position.
        Vector3 bombTargetWorldPosition =
            BoardManager.Instance.GridToWorldPosition(
                centerX,
                centerY
            );

        bombTargetWorldPosition.y = 0.5f;

        // Play the flying and shrinking Bomb2D animation
        // before destroying any board items.
        if (BombScreenFX.Instance != null)
        {
            yield return StartCoroutine(
                BombScreenFX.Instance.PlayRoutine(
                    bombTargetWorldPosition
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

        List<Item> itemsToDestroy = new List<Item>(9);
        List<GoalItem> goalsToCollect = new List<GoalItem>(9);

        // Scan the 3x3 area around the selected cell.
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = BoardManager.Instance.GetCell(
                    centerX + dx,
                    centerY + dy
                );

                // Ignore out-of-bounds, Void and Obstacle cells.
                if (cell == null || !cell.IsPlayable)
                    continue;

                if (cell.HasItem)
                {
                    itemsToDestroy.Add(cell.ExtractItem());
                }
                else if (cell.HasGoalItem)
                {
                    goalsToCollect.Add(cell.ExtractGoalItem());
                }
            }
        }

         // Play bomb explosion and smoke at the target position.
        if (VFXManager.Instance != null)
        {
            Vector3 explosionPosition =
                BoardManager.Instance.GridToWorldPosition(
                    centerX, centerY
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

        // Animate all affected objects simultaneously.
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

        // Return normal items to their pool.
        foreach (Item item in itemsToDestroy)
        {
            item.transform.localScale = Vector3.one;
            ItemPool.Instance.ReturnItem(item);
        }

        // Collect goals through the existing goal system.
        foreach (GoalItem goal in goalsToCollect)
        {
            goal.Collect();
        }

        // Fill empty cells using the existing gravity system.
        yield return StartCoroutine(
            BoardGravity.Instance.ApplyGravityRoutine()
        );

        // Resolve matches, cascades and deadlocks.
        List<Cell> matches =
            MatchDetector.Instance.FindAllMatches();

        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
        );

        // Unlock only after every board operation finishes.
        IsAnimating = false;

        if (GameManager.Instance != null)
            GameManager.Instance.EvaluateGameEnd();
    }

#endregion */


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

        // 6. Gravity.
        yield return StartCoroutine(
            BoardGravity.Instance.ApplyGravityRoutine()
        );

        // 7. Cascade and deadlock resolution.
        List<Cell> matches =
            MatchDetector.Instance.FindAllMatches();

        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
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

        // 5. Apply gravity.
        yield return StartCoroutine(
            BoardGravity.Instance.ApplyGravityRoutine()
        );

        // 6. Resolve cascades and deadlocks.
        List<Cell> matches =
            MatchDetector.Instance.FindAllMatches();

        yield return StartCoroutine(
            ProcessBoardRoutine(matches)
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

        Vector3 posA = BoardManager.Instance.GridToWorldPosition(cellA.X, cellA.Y);
        posA.y = 0.5f;
        Vector3 posB = BoardManager.Instance.GridToWorldPosition(cellB.X, cellB.Y);
        posB.y = 0.5f;

        BoardManager.Instance.SwapItemsData(cellA.X, cellA.Y, cellB.X, cellB.Y);

        LeanTween.cancel(itemA.gameObject);
        LeanTween.scale(itemA.gameObject, Vector3.one, swapDuration).setEaseInOutQuad();
        LeanTween.move(itemA.gameObject, posB, swapDuration).setEaseInOutQuad();
        
        LeanTween.cancel(itemB.gameObject);
        LeanTween.scale(itemB.gameObject, Vector3.one, swapDuration).setEaseInOutQuad();
        LeanTween.move(itemB.gameObject, posA, swapDuration).setEaseInOutQuad();

        yield return new WaitForSeconds(swapDuration);

        List<Cell> matches = MatchDetector.Instance.FindMatches(cellA, cellB);

        if (matches.Count == 0)
        {
            BoardManager.Instance.SwapItemsData(cellA.X, cellA.Y, cellB.X, cellB.Y);
            
            LeanTween.move(itemA.gameObject, posA, swapDuration).setEaseInOutQuad();
            LeanTween.move(itemB.gameObject, posB, swapDuration).setEaseInOutQuad();

            yield return new WaitForSeconds(swapDuration);
            
            IsAnimating = false;
            firstSelectedCell = null;

            // YENİ: Taşlar geri döndü ve animasyon bitti. Eğer hamle bitmişse hakemi çağır.
            if (GameManager.Instance != null) GameManager.Instance.EvaluateGameEnd();
        }
        else
        {
            // Eşleşme başarılı oldu, tam bu anda 1 hamle (Move) düşüyoruz.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.DecreaseMove();
            }
            
            // Eşleşme varsa "ProcessBoardRoutine" adındaki şelale döngüsüne giriyoruz!
            yield return StartCoroutine(ProcessBoardRoutine(matches));
            
            firstSelectedCell = null;
            IsAnimating = false;

            // YENİ: Dev şelale bitti, tahta tamamen duruldu. Hakemi çağır!
            if (GameManager.Instance != null) GameManager.Instance.EvaluateGameEnd();
        }
    }


    private List<MatchPatternResult> PrepareMatchResolution(
        List<Cell> matches)
    {
        // Detect special shapes before modifying any board data.
        List<MatchPatternResult> patterns =
            MatchPatternAnalyzer.Analyze(matches);

        if (patterns.Count == 0)
            return patterns;

        // A swap match may contain only part of a T/L shape.
        // Complete the matched cell collection without duplicates.
        HashSet<Cell> uniqueCells = new HashSet<Cell>(matches);

        foreach (MatchPatternResult pattern in patterns)
        {
            foreach (Cell cell in pattern.Cells)
            {
                if (cell != null && uniqueCells.Add(cell))
                {
                    matches.Add(cell);
                }
            }

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(
                $"[MatchPattern] Shape: {pattern.Shape} | " +
                $"Pivot: ({pattern.Pivot.X}, {pattern.Pivot.Y}) | " +
                $"Type: {pattern.ItemType} | " +
                $"Cells: {pattern.Cells.Count}"
            );
    #endif
        }

        return patterns;
    }

    private IEnumerator DestroyMatchesRoutine(List<Cell> matches)
    {
        // Centralized match pattern analysis.
        // Expands T/L matches before destruction.
        PrepareMatchResolution(matches);

        // 1. Matched items: lift and scale up.
        foreach (Cell cell in matches)
        {
            if (!cell.HasItem)
                continue;

            Item item = cell.CurrentItem;

            LeanTween.cancel(item.gameObject);

            Vector3 upPos = item.transform.position;
            upPos.y += 0.5f;

            LeanTween.move(
                item.gameObject,
                upPos,
                0.15f
            ).setEaseOutQuad();

            LeanTween.scale(
                item.gameObject,
                Vector3.one * 1.15f,
                0.15f
            ).setEaseOutQuad();
        }

        yield return new WaitForSeconds(0.15f);

        // 2. Play match VFX and shrink matched items.
        foreach (Cell cell in matches)
        {
            if (!cell.HasItem)
                continue;

            Item item = cell.CurrentItem;

            // Play a particle burst at the matched cell.
            if (VFXManager.Instance != null)
            {
                Vector3 effectPosition =
                    BoardManager.Instance.GridToWorldPosition(
                        cell.X,
                        cell.Y
                    );

                effectPosition.y = 0.5f;

                VFXManager.Instance.Play(
                    VFXType.NormalMatchBurst,
                    effectPosition
                );
            }

            LeanTween.scale(
                item.gameObject,
                Vector3.zero,
                0.2f
            ).setEaseInBack();
        }

        yield return new WaitForSeconds(0.2f);

        // 3. Collect adjacent GoalItems.
        HashSet<GoalItem> collectedGoals = new HashSet<GoalItem>();

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Cell cell in matches)
        {
            foreach (Vector2Int direction in directions)
            {
                Cell neighborCell =
                    BoardManager.Instance.GetCell(
                        cell.X + direction.x,
                        cell.Y + direction.y
                    );

                if (neighborCell != null && neighborCell.HasGoalItem)
                {
                    collectedGoals.Add(
                        neighborCell.CurrentGoalItem
                    );
                }
            }
        }

        // Remove collected goals from the board.
        foreach (GoalItem goal in collectedGoals)
        {
            Cell cell = BoardManager.Instance.GetCell(
                goal.X,
                goal.Y
            );

            if (cell != null)
                cell.ExtractGoalItem();

            goal.Collect();
        }

        // 4. Return matched items to the Item Pool.
        foreach (Cell cell in matches)
        {
            Item itemToDestroy = cell.ExtractItem();

            if (itemToDestroy == null)
                continue;

            itemToDestroy.transform.localScale = Vector3.one;

            ItemPool.Instance.ReturnItem(itemToDestroy);
        }
    }

}