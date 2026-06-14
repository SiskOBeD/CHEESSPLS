using UnityEngine;

public class MovePlate : MonoBehaviour
{
    private GameObject reference;
    private int matrixX, matrixY;
    public bool attack = false;
    public bool isCastling = false;
    public int castlingRookFromX = -1, castlingRookToX = -1, castlingRookY = -1;

    void Start()
    {
        if (attack) GetComponent<SpriteRenderer>().color = Color.red;
    }

    public void OnMouseUp()
    {
        Game game = GameObject.FindGameObjectWithTag("GameController").GetComponent<Game>();
        Chessman piece = reference.GetComponent<Chessman>();
        int oldX = piece.GetXBoard(), oldY = piece.GetYBoard();
        int newX = matrixX, newY = matrixY;
        bool isPawn = piece.name.Contains("pawn");

        //  проверка запрещенного хода 
        if (game.IsMoveForbidden(piece, newX, newY))
        {
            piece.DestroyMovePlates();
            Debug.Log("Этот ход запрещён, так как был отменён ранее. Выберите другой ход.");
            return;
        }

        // карта двойного хода
        DoublePawnMoveCard[] allCards = FindObjectsOfType<DoublePawnMoveCard>();
        DoublePawnMoveCard doubleCard = null;
        foreach (var card in allCards)
        {
            if (card.owner == game.GetCurrentPlayer())
            {
                doubleCard = card;
                break;
            }
        }

        if (doubleCard != null)
        {
            if (doubleCard.IsWaitingForPawn())
            {
                if (isPawn)
                {
                    doubleCard.TrySelectPawn(piece);
                    piece.DestroyMovePlates();
                    return;
                }
                else
                {
                    doubleCard.Cancel();
                    piece.DestroyMovePlates();
                    return;
                }
            }
            else if (doubleCard.IsActive())
            {
                if (!doubleCard.IsMoveAllowed(piece))
                {
                    doubleCard.Cancel();
                    piece.DestroyMovePlates();
                    Debug.Log("Вы попытались сходить не той фигурой. Режим двойного хода отменён.");
                    return;
                }
            }
        }

        // Если карта мины активна и игрок кликает по обычному ходу, отменяем установку мины
        MineCard[] mineCards = FindObjectsOfType<MineCard>();
        foreach (var mc in mineCards)
        {
            if (mc.owner == game.GetCurrentPlayer() && mc.IsActive())
            {
                mc.Cancel();
                piece.DestroyMovePlates();
                Debug.Log("Установка мины отменена из-за клика на фигуру.");
                return;
            }
        }

        // просто ход
        GameObject capturedPiece = null;
        bool isEnPassantCapture = false;
        GameObject enPassantPawnToDelete = null;
        bool wasCastling = isCastling;
        int rookFromX = castlingRookFromX, rookToX = castlingRookToX, rookY = castlingRookY;

        if (isCastling)
        {
            // Рокировка: пробуем выполнить и затем проверяем мины на пути короля
            if (!TryCastlingMove(game, piece, oldX, oldY, newX, newY))
                return;

            // Проверка мин на пути короля при рокировке (если король ещё жив)
            if (piece != null && piece.gameObject != null)
            {
                game.CheckMinesForCastling(piece, oldX, newY, newX); // oldX, y=oldY (король ходит по y)
            }

            // Если после взрыва игра окончена – выходим
            if (game.IsGameOver())
            {
                piece.DestroyMovePlates();
                return;
            }
        }
        else
        {
            capturedPiece = game.GetPosition(newX, newY);

            // Взятие на проходе
            if (attack && game.GetPosition(newX, newY) == null && isPawn)
            {
                GameObject target = game.GetEnPassantTarget();
                if (target != null)
                {
                    Chessman targetPawn = target.GetComponent<Chessman>();
                    if ((piece.name == "white_pawn" && Mathf.Abs(newX - oldX) == 1 && newY == oldY + 1 && targetPawn.GetXBoard() == newX && targetPawn.GetYBoard() == oldY) ||
                        (piece.name == "black_pawn" && Mathf.Abs(newX - oldX) == 1 && newY == oldY - 1 && targetPawn.GetXBoard() == newX && targetPawn.GetYBoard() == oldY))
                    {
                        isEnPassantCapture = true;
                        enPassantPawnToDelete = target;
                    }
                }
            }

            if (!TryNormalMove(game, piece, oldX, oldY, newX, newY, isPawn))
                return;

            // Проверка мин на конечной клетке
            Debug.Log($"[MOVE] Перед проверкой мин. Ход: {piece.name} -> ({newX},{newY})");
            bool pieceDestroyed = game.CheckAndProcessMinesForMove(piece, newX, newY);
            Debug.Log($"[MOVE] Результат проверки мин: pieceDestroyed = {pieceDestroyed}");

            if (pieceDestroyed)
            {
                // Если игра закончена (погиб король) – выходим
                if (game.IsGameOver())
                {
                    piece.DestroyMovePlates();
                    return;
                }

                // Фигура уничтожена, но это не король – завершаем ход без фигуры
                // Записываем позицию в историю для ничьих
                string posKey = game.GetPositionKey();
                game.positionHistory.Add(posKey);

                if (game.IsThreefoldRepetition() || game.IsInsufficientMaterial())
                {
                    game.Draw();
                    return;
                }

                game.NextTurn();

                string cur = game.GetCurrentPlayer();
                if (!game.HasAnyLegalMove(cur))
                {
                    if (game.IsKingInCheck(cur))
                        game.Winner(cur == "white" ? "black" : "white");
                    else
                        game.Draw();
                }
                // Очищаем все плитки ходов, так как piece уже уничтожен
                foreach (var mp in GameObject.FindGameObjectsWithTag("MovePlate"))
                    Destroy(mp);
                return;
            }
        }

        if (doubleCard != null)
        {
            bool isFirstMove = doubleCard.OnMoveMade(piece, oldX, oldY, newX, newY);
            if (isFirstMove)
            {
                piece.DestroyMovePlates();
                return;
            }
        }

        bool cardUsedInThisMove = game.IsDoubleMoveInProgress();
        string enemy = (piece.GetPlayer() == "white") ? "black" : "white";
        foreach (var card in game.allUndoCards)
        {
            if (card.owner == enemy)
            {
                card.SaveLastMove(piece, oldX, oldY, newX, newY,
                                  capturedPiece, isEnPassantCapture, enPassantPawnToDelete,
                                  wasCastling, rookFromX, rookY, rookToX, rookY,
                                  piece.GetPlayer(),
                                  cardUsedInThisMove);
                break;
            }
        }

        // Очищаем запрещённые ходы после того, как ход сделан
        game.ClearForbiddenMoves();

        CheckDrawAndEndTurn(game, piece);
    }

