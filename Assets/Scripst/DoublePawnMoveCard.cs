using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class DoublePawnMoveCard : MonoBehaviour
{
    private enum State { Idle, WaitingForPawn, WaitingForFirstMove, WaitingForSecondMove }
    private State currentState = State.Idle;

    private Chessman selectedPawn;
    private Game game;
    private Button button;
    public string owner = "white";
    private bool used = false;
    public bool IsWaitingForSecondMovePublic => currentState == State.WaitingForSecondMove;
    [Header("Визуальная подсветка")]
    public GameObject highlightPrefab;
    private List<GameObject> activeHighlights = new List<GameObject>();

    void Start()
    {
        game = FindObjectOfType<Game>();
        button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(OnCardClick);
    }

    void OnCardClick()
    {
        if (game == null) return;
        if (game.IsGameOver()) return;
        if (game.GetCurrentPlayer() != owner) return;
        if (used) return; 
        if (currentState != State.Idle) return;

        foreach (var mp in GameObject.FindGameObjectsWithTag("MovePlate"))
            Destroy(mp);

        currentState = State.WaitingForPawn;
        ShowHighlightsForAvailablePawns();
    }

    private void ShowHighlightsForAvailablePawns()
    {
        ClearHighlights();
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                GameObject pieceObj = game.GetPosition(x, y);
                if (pieceObj != null && pieceObj.name.Contains("pawn"))
                {
                    Chessman pawn = pieceObj.GetComponent<Chessman>();
                    if (pawn.GetPlayer() == owner && game.HasAnyLegalMoveForPiece(pawn))
                    {
                        Vector3 pos = pawn.transform.position;
                        pos.z = -2f;
                        GameObject hl = Instantiate(highlightPrefab, pos, Quaternion.identity);
                        activeHighlights.Add(hl);
                    }
                }
            }
        }
    }

    private void ClearHighlights()
    {
        foreach (var hl in activeHighlights)
            if (hl != null) Destroy(hl);
        activeHighlights.Clear();
    }

    public bool IsMoveAllowed(Chessman pawn)
    {
        if (currentState == State.Idle) return true;
        if (currentState == State.WaitingForPawn) return false;
        if (currentState == State.WaitingForFirstMove || currentState == State.WaitingForSecondMove)
            return pawn == selectedPawn;
        return false;
    }

    public bool TrySelectPawn(Chessman pawn)
    {
        if (currentState != State.WaitingForPawn) return false;
        if (pawn.GetPlayer() != owner) return false;
        if (!pawn.name.Contains("pawn")) return false;
        if (!game.HasAnyLegalMoveForPiece(pawn))
        {
            return false;
        }
        game.SetDoubleMoveInProgress(true);
        selectedPawn = pawn;
        currentState = State.WaitingForFirstMove;
        ClearHighlights();
        selectedPawn.DestroyMovePlates();
        selectedPawn.InitiateMovePlates();
        return true;
    }

    public bool OnMoveMade(Chessman pawn, int oldX, int oldY, int newX, int newY)
    {
        if (pawn != selectedPawn) return false;

        if (currentState == State.WaitingForFirstMove)
        {
            currentState = State.WaitingForSecondMove;
            selectedPawn.DestroyMovePlates();
            selectedPawn.InitiateMovePlates();

            if (!game.HasAnyLegalMoveForPiece(selectedPawn))
            {
                currentState = State.Idle;
                selectedPawn = null;
                return false;
            }
            return true;
        }
        else if (currentState == State.WaitingForSecondMove)
        {
            currentState = State.Idle;
            selectedPawn = null;
            game.SetDoubleMoveInProgress(false);
            used = true;
            if (button != null) button.interactable = false;
            return false;
        }
        return false;
    }

    public void Cancel()
    {
        if (currentState == State.WaitingForPawn || currentState == State.WaitingForFirstMove)
        {
            game.SetDoubleMoveInProgress(false);
            currentState = State.Idle;
            selectedPawn = null;
            ClearHighlights();
        }
    }
    public void ForceReset()
    {
        if (currentState == State.WaitingForFirstMove)
        {
            currentState = State.Idle;
            selectedPawn = null;
            ClearHighlights();

            if (game != null)
                game.SetDoubleMoveInProgress(false);
        }
        else if (currentState == State.WaitingForSecondMove)
        {
            currentState = State.Idle;
            selectedPawn = null;
            ClearHighlights();

            if (game != null)
                game.SetDoubleMoveInProgress(false);

            used = true;
            if (button != null) button.interactable = false;
        }
        else if (currentState == State.WaitingForPawn)
        {
            // Отмена до выбора пешки - карта не тратится
            currentState = State.Idle;
            selectedPawn = null;
            ClearHighlights();

            if (game != null)
                game.SetDoubleMoveInProgress(false);
        }
    }

    public bool IsWaitingForPawn() => currentState == State.WaitingForPawn;
    public bool IsWaitingForFirstMove() => currentState == State.WaitingForFirstMove;
    public bool IsWaitingForSecondMove() => currentState == State.WaitingForSecondMove;
    public bool IsActive() => currentState != State.Idle;
    public Chessman GetSelectedPawn() => selectedPawn;
}