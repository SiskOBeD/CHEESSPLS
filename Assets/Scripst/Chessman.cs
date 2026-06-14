using UnityEngine;

public class Chessman : MonoBehaviour
{
    // ссылка на объект-менеджер игры
    public GameObject controller;
    public GameObject movePlate; // префаб подсветки хода

    private int xBoard = -1;
    private int yBoard = -1;
    private bool hasMoved = false;
    private string player; // "white" или "black"

    private bool isDoubleMoveActive = false;
    private DoublePawnMoveCard doubleMoveCard = null;

    // Спрайты фигур (назначаются в инспекторе)
    public Sprite black_queen, black_knight, black_bishop, black_king, black_rook, black_pawn;
    public Sprite white_queen, white_knight, white_bishop, white_king, white_rook, white_pawn;

    public void Activate()
    {
        controller = GameObject.FindGameObjectWithTag("GameController");
        SetCoords();
        // присваиваем спрайт и цвет игрока
        switch (this.name)
        {
            case "black_queen": GetComponent<SpriteRenderer>().sprite = black_queen; player = "black"; break;
            case "black_knight": GetComponent<SpriteRenderer>().sprite = black_knight; player = "black"; break;
            case "black_bishop": GetComponent<SpriteRenderer>().sprite = black_bishop; player = "black"; break;
            case "black_king": GetComponent<SpriteRenderer>().sprite = black_king; player = "black"; break;
            case "black_rook": GetComponent<SpriteRenderer>().sprite = black_rook; player = "black"; break;
            case "black_pawn": GetComponent<SpriteRenderer>().sprite = black_pawn; player = "black"; break;
            case "white_queen": GetComponent<SpriteRenderer>().sprite = white_queen; player = "white"; break;
            case "white_knight": GetComponent<SpriteRenderer>().sprite = white_knight; player = "white"; break;
            case "white_bishop": GetComponent<SpriteRenderer>().sprite = white_bishop; player = "white"; break;
            case "white_king": GetComponent<SpriteRenderer>().sprite = white_king; player = "white"; break;
            case "white_rook": GetComponent<SpriteRenderer>().sprite = white_rook; player = "white"; break;
            case "white_pawn": GetComponent<SpriteRenderer>().sprite = white_pawn; player = "white"; break;
        }
    }

    public void SetCoords()
    {
        float x = xBoard * 0.66f - 2.3f;
        float y = yBoard * 0.66f - 2.3f;
        transform.position = new Vector3(x, y, -1f);
    }

    public int GetXBoard() => xBoard;
    public int GetYBoard() => yBoard;
    public void SetXBoard(int x) => xBoard = x;
    public void SetYBoard(int y) => yBoard = y;
    public string GetPlayer() => player;
    public bool HasMoved() => hasMoved;
    public void SetHasMoved(bool moved) => hasMoved = moved;