    private bool TryCastlingMove(Game game, Chessman piece, int oldX, int oldY, int newX, int newY)
    {
        GameObject rook = game.GetPosition(castlingRookFromX, castlingRookY);
        if (rook == null) return false;
        Chessman rookPiece = rook.GetComponent<Chessman>();

        game.SetPositionEmpty(oldX, oldY);
        piece.SetXBoard(newX); piece.SetYBoard(newY);
        game.SetPosition(piece.gameObject);
        game.SetPositionEmpty(castlingRookFromX, castlingRookY);
        rookPiece.SetXBoard(castlingRookToX); rookPiece.SetYBoard(castlingRookY);
        game.SetPosition(rook);

        bool inCheck = game.IsKingInCheck(piece.GetPlayer());

        piece.SetXBoard(oldX); piece.SetYBoard(oldY);
        game.SetPosition(piece.gameObject);
        rookPiece.SetXBoard(castlingRookFromX); rookPiece.SetYBoard(castlingRookY);
        game.SetPosition(rook);
        game.SetPositionEmpty(newX, newY);
        game.SetPositionEmpty(castlingRookToX, castlingRookY);

        if (inCheck)
        {
            piece.DestroyMovePlates();
            Debug.Log("Невозможно: после рокировки король будет под шахом!");
            return false;
        }

        game.SetPositionEmpty(oldX, oldY);
        piece.SetXBoard(newX); piece.SetYBoard(newY);
        piece.SetCoords();
        game.SetPosition(piece.gameObject);
        piece.SetHasMoved(true);

        game.SetPositionEmpty(castlingRookFromX, castlingRookY);
        rookPiece.SetXBoard(castlingRookToX); rookPiece.SetYBoard(castlingRookY);
        rookPiece.SetCoords();
        game.SetPosition(rook);
        rookPiece.SetHasMoved(true);

        game.ClearEnPassant();
        return true;
    }

