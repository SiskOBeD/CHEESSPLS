using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Game : MonoBehaviour
{
    public GameObject chesspiece;
    private GameObject[,] positions = new GameObject[8, 8];
    private GameObject[] playerBlack = new GameObject[16];
    private GameObject[] playerWhite = new GameObject[16];
    [System.Serializable]
    public class MineData
    {
        public int x;
        public int y;
        public int turnsLeft;

        public MineData(int x, int y, int turns)
        {
            this.x = x;
            this.y = y;
            this.turnsLeft = turns;
        }
    }
    public List<MineData> mines = new List<MineData>();
    private GameObject enPassantTarget = null;
    private int enPassantX = -1, enPassantY = -1;
    public List<string> positionHistory = new List<string>();

    private string currentPlayer = "white";
    private bool gameOver = false;

    public List<UndoCard> allUndoCards = new List<UndoCard>();

    public bool isDoubleMoveInProgress = false; // флаг активного двойного хода

    // Методы для управления флагом
    public void SetDoubleMoveInProgress(bool inProgress) { isDoubleMoveInProgress = inProgress; }
    public bool IsDoubleMoveInProgress() => isDoubleMoveInProgress;
    public GameObject whiteCardsPanel;
    public GameObject blackCardsPanel;

    // Хранилище запрещённых ходов (фигура клетка)
    public HashSet<string> forbiddenMoves = new HashSet<string>();

    public GameObject GetEnPassantTarget() => enPassantTarget;
    public int GetEnPassantX() => enPassantX;
    public int GetEnPassantY() => enPassantY;
    public void SetEnPassant(GameObject target, int x, int y) { enPassantTarget = target; enPassantX = x; enPassantY = y; }
    public void ClearEnPassant() { enPassantTarget = null; enPassantX = enPassantY = -1; }

    void Start()
    {
        positionHistory.Clear();

        playerWhite = new GameObject[]
        {
            Create("white_rook",0,0), Create("white_knight",1,0), Create("white_bishop",2,0),
            Create("white_queen",3,0), Create("white_king",4,0), Create("white_bishop",5,0),
            Create("white_knight",6,0), Create("white_rook",7,0), Create("white_pawn",0,1),
            Create("white_pawn",1,1),Create("white_pawn",2,1),Create("white_pawn",3,1),
            Create("white_pawn",4,1),Create("white_pawn",5,1),Create("white_pawn",6,1),
            Create("white_pawn",7,1)
        };
        playerBlack = new GameObject[]
        {
            Create("black_rook",0,7), Create("black_knight",1,7), Create("black_bishop",2,7),
            Create("black_queen",3,7), Create("black_king",4,7), Create("black_bishop",5,7),
            Create("black_knight",6,7), Create("black_rook",7,7), Create("black_pawn",0,6),
            Create("black_pawn",1,6),Create("black_pawn",2,6),Create("black_pawn",3,6),
            Create("black_pawn",4,6),Create("black_pawn",5,6),Create("black_pawn",6,6),
            Create("black_pawn",7,6)
        };
        for (int i = 0; i < playerBlack.Length; i++)
        {
            SetPosition(playerBlack[i]);
            SetPosition(playerWhite[i]);
        }

        allUndoCards.Clear();
        allUndoCards.AddRange(FindObjectsOfType<UndoCard>(true));
        UpdateCardsVisibility();
    }

    public GameObject Create(string name, int x, int y)
    {
        GameObject obj = Instantiate(chesspiece, Vector3.zero, Quaternion.identity);
        Chessman cm = obj.GetComponent<Chessman>();
        cm.name = name; cm.SetXBoard(x); cm.SetYBoard(y); cm.Activate();
        return obj;
    }

    public void SetPosition(GameObject obj) => positions[obj.GetComponent<Chessman>().GetXBoard(), obj.GetComponent<Chessman>().GetYBoard()] = obj;
    public void SetPositionEmpty(int x, int y) => positions[x, y] = null;
    public GameObject GetPosition(int x, int y) => (x >= 0 && x < 8 && y >= 0 && y < 8) ? positions[x, y] : null;
    public bool PositionOnBoard(int x, int y) => x >= 0 && y >= 0 && x < 8 && y < 8;
    public string GetCurrentPlayer() => currentPlayer;
    public bool IsGameOver() => gameOver;

    public void NextTurn()
    {
        // Уменьшаем время жизни мин
        DecrementMines();

        currentPlayer = currentPlayer == "white" ? "black" : "white";
        UpdateCardsVisibility();

        if (!HasAnyLegalMove(currentPlayer) && IsKingInCheck(currentPlayer))
            Winner(currentPlayer == "white" ? "black" : "white");
    }

    void Update()
    {
        if (gameOver && Input.GetMouseButtonDown(0))
        {
            gameOver = false;
            SceneManager.LoadScene("Game");
        }
    }

    public void Winner(string playerWinner)
    {
        gameOver = true;
        var text = GameObject.FindGameObjectWithTag("WinnerText").GetComponent<TMP_Text>();
        text.enabled = true;
        text.text = playerWinner + " is the winner";
        GameObject.FindGameObjectWithTag("RestartText").GetComponent<TMP_Text>().enabled = true;
    }

    public void Draw()
    {
        gameOver = true;
        var text = GameObject.FindGameObjectWithTag("WinnerText").GetComponent<TMP_Text>();
        text.enabled = true;
        text.text = "Draw!";
        GameObject.FindGameObjectWithTag("RestartText").GetComponent<TMP_Text>().enabled = true;
    }

    public (int, int) FindKingPosition(string player)
    {
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
            {
                GameObject p = GetPosition(i, j);
                if (p != null && p.GetComponent<Chessman>().name == (player == "white" ? "white_king" : "black_king"))
                    return (i, j);
            }
        return (-1, -1);
    }

    public bool IsKingInCheck(string player)
    {
        (int kx, int ky) = FindKingPosition(player);
        if (kx == -1) return false;
        string opponent = player == "white" ? "black" : "white";
        return IsSquareAttacked(kx, ky, opponent);
    }

    public bool IsSquareAttacked(int x, int y, string attacker)
    {
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
            {
                GameObject p = GetPosition(i, j);
                if (p != null && p.activeSelf && p.GetComponent<Chessman>().GetPlayer() == attacker)
                    if (CanPieceMoveToSquare(p.GetComponent<Chessman>(), x, y))
                        return true;
            }
        return false;
    }

    private bool CanPieceMoveToSquare(Chessman piece, int tx, int ty)
    {
        int sx = piece.GetXBoard(), sy = piece.GetYBoard();
        string name = piece.name, player = piece.GetPlayer();

        // Король
        if (name.Contains("king"))
        {
            int dx = Mathf.Abs(tx - sx), dy = Mathf.Abs(ty - sy);
            if (dx > 1 || dy > 1) return false;
            if (dx == 0 && dy == 0) return false;
            GameObject target = GetPosition(tx, ty);
            return target == null || target.GetComponent<Chessman>().GetPlayer() != player;
        }

        // Ферзь, ладья, слон
        if (name.Contains("queen") || name.Contains("rook") || name.Contains("bishop"))
        {
            int dx = tx - sx, dy = ty - sy;
            if (name.Contains("rook") && dx != 0 && dy != 0) return false;
            if (name.Contains("bishop") && Mathf.Abs(dx) != Mathf.Abs(dy)) return false;
            if (name.Contains("queen") && !(dx == 0 || dy == 0 || Mathf.Abs(dx) == Mathf.Abs(dy))) return false;
            int stepX = (dx == 0) ? 0 : (dx > 0 ? 1 : -1);
            int stepY = (dy == 0) ? 0 : (dy > 0 ? 1 : -1);
            int x = sx + stepX, y = sy + stepY;
            while (x != tx || y != ty)
            {
                if (GetPosition(x, y) != null) return false;
                x += stepX; y += stepY;
            }
            GameObject target = GetPosition(tx, ty);
            return target == null || target.GetComponent<Chessman>().GetPlayer() != player;
        }

        // Конь
        if (name.Contains("knight"))
        {
            int dx = Mathf.Abs(tx - sx), dy = Mathf.Abs(ty - sy);
            if ((dx == 2 && dy == 1) || (dx == 1 && dy == 2))
            {
                GameObject target = GetPosition(tx, ty);
                return target == null || target.GetComponent<Chessman>().GetPlayer() != player;
            }
            return false;
        }

        // Пешка
        if (name.Contains("pawn"))
        {
            int dir = name.Contains("white") ? 1 : -1;
            int oneStep = sy + dir;
            if (tx == sx && ty == oneStep && GetPosition(tx, ty) == null) return true;
            int startRow = name.Contains("white") ? 1 : 6;
            if (sy == startRow && tx == sx && ty == sy + 2 * dir && GetPosition(sx, sy + dir) == null && GetPosition(tx, ty) == null) return true;
            if (Mathf.Abs(tx - sx) == 1 && ty == oneStep)
            {
                GameObject target = GetPosition(tx, ty);
                if (target != null && target.GetComponent<Chessman>().GetPlayer() != player) return true;
                GameObject ep = GetEnPassantTarget();
                if (ep != null && ep.GetComponent<Chessman>().GetXBoard() == tx && ep.GetComponent<Chessman>().GetYBoard() == sy)
                    return true;
            }
            return false;
        }
        return false;
    }

    public bool IsMoveLegal(Chessman piece, int newX, int newY)
    {
        if (!CanPieceMoveToSquare(piece, newX, newY)) return false;
        int oldX = piece.GetXBoard(), oldY = piece.GetYBoard();
        GameObject captured = GetPosition(newX, newY);
        SetPositionEmpty(oldX, oldY);
        piece.SetXBoard(newX); piece.SetYBoard(newY);
        SetPosition(piece.gameObject);
        bool inCheck = IsKingInCheck(piece.GetPlayer());
        piece.SetXBoard(oldX); piece.SetYBoard(oldY);
        SetPosition(piece.gameObject);
        SetPositionEmpty(newX, newY);
        if (captured != null) SetPosition(captured);
        return !inCheck;
    }

    public bool HasAnyLegalMove(string player)
    {
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
            {
                GameObject p = GetPosition(i, j);
                if (p != null && p.activeSelf && p.GetComponent<Chessman>().GetPlayer() == player)
                {
                    Chessman cm = p.GetComponent<Chessman>();
                    for (int tx = 0; tx < 8; tx++)
                        for (int ty = 0; ty < 8; ty++)
                            if ((tx != i || ty != j) && IsMoveLegal(cm, tx, ty))
                                return true;
                }
            }
        return false;
    }

    public bool IsInsufficientMaterial()
    {
        int whitePieces = 0, blackPieces = 0, whiteBishops = 0, blackBishops = 0, whiteKnights = 0, blackKnights = 0;
        bool hasWhiteRookQueen = false, hasBlackRookQueen = false, hasPawn = false;
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
            {
                GameObject p = GetPosition(i, j);
                if (p == null) continue;
                Chessman c = p.GetComponent<Chessman>();
                string name = c.name;
                if (name.Contains("pawn")) hasPawn = true;
                if (name.Contains("rook") || name.Contains("queen"))
                {
                    if (c.GetPlayer() == "white") hasWhiteRookQueen = true;
                    else hasBlackRookQueen = true;
                }
                if (name.Contains("bishop"))
                {
                    if (c.GetPlayer() == "white") { whitePieces++; whiteBishops++; }
                    else { blackPieces++; blackBishops++; }
                }
                else if (name.Contains("knight"))
                {
                    if (c.GetPlayer() == "white") { whitePieces++; whiteKnights++; }
                    else { blackPieces++; blackKnights++; }
                }
                else if (!name.Contains("king")) { whitePieces++; blackPieces++; }
            }
        if (hasPawn || hasWhiteRookQueen || hasBlackRookQueen) return false;
        if (whitePieces == 0 && blackPieces == 0) return true;
        if (whitePieces == 1 && whiteBishops == 1 && blackPieces == 0) return true;
        if (blackPieces == 1 && blackBishops == 1 && whitePieces == 0) return true;
        if (whitePieces == 1 && whiteKnights == 1 && blackPieces == 0) return true;
        if (blackPieces == 1 && blackKnights == 1 && whitePieces == 0) return true;
        if (whitePieces <= 1 && blackPieces <= 1) return true;
        return false;
    }

    public bool IsThreefoldRepetition()
    {
        string key = GetPositionKey();
        return positionHistory.Count(k => k == key) >= 3;
    }

    public string GetPositionKey()
    {
        string placement = "";
        for (int y = 7; y >= 0; y--)
        {
            int empty = 0;
            for (int x = 0; x < 8; x++)
            {
                GameObject p = GetPosition(x, y);
                if (p == null) empty++;
                else
                {
                    if (empty > 0) { placement += empty; empty = 0; }
                    placement += GetPieceChar(p.GetComponent<Chessman>());
                }
            }
            if (empty > 0) placement += empty;
            if (y > 0) placement += "/";
        }
        string turn = currentPlayer == "white" ? "w" : "b";
        string castling = "";
        if (playerWhite[4] != null && !playerWhite[4].GetComponent<Chessman>().HasMoved())
        {
            if (GetPosition(7, 0) != null && !GetPosition(7, 0).GetComponent<Chessman>().HasMoved()) castling += "K";
            if (GetPosition(0, 0) != null && !GetPosition(0, 0).GetComponent<Chessman>().HasMoved()) castling += "Q";
        }
        if (playerBlack[4] != null && !playerBlack[4].GetComponent<Chessman>().HasMoved())
        {
            if (GetPosition(7, 7) != null && !GetPosition(7, 7).GetComponent<Chessman>().HasMoved()) castling += "k";
            if (GetPosition(0, 7) != null && !GetPosition(0, 7).GetComponent<Chessman>().HasMoved()) castling += "q";
        }
        if (castling == "") castling = "-";
        string ep = enPassantTarget != null ? $"{(char)('a' + enPassantX)}{enPassantY + 1}" : "-";
        return $"{placement} {turn} {castling} {ep}";
    }

    private char GetPieceChar(Chessman c)
    {
        char letter = c.name[6];
        return c.name.StartsWith("white") ? char.ToUpper(letter) : letter;
    }

    public bool HasAnyLegalMoveForPiece(Chessman piece)
    {
        if (piece == null) return false;
        int startX = piece.GetXBoard();
        int startY = piece.GetYBoard();
        for (int tx = 0; tx < 8; tx++)
        {
            for (int ty = 0; ty < 8; ty++)
            {
                if (tx == startX && ty == startY) continue;
                if (IsMoveLegal(piece, tx, ty))
                    return true;
            }
        }
        return false;
    }

    private void UpdateCardsVisibility()
    {
        if (whiteCardsPanel != null)
            whiteCardsPanel.SetActive(currentPlayer == "white");
        if (blackCardsPanel != null)
            blackCardsPanel.SetActive(currentPlayer == "black");
    }

    public void SetCurrentPlayer(string player)
    {
        currentPlayer = player;
        UpdateCardsVisibility();
    }
    public void AddForbiddenMove(Chessman piece, int x, int y)
    {
        string key = $"{piece.GetInstanceID()}_{x}_{y}";
        forbiddenMoves.Add(key);
    }

    public bool IsMoveForbidden(Chessman piece, int x, int y)
    {
        string key = $"{piece.GetInstanceID()}_{x}_{y}";
        return forbiddenMoves.Contains(key);
    }

    public void ClearForbiddenMoves()
    {
        forbiddenMoves.Clear();
    }
    public void AddMine(int x, int y, int turnsLeft)
    {
        mines.Add(new MineData(x, y, turnsLeft));
    }
    public bool CheckAndProcessMinesForMove(Chessman piece, int x, int y)
    {
        List<MineData> triggered = new List<MineData>();
        foreach (var mine in mines)
        {
            if (mine.x == x && mine.y == y)
            {
                triggered.Add(mine);
            }
        }

        if (triggered.Count == 0)
        {
            return false;
        }

        if (isDoubleMoveInProgress)
        {
            DoublePawnMoveCard[] allCards = FindObjectsOfType<DoublePawnMoveCard>();
            foreach (var card in allCards)
            {
                if (card.owner == currentPlayer && card.IsActive())
                {
                    card.ForceReset();                   
                    break;
                }
            }
            SetDoubleMoveInProgress(false);
        }

        Destroy(piece.gameObject);
        SetPositionEmpty(x, y);

        foreach (var mine in triggered)
            mines.Remove(mine);
        return true;
    }


    public bool CheckMinesForCastling(Chessman king, int oldKingX, int kingY, int newKingX)
    {
        int step = (newKingX > oldKingX) ? 1 : -1;
        int checkX = oldKingX + step;

        while (checkX != newKingX + step)
        {
            foreach (var mine in mines)
            {
                if (mine.x == checkX && mine.y == kingY)
                {
                    Destroy(king.gameObject);
                    SetPositionEmpty(newKingX, kingY);
                    mines.Remove(mine);
                    Winner(king.GetPlayer() == "white" ? "black" : "white");
                    return true;
                }
            }
            checkX += step;
        }
        return false;
    }

    public void DecrementMines()
    {
        for (int i = mines.Count - 1; i >= 0; i--)
        {
            mines[i].turnsLeft--;
            if (mines[i].turnsLeft <= 0)
            {
                mines.RemoveAt(i);
            }
        }
    }
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenuChess");
    }
}