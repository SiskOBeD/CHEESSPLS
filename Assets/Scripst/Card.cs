using UnityEngine;
using UnityEngine.UI;

public abstract class Card : MonoBehaviour
{
    public int usesLeft = 1;
    protected Game game;
    protected string owner; // "white" или "black"
    protected Button button;

    public virtual void Initialize(Game gameRef, string playerColor)
    {
        game = gameRef;
        owner = playerColor;
        button = GetComponent<Button>();
        button.onClick.AddListener(OnCardClick);
        UpdateUI();
    }

    protected virtual void UpdateUI()
    {
        button.interactable = (usesLeft > 0);
    }

    public virtual void OnCardClick()
    {
        if (game == null) return;
        if (game.IsGameOver()) return;
        if (game.GetCurrentPlayer() != owner) return;
        if (usesLeft <= 0) return;

        ActivateCard();
    }

    protected abstract void ActivateCard();

    protected void ConsumeUse()
    {
        usesLeft--;
        UpdateUI();
        if (usesLeft <= 0) button.interactable = false;
    }
}