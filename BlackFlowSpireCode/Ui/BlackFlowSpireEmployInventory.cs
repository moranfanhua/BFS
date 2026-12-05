using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui;

internal sealed class BlackFlowSpireEmployInventory
{
    private const string IconPath = "res://BlackFlowSpire/Images/Map/Nodes/icon_employ.png";
    private readonly RunState _state;
    private readonly Button _button;
    private long[] _shownIds = [];

    internal BlackFlowSpireEmployInventory(Control canvas, RunState state, Action onOpen)
    {
        _state = state;
        _button = BlackFlowSpireStashedTicketUi.Scene<Button>("StashedTicketInventoryButton");
        _button.Name = "EmployInventoryButton";
        _button.Position = new(1061, 9);
        if (_button.GetNodeOrNull<TextureRect>("Icon") is { } icon
            && ResourceLoader.Load<Texture2D>(IconPath) is { } texture)
            icon.Texture = texture;
        canvas.AddChild(_button);
        _button.Pressed += () =>
        {
            onOpen();
            OpenPreview();
        };
        RefreshText();
    }

    internal void Refresh()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var cards = BlackFlowSpireGenerationService.GetEmployedCards(_state, player.NetId);
        var ids = cards.Select(card => card.Id).ToArray();
        if (_shownIds.SequenceEqual(ids)) return;
        _shownIds = ids;
        RefreshText();
    }

    internal void RefreshText()
    {
        var count = _shownIds.Length;
        var title = BlackFlowSpireText.Get("UI.EMPLOY.inventory");
        BlackFlowSpireStashedTicketUi.Configure(_button, title);
        _button.TooltipText = count > 0 ? title : BlackFlowSpireText.Get("UI.EMPLOY.inventory_empty");
        _button.Disabled = count == 0;
        _button.Modulate = count > 0 ? Colors.White : new Color(0.65f, 0.65f, 0.65f, 0.85f);
        _button.GetNode<Label>("Count").Text = count.ToString();
    }

    private void OpenPreview()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var stored = BlackFlowSpireGenerationService.GetEmployedCards(_state, player.NetId);
        if (stored.Count == 0) return;

        var cards = new List<CardModel>(stored.Count);
        foreach (var entry in stored)
        {
            var card = BlackFlowSpireEmployCombatRuntime.LoadCard(_state, player, entry);
            if (card == null) continue;
            SaveManager.Instance.MarkCardAsSeen(card);
            cards.Add(card);
        }
        if (cards.Count == 0) return;

        var prompt = BlackFlowSpireLocalization.CreateLocString("UI.EMPLOY.inventory_prompt");
        var prefs = new CardSelectorPrefs(prompt, minCount: 0, maxCount: 0)
        {
            RequireManualConfirmation = true
        };
        var screen = NSimpleCardSelectScreen.Create(cards, prefs);
        NOverlayStack.Instance?.Push(screen);
    }
}
