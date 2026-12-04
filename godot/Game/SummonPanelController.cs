#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectMenagerie.Game;

/// <summary>
/// Phase 3 Summoning Shrines & Collection Codex UI:
/// - 4 Canon Shrines (Starter, Standard, Featured, Part)
/// - Live pity counters, exact odds & pool contents, last 200 pulls history
/// - Spend confirmation dialog (zero auto-spend) + skippable reveal overlay
/// - Collection Codex with class/rarity filters and Echo star promotion (1-5)
/// </summary>
public partial class SummonPanelController : Control
{
    private SaveFile _save = null!;
    private SummonCatalog _catalog = null!;
    private ContentRegistry _reg = null!;
    private Action _persistSave = null!;

    private string _activeBannerId = "featured";
    private string _starterClass = "tide";
    private string _activeTab = "summon";
    private string _codexRarityFilter = "All";

    private Label _currencyLbl = null!;
    private Label _bannerTitleLbl = null!;
    private Label _bannerDescLbl = null!;
    private Label _pityLbl = null!;
    private HBoxContainer _starterPickerRow = null!;
    private Button _pull1Btn = null!;
    private Button _pull10Btn = null!;
    private VBoxContainer _bodyBox = null!;
    private readonly Dictionary<string, Button> _bannerBtns = new();

    private Control _confirmOverlay = null!;
    private Label _confirmLbl = null!;
    private int _pendingPullCount;

    private Control _revealOverlay = null!;
    private Label _revealTitleLbl = null!;
    private VBoxContainer _revealList = null!;
    private Button _revealSkipBtn = null!;
    private bool _revealSkipped;

    public void Initialize(SaveFile save, SummonCatalog catalog, ContentRegistry reg, Action persistSave)
    {
        _save = save;
        _catalog = catalog;
        _reg = reg;
        _persistSave = persistSave;
        AnchorRight = 1;
        AnchorBottom = 1;
        Visible = false;
        BuildUi();
    }

    public void OpenPanel()
    {
        Visible = true;
        RefreshUi();
    }

    private void BuildUi()
    {
        var backdrop = new ColorRect { AnchorRight = 1, AnchorBottom = 1, Color = new Color(0.04f, 0.05f, 0.08f, 0.88f) };
        AddChild(backdrop);

        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
        AddChild(center);

        var card = new PanelContainer { CustomMinimumSize = new Vector2(920, 560) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("c9a255")));
        center.AddChild(card);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        card.AddChild(root);