    private void OnMouseUp()
    {
        Game game = controller.GetComponent<Game>();
        if (game.IsGameOver() || game.GetCurrentPlayer() != player) return;

        MineCard[] mineCards = FindObjectsOfType<MineCard>();
        foreach (var mc in mineCards)
        {
            if (mc.owner == game.GetCurrentPlayer() && mc.IsActive())
            {
                mc.Cancel();
                DestroyMovePlates();  
                return;
            }
        }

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
                if (this.name.Contains("pawn"))
                {
                    doubleCard.TrySelectPawn(this);
                    return;
                }
                else
                {
                    doubleCard.Cancel();
                    return;
                }
            }
            else if (doubleCard.IsWaitingForFirstMove())
            {
                if (this == doubleCard.GetSelectedPawn())
                {
                    return;
                }
                else
                {
                    doubleCard.Cancel();
                }
            }
            else if (doubleCard.IsWaitingForSecondMove())
            {
                if (this != doubleCard.GetSelectedPawn())
                {
                    return;
                }
            }
        }

        // Если нет легальных ходов – мат или пат
        if (!game.HasAnyLegalMove(player))
        {
            if (game.IsKingInCheck(player))
                game.Winner(player == "white" ? "black" : "white");
            else
                game.Draw();
            return;
        }

        DestroyMovePlates();
        InitiateMovePlates();
    }

    public void DestroyMovePlates()
    {
        foreach (var mp in GameObject.FindGameObjectsWithTag("MovePlate"))
            Destroy(mp);
    }

    public void InitiateMovePlates()
    {
        switch (this.name)
        {
            case "black_queen":
            case "white_queen":
                LineMovePlate(1, 0); LineMovePlate(0, 1); LineMovePlate(1, 1);
                LineMovePlate(-1, 0); LineMovePlate(0, -1); LineMovePlate(-1, -1);
                LineMovePlate(-1, 1); LineMovePlate(1, -1);
                break;
            case "black_knight":
            case "white_knight":
                LMovePlate();
                break;
            case "black_bishop":
            case "white_bishop":
                LineMovePlate(1, 1); LineMovePlate(1, -1);
                LineMovePlate(-1, 1); LineMovePlate(-1, -1);
                break;
            case "black_king":
            case "white_king":
                SurroundMovePlate();
                if (!hasMoved) TryCastling();
                break;
            case "black_rook":
            case "white_rook":
                LineMovePlate(1, 0); LineMovePlate(-1, 0);
                LineMovePlate(0, 1); LineMovePlate(0, -1);
                break;
            case "black_pawn": PawnMovePlate(xBoard, yBoard - 1); break;
            case "white_pawn": PawnMovePlate(xBoard, yBoard + 1); break;
        }
    }

    void LineMovePlate(int dx, int dy)
    {
        Game sc = controller.GetComponent<Game>();
        int x = xBoard + dx, y = yBoard + dy;
        while (sc.PositionOnBoard(x, y) && sc.GetPosition(x, y) == null)
        {
            MovePlateSpawn(x, y);
            x += dx; y += dy;
        }
        if (sc.PositionOnBoard(x, y) && sc.GetPosition(x, y).GetComponent<Chessman>().player != player)
            MovePlateAttackSpawn(x, y);
    }

    void LMovePlate()
    {
        int[,] offsets = { { 1, 2 }, { -1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, 1 }, { -2, -1 } };
        for (int i = 0; i < 8; i++)
            PointMovePlate(xBoard + offsets[i, 0], yBoard + offsets[i, 1]);
    }

    void SurroundMovePlate()
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    PointMovePlate(xBoard + dx, yBoard + dy);
    }

    void PointMovePlate(int x, int y)
    {
        Game sc = controller.GetComponent<Game>();
        if (!sc.PositionOnBoard(x, y)) return;
        GameObject cp = sc.GetPosition(x, y);
        if (cp == null)
            MovePlateSpawn(x, y);
        else if (cp.GetComponent<Chessman>().player != player)
            MovePlateAttackSpawn(x, y);
    }

    void PawnMovePlate(int x, int y)
    {
        Game sc = controller.GetComponent<Game>();
        int direction = (player == "white") ? 1 : -1;
        int oneStep = yBoard + direction;
        int startRow = (player == "white") ? 1 : 6;

        // одна клетка вперёд
        if (sc.PositionOnBoard(x, oneStep) && sc.GetPosition(x, oneStep) == null)
        {
            MovePlateSpawn(x, oneStep);
            // две клетки с начальной позиции
            if (yBoard == startRow)
            {
                int twoStep = yBoard + direction * 2;
                if (sc.PositionOnBoard(x, twoStep) && sc.GetPosition(x, twoStep) == null)
                    MovePlateSpawn(x, twoStep);
            }
        }
        // взятие по диагонали
        for (int dx = -1; dx <= 1; dx += 2)
        {
            int tx = xBoard + dx, ty = oneStep;
            if (sc.PositionOnBoard(tx, ty))
            {
                GameObject target = sc.GetPosition(tx, ty);
                if (target != null && target.GetComponent<Chessman>().player != player)
                    MovePlateAttackSpawn(tx, ty);
            }
        }
        // взятие на проходе
        GameObject epTarget = sc.GetEnPassantTarget();
        if (epTarget != null && ((player == "white" && yBoard == 4) || (player == "black" && yBoard == 3)))
        {
            for (int dx = -1; dx <= 1; dx += 2)
            {
                int tx = xBoard + dx;
                if (sc.PositionOnBoard(tx, yBoard) && sc.GetPosition(tx, yBoard) == epTarget)
                    MovePlateAttackSpawn(tx, yBoard + direction);
            }
        }
    }

    void TryCastling()
    {
        Game sc = controller.GetComponent<Game>();
        int y = (player == "white") ? 0 : 7;
        string opponent = (player == "white") ? "black" : "white";
        // короткая
        GameObject rookShort = sc.GetPosition(7, y);
        if (rookShort != null && rookShort.name.Contains("rook") && !rookShort.GetComponent<Chessman>().HasMoved())
        {
            if (sc.GetPosition(5, y) == null && sc.GetPosition(6, y) == null &&
                !sc.IsSquareAttacked(5, y, opponent) && !sc.IsSquareAttacked(6, y, opponent))
                MovePlateCastlingSpawn(6, y, 7, 5);
        }
        // длинная
        GameObject rookLong = sc.GetPosition(0, y);
        if (rookLong != null && rookLong.name.Contains("rook") && !rookLong.GetComponent<Chessman>().HasMoved())
        {
            if (sc.GetPosition(1, y) == null && sc.GetPosition(2, y) == null && sc.GetPosition(3, y) == null &&
                !sc.IsSquareAttacked(3, y, opponent) && !sc.IsSquareAttacked(2, y, opponent))
                MovePlateCastlingSpawn(2, y, 0, 3);
        }
    }

    void MovePlateSpawn(int mx, int my)
    {
        float x = mx * 0.66f - 2.3f;
        float y = my * 0.66f - 2.3f;
        GameObject mpObj = Instantiate(movePlate, new Vector3(x, y, -3f), Quaternion.identity);
        MovePlate mpScript = mpObj.GetComponent<MovePlate>();
        mpScript.SetReference(gameObject);
        mpScript.SetCoords(mx, my);
    }

    void MovePlateAttackSpawn(int mx, int my)
    {
        float x = mx * 0.66f - 2.3f;
        float y = my * 0.66f - 2.3f;
        GameObject mpObj = Instantiate(movePlate, new Vector3(x, y, -3f), Quaternion.identity);
        MovePlate mpScript = mpObj.GetComponent<MovePlate>();
        mpScript.attack = true;
        mpScript.SetReference(gameObject);
        mpScript.SetCoords(mx, my);
    }

    public void MovePlateCastlingSpawn(int mx, int my, int rookFromX, int rookToX)
    {
        float x = mx * 0.66f - 2.3f;
        float y = my * 0.66f - 2.3f;
        GameObject mpObj = Instantiate(movePlate, new Vector3(x, y, -3f), Quaternion.identity);
        MovePlate mpScript = mpObj.GetComponent<MovePlate>();
        mpScript.SetReference(gameObject);
        mpScript.SetCoords(mx, my);
        mpScript.isCastling = true;
        mpScript.castlingRookFromX = rookFromX;
        mpScript.castlingRookToX = rookToX;
        mpScript.castlingRookY = yBoard;
    }

    public void PromoteToQueen()
    {
        if (player == "white")
        {
            name = "white_queen";
            GetComponent<SpriteRenderer>().sprite = white_queen;
        }
        else
        {
            name = "black_queen";
            GetComponent<SpriteRenderer>().sprite = black_queen;
        }
        controller.GetComponent<Game>().SetPosition(gameObject);
        SetHasMoved(true);
    }

    public void SetDoubleMoveMode(DoublePawnMoveCard card, bool active)
    {
        doubleMoveCard = card;
        isDoubleMoveActive = active;
    }

    public bool IsInDoubleMoveMode() => isDoubleMoveActive;
    public DoublePawnMoveCard GetDoubleMoveCard() => doubleMoveCard;
    public void ClearDoubleMoveMode()
    {
        isDoubleMoveActive = false;
        doubleMoveCard = null;
    }
}