    private bool TryNormalMove(Game game, Chessman piece, int oldX, int oldY, int newX, int newY, bool isPawn)
    {
        bool isEnPassant = false;
        GameObject epPawn = null;

        if (attack && game.GetPosition(newX, newY) == null && isPawn)
        {
            GameObject target = game.GetEnPassantTarget();
            if (target != null)
            {
                Chessman targetPawn = target.GetComponent<Chessman>();
                if ((piece.name == "white_pawn" && Mathf.Abs(newX - oldX) == 1 && newY == oldY + 1 && targetPawn.GetXBoard() == newX && targetPawn.GetYBoard() == oldY) ||
                    (piece.name == "black_pawn" && Mathf.Abs(newX - oldX) == 1 && newY == oldY - 1 && targetPawn.GetXBoard() == newX && targetPawn.GetYBoard() == oldY))
                {
                    isEnPassant = true;
                    epPawn = target;
                }
            }
        }

        if (isEnPassant) game.SetPositionEmpty(epPawn.GetComponent<Chessman>().GetXBoard(), epPawn.GetComponent<Chessman>().GetYBoard());

        bool legal = game.IsMoveLegal(piece, newX, newY);

        if (isEnPassant) game.SetPosition(epPawn);

        if (!legal)
        {
            piece.DestroyMovePlates();
            Debug.Log("Невозможно: ваш король окажется под шахом!");
            return false;
        }

        if (attack)
        {
            GameObject cp = game.GetPosition(newX, newY);
            if (cp != null && !isEnPassant) Destroy(cp);
        }

        game.SetPositionEmpty(oldX, oldY);
        piece.SetXBoard(newX); piece.SetYBoard(newY);
        piece.SetCoords();
        game.SetPosition(piece.gameObject);
        piece.SetHasMoved(true);

        if (isEnPassant)
        {
            game.SetPositionEmpty(epPawn.GetComponent<Chessman>().GetXBoard(), epPawn.GetComponent<Chessman>().GetYBoard());
            Destroy(epPawn);
        }

        if ((piece.name == "white_pawn" && piece.GetYBoard() == 7) || (piece.name == "black_pawn" && piece.GetYBoard() == 0))
        {
            piece.PromoteToQueen();
            piece.SetHasMoved(true);
        }

        if (isPawn && Mathf.Abs(newY - oldY) == 2)
        {
            game.ClearEnPassant();
            game.SetEnPassant(piece.gameObject, newX, newY);
        }
        else game.ClearEnPassant();

        return true;
    }

    private void CheckDrawAndEndTurn(Game game, Chessman piece)
    {
        string key = game.GetPositionKey();
        game.positionHistory.Add(key);
        if (game.IsThreefoldRepetition() || game.IsInsufficientMaterial())
        {
            game.Draw();
            piece.DestroyMovePlates();
            return;
        }

        game.NextTurn();

        string cur = game.GetCurrentPlayer();
        if (!game.HasAnyLegalMove(cur))
        {
            if (game.IsKingInCheck(cur))
                game.Winner(cur == "white" ? "black" : "white");
            else
                game.Draw();
            piece.DestroyMovePlates();
            return;
        }
        piece.DestroyMovePlates();
    }

    public void SetCoords(int x, int y) { matrixX = x; matrixY = y; }
    public void SetReference(GameObject obj) { reference = obj; }
    public GameObject GetReference() => reference;
}