        // Top bar
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 12);
        var heading = new Label { Text = "Reliquary Summoning Shrines & Codex", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        heading.AddThemeFontSizeOverride("font_size", 20);
        heading.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        _currencyLbl = new Label { Text = "" };
        _currencyLbl.AddThemeColorOverride("font_color", new Color("9de8c7"));
        Button closeBtn = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474"), 14);
        closeBtn.Pressed += () => Visible = false;
        top.AddChild(heading);
        top.AddChild(_currencyLbl);
        top.AddChild(closeBtn);
        root.AddChild(top);

        // Main split
        var split = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        split.AddThemeConstantOverride("separation", 12);
        root.AddChild(split);

        // Left banner list
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(210, 0) };
        left.AddThemeConstantOverride("separation", 8);
        split.AddChild(left);
        foreach (BannerDef b in _catalog.Banners)
        {
            string bid = b.Id;
            Button btn = UiHelper.MakeButton($"{b.Name}\n[{b.Source}]", new Color("222836"), new Color("7c8da6"), 13);
            btn.Pressed += () => { _activeBannerId = bid; RefreshUi(); };
            _bannerBtns[bid] = btn;
            left.AddChild(btn);
        }

        // Right content
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 8);
        split.AddChild(right);

        // Tab buttons
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 8);
        foreach (var (tid, tlabel) in new[] { ("summon", "Summon"), ("odds", "Odds & Pool"), ("history", "History (200)"), ("codex", "Codex & Stars") })
        {
            string tabId = tid;
            Button tb = UiHelper.MakeButton(tlabel, new Color("263042"), new Color("8ba7d9"), 13);
            tb.Pressed += () => { _activeTab = tabId; RefreshUi(); };
            tabs.AddChild(tb);
        }
        right.AddChild(tabs);

        _bannerTitleLbl = new Label { Text = "" };
        _bannerTitleLbl.AddThemeFontSizeOverride("font_size", 18);
        _bannerTitleLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        _bannerDescLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _pityLbl = new Label { Text = "" };
        _pityLbl.AddThemeColorOverride("font_color", new Color("a8d8ff"));
        right.AddChild(_bannerTitleLbl);
        right.AddChild(_bannerDescLbl);
        right.AddChild(_pityLbl);

        _starterPickerRow = new HBoxContainer();
        _starterPickerRow.AddThemeConstantOverride("separation", 6);
        foreach (string cls in new[] { "tide", "ember", "bloom", "gale", "stone", "umbra" })
        {
            string cid = cls;
            Button cb = UiHelper.MakeButton(cls.ToUpper(), new Color("273140"), new Color("84a89e"), 12);
            cb.CustomMinimumSize = new Vector2(68, 34);
            cb.Pressed += () => { _starterClass = cid; RefreshUi(); };
            _starterPickerRow.AddChild(cb);
        }
        right.AddChild(_starterPickerRow);

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _bodyBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _bodyBox.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_bodyBox);
        right.AddChild(scroll);

        var pullRow = new HBoxContainer();
        pullRow.AddThemeConstantOverride("separation", 10);
        _pull1Btn = UiHelper.MakeButton($"Summon 1× ({_catalog.CostSingle} Sigil)", new Color("2e6f56"), new Color("8de0a8"), 15);
        _pull1Btn.Pressed += () => AskConfirmPull(1);
        _pull10Btn = UiHelper.MakeButton($"Summon 10× ({_catalog.CostTen} Sigils)", new Color("5a4424"), new Color("f5cf73"), 15);
        _pull10Btn.Pressed += () => AskConfirmPull(10);
        pullRow.AddChild(_pull1Btn);
        pullRow.AddChild(_pull10Btn);
        right.AddChild(pullRow);

        BuildConfirmOverlay();
        BuildRevealOverlay();
    }

    private void BuildConfirmOverlay()
    {
        _confirmOverlay = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(440, 190) };
        panel.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("191d28fc"), new Color("f5cf73")));
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 12);
        _confirmLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        var btns = new HBoxContainer();
        btns.AddThemeConstantOverride("separation", 12);
        Button ok = UiHelper.MakeButton("Confirm Spend", new Color("2e6f56"), new Color("8de0a8"), 14);
        ok.Pressed += ExecuteConfirmedPull;
        Button cancel = UiHelper.MakeButton("Cancel", new Color("3b2a2f"), new Color("d47474"), 14);
        cancel.Pressed += () => _confirmOverlay.Visible = false;
        btns.AddChild(ok);
        btns.AddChild(cancel);
        box.AddChild(_confirmLbl);
        box.AddChild(btns);
        panel.AddChild(box);
        _confirmOverlay.AddChild(panel);
        AddChild(_confirmOverlay);
    }

    private void BuildRevealOverlay()
    {
        _revealOverlay = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(560, 380) };
        panel.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("141822fc"), new Color("a8d8ff")));
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        _revealTitleLbl = new Label { Text = "Shrine Summon Result" };
        _revealTitleLbl.AddThemeFontSizeOverride("font_size", 18);
        _revealTitleLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _revealList = new VBoxContainer();
        _revealList.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_revealList);
        _revealSkipBtn = UiHelper.MakeButton("Skip / Done", new Color("2e6f56"), new Color("8de0a8"), 14);
        _revealSkipBtn.Pressed += () => { _revealSkipped = true; _revealOverlay.Visible = false; };
        box.AddChild(_revealTitleLbl);
        box.AddChild(scroll);
        box.AddChild(_revealSkipBtn);
        panel.AddChild(box);
        _revealOverlay.AddChild(panel);
        AddChild(_revealOverlay);
    }

    private void AskConfirmPull(int count)
    {
        BannerDef b = _catalog.GetBanner(_activeBannerId);
        int cost = SummonEngine.GetCost(_catalog, count);
        if (_save.Currencies.Sigils < cost) return;
        _pendingPullCount = count;
        _confirmLbl.Text = $"Spend {cost} Sigil(s) on {b.Name} for {count} summon(s)?\nCurrent Sigils: {_save.Currencies.Sigils}";
        _confirmOverlay.Visible = true;
    }

    private async void ExecuteConfirmedPull()
    {
        _confirmOverlay.Visible = false;
        BannerDef b = _catalog.GetBanner(_activeBannerId);
        List<SummonPullOutcome> results = SummonEngine.ExecutePulls(
            _save, _catalog, _reg, _activeBannerId, _pendingPullCount, b.IsOneTime ? _starterClass : null);
        _persistSave();
        RefreshUi();

        foreach (Node ch in _revealList.GetChildren()) ch.QueueFree();
        _revealSkipped = false;
        _revealOverlay.Visible = true;
        foreach (SummonPullOutcome r in results)
        {
            string tag = r.WasDuplicate ? $"DUPLICATE +{r.EchoGranted} Echo" : "NEW!";
            string feat = r.WasFeatured ? " [FEATURED]" : "";
            var lbl = new Label { Text = $"#{r.PullIndex} [{r.Rarity}{feat}] {r.ItemId} ({r.PoolType}) — {tag}" };
            lbl.AddThemeColorOverride("font_color", ColorForRarity(r.Rarity));
            _revealList.AddChild(lbl);
            if (!_revealSkipped && results.Count > 1)
                await ToSignal(GetTree().CreateTimer(0.12), SceneTreeTimer.SignalName.Timeout);
            if (_revealSkipped) break;
        }
        if (_revealSkipped && _revealList.GetChildCount() < results.Count)
        {
            for (int i = _revealList.GetChildCount(); i < results.Count; i++)
            {
                SummonPullOutcome r = results[i];
                string tag = r.WasDuplicate ? $"DUPLICATE +{r.EchoGranted} Echo" : "NEW!";
                string feat = r.WasFeatured ? " [FEATURED]" : "";
                var lbl = new Label { Text = $"#{r.PullIndex} [{r.Rarity}{feat}] {r.ItemId} ({r.PoolType}) — {tag}" };
                lbl.AddThemeColorOverride("font_color", ColorForRarity(r.Rarity));
                _revealList.AddChild(lbl);
            }
        }
    }

    private void RefreshUi()
    {
        _currencyLbl.Text = $"Sigils: {_save.Currencies.Sigils}   |   Echo: {_save.Currencies.Echo}   |   Coins: {_save.Currencies.Coins}";
        BannerDef b = _catalog.GetBanner(_activeBannerId);
        BannerPityState pity = SummonEngine.GetOrCreatePity(_save, b);

        foreach (var (bid, btn) in _bannerBtns)
        {
            bool active = bid == _activeBannerId;
            btn.AddThemeStyleboxOverride("normal", UiHelper.MakePanelStyle(
                new Color(active ? "354c6b" : "222836"), new Color(active ? "f5cf73" : "7c8da6"), 8));
        }

        _bannerTitleLbl.Text = $"{b.Name} ({b.PoolType.ToUpper()})";
        _bannerDescLbl.Text = b.Description;
        string guar = pity.FeaturedGuaranteed ? "GUARANTEED Featured" : $"50/50 Featured";
        _pityLbl.Text = $"Epic+ Pity: {pity.EpicPity}/{_catalog.Pity.EpicGuaranteedAt}  ·  Legendary Pity: {pity.LegendaryPity}/{_catalog.Pity.LegendaryHardAt} (Soft @{_catalog.Pity.LegendarySoftStart})  ·  {guar}";
        _starterPickerRow.Visible = b.IsOneTime && !_save.Summon.StarterClaimed;

        bool blockedOneTime = b.IsOneTime && _save.Summon.StarterClaimed;
        _pull1Btn.Disabled = blockedOneTime || _save.Currencies.Sigils < _catalog.CostSingle;
        _pull10Btn.Disabled = blockedOneTime || _save.Currencies.Sigils < _catalog.CostTen;

        foreach (Node ch in _bodyBox.GetChildren()) ch.QueueFree();
        if (_activeTab == "summon")
        {
            _bodyBox.AddChild(new Label { Text = $"Total Pulls: {_save.Summon.TotalPulls}   |   Codex Unlocked: {_save.Summon.Codex.Count}" });
            _bodyBox.AddChild(new Label { Text = "Earn Sigils by winning battles (+2 Sigils, +25 Coins per win). No real-money purchases." });
        }
        else if (_activeTab == "odds")
        {
            foreach (SummonRarity r in Enum.GetValues<SummonRarity>())
                _bodyBox.AddChild(new Label { Text = $"{r}: {_catalog.GetBaseRate(r) * 100.0:F2}%  (Dup -> +{_catalog.GetDuplicateEcho(r)} Echo)" });
            _bodyBox.AddChild(new Label { Text = $"Featured Pool: {string.Join(", ", b.FeaturedIds)}", AutowrapMode = TextServer.AutowrapMode.WordSmart });
            _bodyBox.AddChild(new Label { Text = $"Full Pool ({b.PoolIds.Count}): {string.Join(", ", b.PoolIds)}", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }
        else if (_activeTab == "history")
        {
            if (_save.Summon.History.Count == 0)
                _bodyBox.AddChild(new Label { Text = "No summons yet." });
            foreach (SummonHistoryEntry h in _save.Summon.History.Take(200))
                _bodyBox.AddChild(new Label { Text = $"#{h.PullIndex} [{h.BannerId}] {h.Rarity}{(h.WasFeatured ? "*" : "")} — {h.ItemId} {(h.WasDuplicate ? $"(Dup +{h.EchoGranted} Echo)" : "(NEW)")}" });
        }
        else if (_activeTab == "codex")
        {
            var filterRow = new HBoxContainer();
            foreach (string rf in new[] { "All", "Common", "Uncommon", "Rare", "Epic", "Legendary" })
            {
                string fval = rf;
                Button fb = UiHelper.MakeButton(rf, new Color(rf == _codexRarityFilter ? "354c6b" : "222836"), new Color("8ba7d9"), 11);
                fb.CustomMinimumSize = new Vector2(64, 30);
                fb.Pressed += () => { _codexRarityFilter = fval; RefreshUi(); };
                filterRow.AddChild(fb);
            }
            _bodyBox.AddChild(filterRow);

            var entries = _save.Summon.Codex.Values
                .Where(e => _codexRarityFilter == "All" || e.HighestRarity == _codexRarityFilter)
                .OrderBy(e => e.ItemId);
            foreach (CodexEntry e in entries)
            {
                var row = new HBoxContainer();
                row.AddChild(new Label { Text = $"{e.ItemId} [{e.HighestRarity}] ★{e.Stars}/5  Owned: {e.OwnedCount}  ", SizeFlagsHorizontal = SizeFlags.ExpandFill });
                if (e.Stars < 5 && e.Stars < _catalog.StarPromoteCosts.Count)
                {
                    int cost = _catalog.StarPromoteCosts[e.Stars];
                    string eid = e.ItemId;
                    Button prom = UiHelper.MakeButton($"Promote ★{e.Stars + 1} ({cost} Echo)", new Color("4c3b22"), new Color("f5cf73"), 11);
                    prom.Disabled = _save.Currencies.Echo < cost;
                    prom.Pressed += () =>
                    {
                        if (SummonEngine.PromoteStar(_save, _catalog, eid, out _, out _))
                        {
                            _persistSave();
                            RefreshUi();
                        }
                    };
                    row.AddChild(prom);
                }
                _bodyBox.AddChild(row);
            }
        }
    }

    private static Color ColorForRarity(SummonRarity r) => r switch
    {
        SummonRarity.Legendary => new Color("facc15"),
        SummonRarity.Epic => new Color("c084fc"),
        SummonRarity.Rare => new Color("60a5fa"),
        SummonRarity.Uncommon => new Color("4ade80"),
        _ => new Color("cbd5e1"),
    };
}
