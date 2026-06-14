using UnityEngine;
using UnityEngine.UI;

public class UndoCard : MonoBehaviour
{
    private Game game;
    private Button button;
    public string owner = "white";

    private class MoveData
    {
        public Chessman piece;
        public int oldX, oldY, newX, newY;
        public GameObject capturedPiece;
        public bool wasEnPassant;
        public GameObject enPassantPawn;
        public bool wasCastling;
        public int rookOldX, rookOldY, rookNewX, rookNewY;
        public string enemyPlayer;
        public bool wasCardUsed;
    }
    private MoveData lastMove = null;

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
        if (lastMove == null)
        {
            return;
        }

        if (lastMove.wasCardUsed)
        {
            return;
        }
        UndoLastMove();
    }

    public void SaveLastMove(Chessman piece, int oldX, int oldY, int newX, int newY,
                              GameObject capturedPiece, bool wasEnPassant, GameObject enPassantPawn,
                              bool wasCastling, int rookOldX, int rookOldY, int rookNewX, int rookNewY,
                              string enemyPlayer, bool wasCardUsed)
    {
        lastMove = new MoveData
        {
            piece = piece,
            oldX = oldX,
            oldY = oldY,
            newX = newX,
            newY = newY,
            capturedPiece = capturedPiece,
            wasEnPassant = wasEnPassant,
            enPassantPawn = enPassantPawn,
            wasCastling = wasCastling,
            rookOldX = rookOldX,
            rookOldY = rookOldY,
            rookNewX = rookNewX,
            rookNewY = rookNewY,
            enemyPlayer = enemyPlayer,
            wasCardUsed = wasCardUsed
        };
    }

    private void UndoLastMove()
    {
        if (lastMove == null) return;

        // Запрещаем повторный ход на ту же клетку той же фигурой
        game.AddForbiddenMove(lastMove.piece, lastMove.newX, lastMove.newY);

        // Откат позиции
        game.SetPositionEmpty(lastMove.newX, lastMove.newY);
        lastMove.piece.SetXBoard(lastMove.oldX);
        lastMove.piece.SetYBoard(lastMove.oldY);
        lastMove.piece.SetCoords();
        game.SetPosition(lastMove.piece.gameObject);

        if (lastMove.capturedPiece != null)
            game.SetPosition(lastMove.capturedPiece);

        if (lastMove.wasEnPassant && lastMove.enPassantPawn != null)
            game.SetPosition(lastMove.enPassantPawn);

        if (lastMove.wasCastling)
        {
            GameObject rook = game.GetPosition(lastMove.rookNewX, lastMove.rookNewY);
            if (rook != null)
            {
                game.SetPositionEmpty(lastMove.rookNewX, lastMove.rookNewY);
                Chessman rookPiece = rook.GetComponent<Chessman>();
                rookPiece.SetXBoard(lastMove.rookOldX);
                rookPiece.SetYBoard(lastMove.rookOldY);
                rookPiece.SetCoords();
                game.SetPosition(rook);
            }
        }
        game.SetCurrentPlayer(lastMove.enemyPlayer);
        if (button != null) button.interactable = false;
        lastMove = null;
    }
    public bool IsActive() => false; 
}