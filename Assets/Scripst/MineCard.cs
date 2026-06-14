using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MineCard : MonoBehaviour
{
    private enum State { Idle, WaitingForCell }
    private State currentState = State.Idle;

    public string owner = "white";
    private Game game;
    private Button button;
    private bool used = false;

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

        currentState = State.WaitingForCell;
        ShowHighlightsForEmptyCells();
    }

    private void ShowHighlightsForEmptyCells()
    {
        ClearHighlights();
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (game.GetPosition(x, y) == null)
                {
                    float fx = x * 0.66f - 2.3f;
                    float fy = y * 0.66f - 2.3f;
                    GameObject hl = Instantiate(highlightPrefab, new Vector3(fx, fy, -2f), Quaternion.identity);

                    Collider2D col = hl.GetComponent<Collider2D>();
                    if (col == null)
                    {
                        BoxCollider2D box = hl.AddComponent<BoxCollider2D>();
                        box.size = new Vector2(0.66f, 0.66f);
                    }

                    MinePlacementPlate plate = hl.GetComponent<MinePlacementPlate>();
                    if (plate == null) plate = hl.AddComponent<MinePlacementPlate>();
                    plate.card = this;
                    plate.matrixX = x;
                    plate.matrixY = y;

                    activeHighlights.Add(hl);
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

    public void OnMinePlaceClick(int x, int y)
    {
        if (currentState != State.WaitingForCell) return;

        if (game.GetPosition(x, y) != null)
        {
            return;
        }

        game.AddMine(x, y, 6);

        used = true;
        button.interactable = false;
        currentState = State.Idle;
        ClearHighlights();
    }

    public void Cancel()
    {
        if (currentState == State.WaitingForCell)
        {
            currentState = State.Idle;
            ClearHighlights();
        }
    }

    public bool IsActive() => currentState != State.Idle;
    public bool IsUsed() => used;
}