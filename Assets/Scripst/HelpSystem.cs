using UnityEngine;
using System.Diagnostics;
using System.IO;

public class HelpSystem : MonoBehaviour
{
    private string helpFilePath;

    private const int HELP_INTRODUCTION = 1000;// Введение в Chess+
    private const int HELP_CHESS_BASICS = 1001;// Основы шахмат
    private const int HELP_CONTROLS = 1002;// Управление и интерфейс
    private const int HELP_CARDS_GENERAL = 1010;// Карточки способностей
    private const int HELP_CARD_MINE = 1011;// Способность Мина
    private const int HELP_CARD_UNDO = 1012;// Способность Отмена хода
    private const int HELP_CARD_DOUBLE = 1013;// Способность Двойной ход для пешек
    private const int HELP_SPECIAL_RULES = 1020;// Особые правила

    void Start()
    {
        helpFilePath = Path.Combine(Application.streamingAssetsPath, "export_2026-05-12_wwgxp.chm");
    }

    public void OpenHelp()
    {
        OpenHelpWithID(HELP_INTRODUCTION);
    }

    public void OpenHelpWithID(int helpContextId)
    {
        if (File.Exists(helpFilePath))
        {
            Process.Start("hh.exe", $"-mapid {helpContextId} \"{helpFilePath}\"");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            int currentId = GetCurrentContextId();
            OpenHelpWithID(currentId);
        }
    }
    int GetCurrentContextId()
    {
        Game game = FindObjectOfType<Game>();

        if (game == null) return HELP_INTRODUCTION;

        if (IsSpecialRuleActive()) return HELP_SPECIAL_RULES;

        if (IsCardMineSelected()) return HELP_CARD_MINE;
        if (IsCardDoubleSelected()) return HELP_CARD_DOUBLE;

        if (IsCardsPanelOpen()) return HELP_CARDS_GENERAL;

        if (IsSettingsOrControlsScreen()) return HELP_CONTROLS;

        if (IsGameplay()) return HELP_CHESS_BASICS;

        return HELP_INTRODUCTION;
    }

    bool IsGameplay()
    {
        Game game = FindObjectOfType<Game>();
        if (game == null) return false;
        return !game.IsGameOver();
    }

    bool IsSettingsOrControlsScreen()
    {
        return false;
    }

    bool IsCardsPanelOpen()
    {
        Game game = FindObjectOfType<Game>();
        if (game == null) return false;

        string currentPlayer = game.GetCurrentPlayer();

        if (currentPlayer == "white")
        {
            return game.whiteCardsPanel != null && game.whiteCardsPanel.activeSelf;
        }
        else
        {
            return game.blackCardsPanel != null && game.blackCardsPanel.activeSelf;
        }
    }

    bool IsCardMineSelected()
    {
        Game game = FindObjectOfType<Game>();
        if (game == null) return false;

        MineCard[] mineCards = FindObjectsOfType<MineCard>(true);
        foreach (var card in mineCards)
        {
            if (card.owner == game.GetCurrentPlayer() && card.IsActive())
                return true;
        }
        return false;
    }

    bool IsCardDoubleSelected()
    {
        Game game = FindObjectOfType<Game>();
        if (game == null) return false;

        DoublePawnMoveCard[] doubleCards = FindObjectsOfType<DoublePawnMoveCard>(true);
        foreach (var card in doubleCards)
        {
            if (card.owner == game.GetCurrentPlayer() && card.IsActive())
                return true;
        }
        return false;
    }

    bool IsSpecialRuleActive()
    {
        return false;
    }
}