#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Summon Banner UI - displays summon cost, pity counter, and handles summon actions
/// for the 4 banner types (Starter/Standard/Featured/Part).
/// </summary>
public partial class SummonBanner : Control
{
    [Export] public BannerType Banner { get; set; } = BannerType.Starter;
    [Export] public int SummonCost { get; set; } = 10;
    [Export] public int PitySoftThreshold { get; set; } = 10;
    [Export] public int PityHardThreshold { get; set; } = 80;
    [Export] public double RareProbability { get; set; } = 0.05;
    [Export] public double LegendaryProbability { get; set; } = 0.01;
    [Export] public double FeaturedProbability { get; set; } = 0.33;

    // UI nodes
    private Label _costLbl = null!;
    private HBoxContainer _pityHBox = null!;
    private Label _softPityLbl = null!;
    private Label _hardPityLbl = null!;
    private Button _summonBtn = null!;
    private Button _historyBtn = null!;
    private PanelContainer _historyPanel = null!;
    private HBoxContainer _historyContainer = null!;
    private Button _closeBtn = null!;
    private int _softPityCount = 0;
    private int _hardPityCount = 0;
    private int _totalSummons = 0;
    private int _featuredCount = 0;
    private SummonEngine _engine = null!;

    /// <summary>
    /// Summon engine instance
    /// </summary>
    public SummonEngine Engine
    {
        get => _engine ??= new SummonEngine("summon_banner_seed");
        set => _engine = value;
    }

    public override void _Ready()
    {
        _costLbl = GetNode<Label>("Cost");
        _pityHBox = GetNode<HBoxContainer>("Pity");
        _softPityLbl = GetNode<Label>("Pity/Soft");
        _hardPityLbl = GetNode<Label>("Pity/Hard");
        _summonBtn = GetNode<Button>("SummonBtn");
        _historyBtn = GetNode<Button>("HistoryBtn");
        _historyPanel = GetNode<PanelContainer>("HistoryPanel");
        _historyContainer = GetNode<HBoxContainer>("History/Container");
        _closeBtn = GetNode<Button>("CloseBtn");

        _summonBtn.Pressed += OnSummonPressed;
        _historyBtn.Pressed += OnHistoryPressed;
        _closeBtn.Pressed += OnClosePressed;

        UpdateUI();
    }

    private void UpdateUI()
    {
        _costLbl.Text = $"Cost: {SummonCost} Echo";
        _softPityLbl.Text = $"Soft Pity: {_softPityCount}/{PitySoftThreshold}";
        _hardPityLbl.Text = $"Hard Pity: {_hardPityCount}/{PityHardThreshold}";

        string bannerName = Banner switch
        {
            BannerType.Starter => "Starter Shrine",
            BannerType.Standard => "Standard Shrine",
            BannerType.Featured => "Featured Shrine",
            BannerType.Part => "Part Shrine",
            _ => "Starter Shrine"
        };

        _summonBtn.Disabled = _busy;
    }

    private bool _busy = false;
    public bool Busy
    {
        get => _busy;
        set
        {
            _busy = value;
            _summonBtn.Disabled = value;
        }
    }

    private void OnSummonPressed()
    {
        if (_busy) return;

        _busy = true;
        _totalSummons++;

        var result = Engine.Summon(Banner);

        if (result.Rarity == Rarity.Common)
        {
            _softPityCount++;
            _hardPityCount++;
        }
        else
        {
            _softPityCount = 0;
            // hardPityCount persists - already incremented below
        }

        _hardPityCount++;

        if (result.WasFeatured)
            _featuredCount++;

        UpdateUI();

        ShowSummonResult(result);

        _busy = false;
    }

    private void OnHistoryPressed()
    {
        _historyPanel.Visible = !_historyPanel.Visible;
        _historyBtn.Text = _historyPanel.Visible ? "Hide History" : "Show History";
    }

    private void OnClosePressed()
    {
        Visible = false;
    }

    private void ShowSummonResult(SummonResult result)
    {
        var popup = new ConfirmationDialog
        {
            Text = "Summon Result!\n\nRarity: " + result.Rarity + "\nClass: " + result.ClassId + "\nFeatured: " + (result.WasFeatured ? "Yes" : "No"),
            ConfirmText = "OK"
        };
        AddChild(popup);
        popup.ConfirmButton.Pressed += () => { RemoveChild(popup); popup.QueueFree(); };
    }
}
