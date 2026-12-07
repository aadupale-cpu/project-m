#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ProjectMenagerie.Game;

public partial class MainController : Node
{
    private ContentRegistry _reg = null!;
    private SummonCatalog _summonCatalog = null!;
    private SaveFile _save = null!;
    private BiopunkDioramaArena _arena = null!;
    private Node3D _unitsRoot = null!;
    private SummonPanelController _summonPanel = null!;

    private readonly Dictionary<string, ModularCreatureRig3D> _rigs = new();
    private readonly List<string> _selectedFrames = new();
    private readonly List<string> _highlightedUids = new();

    private Control _titlePanel = null!;
    private Control _teamPanel = null!;
    private Control _battleHud = null!;
    private Control _resultPanel = null!;
    private Control _settingsPanel = null!;

    private Label _teamCountLbl = null!;
    private Button _startBattleBtn = null!;
    private readonly Dictionary<string, Button> _frameButtons = new();
    private readonly Dictionary<AiTier, Button> _aiButtons = new();

    private Label _roundLbl = null!;
    private Label _energyLbl = null!;
    private Label _speedOrderLbl = null!;
    private Label _previewLbl = null!;
    private HBoxContainer _targetsBox = null!;
    private HBoxContainer _handBox = null!;
    private Button _undoBtn = null!;
    private Button _resolveBtn = null!;
    private Button _speedBtn = null!;
    private Button _gridBtn = null!;
    private Button _modeBtn = null!;
    private Label _resultTitleLbl = null!;
    private Label _resultSummaryLbl = null!;

    private BattleState? _battle;
    private AiTier _aiTier = AiTier.Normal;
    private string? _selectedCardInstId;
    private string? _selectedTargetUid;
    private int _speedMult = 1;
    private bool _gridVisible = true;
    private bool _hdSheetMode = true;
    private bool _busy;
    private int _battleCounter;

    private static readonly (int Gx, int Gy)[] PlayerSlots = { (2, 2), (1, 1), (1, 3) };
    private static readonly (int Gx, int Gy)[] EnemySlots = { (4, 2), (5, 1), (5, 3) };

    public override void _Ready()
    {
        string dataDir = ProjectSettings.GlobalizePath("res://Data");
        _reg = ContentRegistry.LoadFromDirectory(dataDir);
        _summonCatalog = SummonEngine.LoadCatalog(System.IO.Path.Combine(dataDir, "summon.json"));
        LoadOrCreateSave();

        _arena = new BiopunkDioramaArena { ReducedMotion = _save.Settings.ReducedMotion };
        AddChild(_arena);
        _unitsRoot = new Node3D { Name = "UnitsRoot" };
        AddChild(_unitsRoot);

        BuildUi();
        ShowTitleScreen();
    }

    private void LoadOrCreateSave()
    {
        _save = SaveSlotManager.LoadOrCreate(SaveSlotManager.ActiveSlotId);
    }

    private void PersistSave()
    {
        SaveSlotManager.SaveActiveAndAuto(_save);
    }

    private void BuildUi()
    {
        var canvas = new CanvasLayer { Name = "UI" };
        AddChild(canvas);

        BuildTitleUi(canvas);
        BuildTeamSelectUi(canvas);
        BuildBattleHudUi(canvas);
        BuildResultUi(canvas);
        BuildSettingsUi(canvas);
        _summonPanel = new SummonPanelController { Name = "SummonPanel" };
        _summonPanel.Initialize(_save, _summonCatalog, _reg, PersistSave);
        canvas.AddChild(_summonPanel);
    }

    private void BuildTitleUi(CanvasLayer canvas)
    {
        var box = new PanelContainer { Position = new Vector2(20, 20), CustomMinimumSize = new Vector2(340, 0) };
        box.AddThemeStyleboxOverride("panel", UiHelper.MakeReliquaryPanel());
        var col = new VBoxContainer { Theme = null };
        col.AddThemeConstantOverride("separation", 10);

        var title = new Label { Text = _reg.GetString("app.title") };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeColorOverride("font_color", UiHelper.BrassGold);
        var sub = new Label { Text = "Year 3337 · Porcelain Shells, Human Eyes Beneath", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        sub.AddThemeColorOverride("font_color", UiHelper.PorcelainText);

        Button playBtn = UiHelper.MakeButton(_reg.GetString("title.battleArena"), new Color("2e6f56"), new Color("8de0a8"), 17);
        playBtn.Pressed += () => OpenTeamSelect();
        Button worldBtn = UiHelper.MakeButton("Open World (Region 1)", new Color("255a66"), new Color("7dd3fc"), 17);
        worldBtn.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/World.tscn");
        Button labBtn = UiHelper.MakeButton("3D Creature Lab & Breeding", new Color("5a4424"), new Color("f5cf73"), 16);
        labBtn.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/CreatureLab.tscn");
        Button summonBtn = UiHelper.MakeButton("Summoning Shrines & Codex", new Color("3c2f5c"), new Color("c084fc"), 16);
        summonBtn.Pressed += () => _summonPanel.OpenPanel();
        Button modeBtn = UiHelper.MakeButton("Visual: 4-Pose HD Sheet", new Color("384359"), new Color("8ba7d9"));
        modeBtn.Pressed += () =>
        {
            _hdSheetMode = !_hdSheetMode;
            modeBtn.Text = _hdSheetMode ? "Visual: 4-Pose HD Sheet" : "Visual: Rigged 6-Part";
            foreach (var r in _rigs.Values) r.SetVisualMode(_hdSheetMode);
        };
        Button setBtn = UiHelper.MakeButton(_reg.GetString("title.settings"), new Color("2d313d"), new Color("7e879c"));
        setBtn.Pressed += () => _settingsPanel.Visible = true;

        col.AddChild(title); col.AddChild(sub); col.AddChild(playBtn); col.AddChild(worldBtn); col.AddChild(labBtn); col.AddChild(summonBtn); col.AddChild(modeBtn); col.AddChild(setBtn);
        box.AddChild(col);
        canvas.AddChild(box);
        _titlePanel = box;
    }

    private void BuildTeamSelectUi(CanvasLayer canvas)
    {
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(680, 460) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakeReliquaryPanel());
        var rootCol = new VBoxContainer();
        rootCol.AddThemeConstantOverride("separation", 10);

        var head = new Label { Text = $"{_reg.GetString("team.heading")} — {_reg.GetString("team.subtitle")}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        head.AddThemeFontSizeOverride("font_size", 18);
        rootCol.AddChild(head);

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(640, 290) };
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 8);

        foreach (FrameDef frame in _reg.FramesById.Values)
        {
            CreatureInstance sample = GenomeModel.CreateCreatureFromFrame($"box_{frame.Id}", frame.Id, _reg);
            Stats st = GenomeModel.ComputeCreatureStats(sample, _reg);
            ClassDef cls = _reg.ClassesById[frame.ClassId];
            string lore = frame.LoreKey != null ? _reg.GetString(frame.LoreKey) : "";

            Button btn = UiHelper.MakeButton($"{frame.Name} ({cls.Name}) | HP {(int)st.Hp} SPD {(int)st.Speed}\n{lore}",
                new Color("232936"), Color.FromHtml(cls.ColorHex), 12);
            btn.CustomMinimumSize = new Vector2(305, 64);
            AtlasTexture? port = UiHelper.LoadIdlePortrait(frame.Id);
            if (port != null) { btn.Icon = port; btn.ExpandIcon = true; }
            string fid = frame.Id;
            btn.Pressed += () => TogglePickFrame(fid);
            _frameButtons[fid] = btn;
            grid.AddChild(btn);
        }
        scroll.AddChild(grid);
        rootCol.AddChild(scroll);

        var diffRow = new HBoxContainer();
        diffRow.AddThemeConstantOverride("separation", 8);
        diffRow.AddChild(new Label { Text = _reg.GetString("team.difficulty") + ":" });
        foreach (AiTier tier in new[] { AiTier.Easy, AiTier.Normal, AiTier.Hard })
        {
            AiTier captured = tier;
            Button db = UiHelper.MakeButton(tier.ToString(), new Color("293040"), new Color("79849e"));
            db.Pressed += () => { _aiTier = captured; RefreshTeamSelectUi(); };
            _aiButtons[tier] = db;
            diffRow.AddChild(db);
        }
        rootCol.AddChild(diffRow);

        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 12);
        _teamCountLbl = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        Button backBtn = UiHelper.MakeButton(_reg.GetString("team.back"), new Color("3a2f36"), new Color("a37789"));
        backBtn.Pressed += ShowTitleScreen;
        _startBattleBtn = UiHelper.MakeButton(_reg.GetString("team.startBattle"), new Color("2e6f56"), new Color("8de0a8"));
        _startBattleBtn.Pressed += StartSelectedBattle;
        foot.AddChild(_teamCountLbl); foot.AddChild(backBtn); foot.AddChild(_startBattleBtn);
        rootCol.AddChild(foot);

        card.AddChild(rootCol);
        center.AddChild(card);
        canvas.AddChild(center);
        _teamPanel = center;
    }

    private void BuildBattleHudUi(CanvasLayer canvas)
    {
        var root = new VBoxContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.OffsetLeft = 14; root.OffsetTop = 12; root.OffsetRight = -14; root.OffsetBottom = -12;

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        _roundLbl = new Label(); _energyLbl = new Label(); _speedOrderLbl = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _speedBtn = UiHelper.MakeButton("Speed 1x", new Color("252c38"), new Color("7f91ad"));
        _speedBtn.Pressed += () => { _speedMult = _speedMult == 1 ? 2 : (_speedMult == 2 ? 3 : 1); _speedBtn.Text = $"Speed {_speedMult}x"; };
        _gridBtn = UiHelper.MakeButton("Grid: On", new Color("252c38"), new Color("7f91ad"));
        _gridBtn.Pressed += () => { _gridVisible = !_gridVisible; _gridBtn.Text = _gridVisible ? "Grid: On" : "Grid: Off"; _arena.SetGridVisible(_gridVisible); };
        Button camBtn = UiHelper.MakeButton("Camera", new Color("252c38"), new Color("7f91ad"));
        camBtn.Pressed += () => _arena.CycleCameraPreset();
        _modeBtn = UiHelper.MakeButton("HD Sheet", new Color("384359"), new Color("8ba7d9"));
        _modeBtn.Pressed += () =>
        {
            _hdSheetMode = !_hdSheetMode;
            _modeBtn.Text = _hdSheetMode ? "HD Sheet" : "6-Part Rig";
            foreach (var r in _rigs.Values) r.SetVisualMode(_hdSheetMode);
        };
        Button quitBtn = UiHelper.MakeButton(_reg.GetString("battle.quit"), new Color("4d2930"), new Color("d46a79"));
        quitBtn.Pressed += ShowTitleScreen;

        top.AddChild(_roundLbl); top.AddChild(_energyLbl); top.AddChild(_speedOrderLbl);
        top.AddChild(_speedBtn); top.AddChild(_gridBtn); top.AddChild(camBtn); top.AddChild(_modeBtn); top.AddChild(quitBtn);
        root.AddChild(top);

        root.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        var bottom = new PanelContainer();
        bottom.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("141820dd"), new Color("c9a255")));
        var bCol = new VBoxContainer();
        bCol.AddThemeConstantOverride("separation", 6);
        _previewLbl = new Label { Text = _reg.GetString("battle.selectCard") };
        _targetsBox = new HBoxContainer(); _targetsBox.AddThemeConstantOverride("separation", 6);
        _handBox = new HBoxContainer(); _handBox.AddThemeConstantOverride("separation", 8);

        var actRow = new HBoxContainer();
        actRow.AddThemeConstantOverride("separation", 8);
        _undoBtn = UiHelper.MakeButton(_reg.GetString("battle.undo"), new Color("353b4a"), new Color("929cb3"));
        _undoBtn.Pressed += OnUndoPressed;
        _resolveBtn = UiHelper.MakeButton(_reg.GetString("battle.resolve"), new Color("2e6f56"), new Color("8de0a8"));
        _resolveBtn.Pressed += () => { _ = OnResolvePressed(); };
        actRow.AddChild(_undoBtn); actRow.AddChild(_resolveBtn);

        bCol.AddChild(_previewLbl); bCol.AddChild(_targetsBox); bCol.AddChild(_handBox); bCol.AddChild(actRow);
        bottom.AddChild(bCol);
        root.AddChild(bottom);

        canvas.AddChild(root);
        _battleHud = root;
    }

    private void BuildResultUi(CanvasLayer canvas)
    {
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(400, 220) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("171b24f6"), new Color("e8c468")));
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 10);
        _resultTitleLbl = new Label(); _resultTitleLbl.AddThemeFontSizeOverride("font_size", 24);
        _resultSummaryLbl = new Label();
        Button retry = UiHelper.MakeButton(_reg.GetString("result.retry"), new Color("2e6f56"), new Color("8de0a8"));
        retry.Pressed += StartSelectedBattle;
        Button sw = UiHelper.MakeButton(_reg.GetString("result.switchTeam"), new Color("384359"), new Color("8ba7d9"));
        sw.Pressed += OpenTeamSelect;
        Button q = UiHelper.MakeButton(_reg.GetString("result.quitTitle"), new Color("4d2930"), new Color("d46a79"));
        q.Pressed += ShowTitleScreen;
        col.AddChild(_resultTitleLbl); col.AddChild(_resultSummaryLbl); col.AddChild(retry); col.AddChild(sw); col.AddChild(q);
        card.AddChild(col);
        center.AddChild(card);
        canvas.AddChild(center);
        _resultPanel = center;
    }

    private void BuildSettingsUi(CanvasLayer canvas)
    {
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(360, 180) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("171b24f6"), new Color("c9a255")));
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 10);
        col.AddChild(new Label { Text = _reg.GetString("settings.heading") });
        var rm = new CheckButton { Text = _reg.GetString("settings.reducedMotion"), ButtonPressed = _save.Settings.ReducedMotion };
        rm.Toggled += on =>
        {
            _save.Settings.ReducedMotion = on;
            _arena.ReducedMotion = on;
            foreach (var r in _rigs.Values) r.SetReducedMotion(on);
            PersistSave();
        };
        Button close = UiHelper.MakeButton(_reg.GetString("settings.close"), new Color("384359"), new Color("8ba7d9"));
        close.Pressed += () => _settingsPanel.Visible = false;
        col.AddChild(rm); col.AddChild(close);
        card.AddChild(col);
        center.AddChild(card);
        canvas.AddChild(center);
        _settingsPanel = center;
    }

    private void ClearRigs()
    {
        foreach (var r in _rigs.Values) r.QueueFree();
        _rigs.Clear();
    }

    private void ShowTitleScreen()
    {
        _battle = null; _busy = false;
        _titlePanel.Visible = true; _teamPanel.Visible = false; _battleHud.Visible = false; _resultPanel.Visible = false;
        ClearRigs();
        string[] showcase = { "frame_bloom", "frame_gale", "frame_stone" };
        for (int i = 0; i < 3; i++)
        {
            CreatureInstance c = GenomeModel.CreateCreatureFromFrame($"title_{i}", showcase[i], _reg);
            var (gx, gy) = i < 2 ? PlayerSlots[i] : EnemySlots[0];
            SpawnRig(c, i < 2 ? "player" : "enemy", gx, gy, i);
        }
        _arena.ResetFocus();
        _arena.UpdateTacticalHighlights(Array.Empty<(int, int)>(), Array.Empty<(int, int)>(), null);
    }

    private void OpenTeamSelect()
    {
        _titlePanel.Visible = false; _teamPanel.Visible = true; _battleHud.Visible = false; _resultPanel.Visible = false;
        if (_selectedFrames.Count == 0)
            _selectedFrames.AddRange(new[] { "frame_bloom", "frame_gale", "frame_tide" });
        RefreshTeamSelectUi();
    }

    private void TogglePickFrame(string fid)
    {
        if (_selectedFrames.Contains(fid)) _selectedFrames.Remove(fid);
        else if (_selectedFrames.Count < 3) _selectedFrames.Add(fid);
        RefreshTeamSelectUi();
    }

    private void RefreshTeamSelectUi()
    {
        _teamCountLbl.Text = $"Selected: {_selectedFrames.Count} / 3";
        _startBattleBtn.Disabled = _selectedFrames.Count != 3;
        foreach (var kv in _frameButtons)
        {
            int idx = _selectedFrames.IndexOf(kv.Key);
            Color border = idx >= 0 ? new Color("ffde73") : new Color("4d5669");
            kv.Value.AddThemeStyleboxOverride("normal", UiHelper.MakePanelStyle(new Color(idx >= 0 ? "2d3d4a" : "232936"), border, 8));
        }
        foreach (var kv in _aiButtons)
        {
            bool active = kv.Key == _aiTier;
            kv.Value.AddThemeStyleboxOverride("normal", UiHelper.MakePanelStyle(new Color(active ? "2e6f56" : "293040"), new Color(active ? "8de0a8" : "79849e"), 8));
        }
    }

    private void StartSelectedBattle()
    {
        if (_selectedFrames.Count != 3) return;
        _battleCounter++;
        var playerTeam = _selectedFrames.Select((fid, i) => GenomeModel.CreateCreatureFromFrame($"p{i}", fid, _reg)).ToArray();
        var allFids = _reg.FramesById.Keys.ToArray();
        RngStream seedRng = RngStream.Create($"battle-ui:{_battleCounter}");
        var enemyTeam = Enumerable.Range(0, 3)
            .Select(i => GenomeModel.CreateCreatureFromFrame($"e{i}", seedRng.Pick(allFids), _reg)).ToArray();

        _battle = BattleEngine.CreateBattleState(playerTeam, enemyTeam, _reg, $"battle:{_battleCounter}");
        _selectedCardInstId = null; _selectedTargetUid = null; _busy = false;
        _titlePanel.Visible = false; _teamPanel.Visible = false; _resultPanel.Visible = false; _battleHud.Visible = true;
        RebuildBattleRigs(_battle);
        RefreshBattleHud();
    }

    private void SpawnRig(CreatureInstance c, string side, int gx, int gy, int slotIdx)
    {
        var rig = new ModularCreatureRig3D();
        _unitsRoot.AddChild(rig);
        rig.Setup(c, side, gx, gy, _reg, slotIdx, _hdSheetMode);
        rig.SetReducedMotion(_save.Settings.ReducedMotion);
        rig.UnitClicked += OnUnitClicked;
        _rigs[c.Uid] = rig;
    }

    private void RebuildBattleRigs(BattleState state)
    {
        ClearRigs();
        for (int i = 0; i < state.Player.Combatants.Count; i++)
        {
            var u = state.Player.Combatants[i];
            var (gx, gy) = PlayerSlots[Math.Min(i, PlayerSlots.Length - 1)];
            SpawnRig(GenomeModel.CreateCreatureFromFrame(u.Uid, u.FrameId, _reg), "player", gx, gy, i);
        }
        for (int i = 0; i < state.Enemy.Combatants.Count; i++)
        {
            var u = state.Enemy.Combatants[i];
            var (gx, gy) = EnemySlots[Math.Min(i, EnemySlots.Length - 1)];
            SpawnRig(GenomeModel.CreateCreatureFromFrame(u.Uid, u.FrameId, _reg), "enemy", gx, gy, i + 3);
        }
        SyncRigBars(state);
    }

    private void SyncRigBars(BattleState state)
    {
        foreach (var u in state.Player.Combatants)
            if (_rigs.TryGetValue(u.Uid, out var r)) r.UpdateBars(u.Hp, u.MaxHp, u.Shield, state.Player.LastStandRounds > 0);
        foreach (var u in state.Enemy.Combatants)
            if (_rigs.TryGetValue(u.Uid, out var r)) r.UpdateBars(u.Hp, u.MaxHp, u.Shield, state.Enemy.LastStandRounds > 0);
    }

    private void RefreshBattleHud()
    {
        if (_battle == null) return;
        _roundLbl.Text = $"Round {_battle.Round}";
        _energyLbl.Text = $"Energy {_battle.Player.Energy}/10";
        var order = _battle.Player.Combatants.Concat(_battle.Enemy.Combatants)
            .Where(u => u.Hp > 0).OrderByDescending(BattleDamage.GetEffectiveSpeed)
            .Select(u => u.Name.Split(' ')[0]).Take(4);
        _speedOrderLbl.Text = $"Speed: {string.Join(" > ", order)}";

        foreach (Node ch in _targetsBox.GetChildren()) ch.QueueFree();
        foreach (Node ch in _handBox.GetChildren()) ch.QueueFree();
        _highlightedUids.Clear();

        CardInstance? selCard = _battle.Player.Hand.FirstOrDefault(c => c.InstanceId == _selectedCardInstId);
        if (selCard != null)
        {
            var valid = BattleQueries.GetValidTargets(_battle, "player", selCard, _reg);
            foreach (var t in valid)
            {
                _highlightedUids.Add(t.Uid);
                string tid = t.Uid;
                Button tb = UiHelper.MakeButton($"Target: {t.Name} ({t.Hp} HP)", new Color("4a3821"), new Color("f2b84b"), 13);
                tb.Disabled = _busy;
                tb.Pressed += () => QueueSelectedCardOn(tid);
                _targetsBox.AddChild(tb);
            }
            if (valid.Count > 0)
            {
                CardDef cd = _reg.CardsById[selCard.CardId];
                BattleCombatant? actor = BattleQueries.FindCombatant(_battle, selCard.OwnerUid);
                EffectDef? dmgEff = cd.Effects.FirstOrDefault(e => e.Kind == "damage");
                _previewLbl.Text = (actor != null && dmgEff != null)
                    ? $"{cd.Name} -> {valid[0].Name}: ~{BattleDamage.ComputeDamagePreview(actor, valid[0], dmgEff.Value, cd.ClassId, _battle.Player, 1.0, _reg).FinalDamage} dmg"
                    : $"{cd.Name} -> {valid[0].Name}: support";
            }
        }
        else _previewLbl.Text = _reg.GetString("battle.selectCard");

        foreach (CardInstance ci in _battle.Player.Hand)
        {
            CardDef card = _reg.CardsById[ci.CardId];
            BattleCombatant? owner = BattleQueries.FindCombatant(_battle, ci.OwnerUid);
            bool canPlay = !_busy && owner != null && owner.Hp > 0 && _battle.Player.Energy >= card.Cost;
            string cid = ci.InstanceId;
            Button cb = UiHelper.MakeButton($"[{card.Cost}] {card.Name.Replace(" [PLACEHOLDER]", "")}\n{card.Reach.ToUpper()} · {owner?.Name ?? ""}",
                new Color(cid == _selectedCardInstId ? "354c6b" : "222834"), Color.FromHtml(_reg.ClassesById[card.ClassId].ColorHex), 12);
            cb.Disabled = !canPlay;
            cb.Pressed += () => { _selectedCardInstId = _selectedCardInstId == cid ? null : cid; RefreshBattleHud(); };
            _handBox.AddChild(cb);
        }

        _undoBtn.Disabled = _busy || _battle.Player.Queued.Count == 0;
        _resolveBtn.Disabled = _busy || _battle.Phase != "planning";

        var allyCoords = _battle.Player.Combatants.Where(u => u.Hp > 0 && _rigs.ContainsKey(u.Uid)).Select(u => _rigs[u.Uid].Coord);
        var tgtCoords = _highlightedUids.Where(_rigs.ContainsKey).Select(uid => _rigs[uid].Coord);
        (int, int)? selCoord = _selectedTargetUid != null && _rigs.TryGetValue(_selectedTargetUid, out var sr) ? sr.Coord : null;
        _arena.UpdateTacticalHighlights(allyCoords, tgtCoords, selCoord);
    }

    private void OnUnitClicked(string uid)
    {
        if (_busy || _battle == null || _selectedCardInstId == null) return;
        if (_highlightedUids.Contains(uid)) QueueSelectedCardOn(uid);
    }

    private void QueueSelectedCardOn(string targetUid)
    {
        if (_battle == null || _selectedCardInstId == null) return;
        _battle = BattleEngine.QueueCard(_battle, "player", _selectedCardInstId, targetUid, _reg);
        _selectedCardInstId = null; _selectedTargetUid = null;
        RefreshBattleHud();
    }

    private void OnUndoPressed()
    {
        if (_busy || _battle == null) return;
        _battle = BattleEngine.UndoLastQueued(_battle, "player", _reg);
        RefreshBattleHud();
    }

    private async Task OnResolvePressed()
    {
        if (_busy || _battle == null || _battle.Phase != "planning") return;
        _busy = true;
        int startLog = _battle.Log.Count;
        RngStream rng = RngStream.Deserialize(_battle.RngState);
        BattleState withEnemy = BattleAi.ApplyAiTurn(_battle, "enemy", _aiTier, _reg, rng);
        withEnemy.RngState = rng.Serialize();
        BattleState next = BattleEngine.ResolveRound(withEnemy, _reg);
        _battle = next;
        RefreshBattleHud();

        int stepMs = _save.Settings.ReducedMotion ? 0 : Math.Max(80, 340 / _speedMult);
        foreach (BattleLogEntry entry in next.Log.Skip(startLog))
        {
            if (!IsInsideTree() || _battle == null) return;
            await AnimateEntry(entry, stepMs);
        }

        SyncRigBars(next);
        _arena.ResetFocus();
        _busy = false;
        RefreshBattleHud();

        if (next.Phase == "ended")
        {
            bool won = next.Winner == "player";
            _save.Counters[won ? "wins" : "losses"] = _save.Counters.GetValueOrDefault(won ? "wins" : "losses", 0) + 1;
            if (won)
            {
                _save.Currencies.Coins += 25;
                _save.Currencies.Sigils += 2;
            }
            PersistSave();
            _resultTitleLbl.Text = _reg.GetString(won ? "result.victory" : "result.defeat");
            _resultSummaryLbl.Text = won
                ? $"Resolved in {next.Round} rounds ({_aiTier} AI). Earned +25 Coins, +2 Sigils!"
                : $"Resolved in {next.Round} rounds ({_aiTier} AI).";
            _resultPanel.Visible = true;
        }
    }

    private async Task AnimateEntry(BattleLogEntry e, int stepMs)
    {
        if (e.Kind == "cardPlayed" && e.ActorUid != null && _rigs.TryGetValue(e.ActorUid, out var actor))
        {
            bool dmg = _reg.CardsById.TryGetValue(e.CardId ?? "", out var cd) && cd.Effects.Exists(x => x.Kind == "damage");
            Vector3? tgtPos = e.TargetUid != null && _rigs.TryGetValue(e.TargetUid, out var tg) ? tg.Position : null;
            _arena.SetFocusTarget(actor.Position);
            await actor.PlayHopAction(tgtPos, dmg ? "attack" : "cast", stepMs);
        }
        else if (e.Kind == "damage" && e.TargetUid != null && _rigs.TryGetValue(e.TargetUid, out var tgt))
        {
            SpawnFloatLabel3D(tgt.Position, e.Crit ? $"-{e.Amount}!" : $"-{e.Amount}", e.Crit ? new Color("fde047") : new Color("ff6b6b"), stepMs);
            await tgt.PlayHitRecoil(stepMs);
        }
        else if ((e.Kind == "heal" || e.Kind == "shield") && e.TargetUid != null && _rigs.TryGetValue(e.TargetUid, out var ht))
        {
            ht.Impulse(-0.8f, 0.9f);
            ht.SpawnPixelBurst(e.Kind);
            SpawnFloatLabel3D(ht.Position, $"+{e.Amount}", e.Kind == "heal" ? new Color("6ee7b7") : new Color("7dd3fc"), stepMs);
        }
    }

    private void SpawnFloatLabel3D(Vector3 pos, string txt, Color col, int ms)
    {
        var lbl = new Label3D
        {
            Text = txt,
            Modulate = col,
            OutlineModulate = new Color("151820"),
            OutlineSize = 6,
            FontSize = 36,
            Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
            Position = pos + new Vector3(0, 1.55f, 0),
        };
        _unitsRoot.AddChild(lbl);
        if (ms <= 0) { lbl.QueueFree(); return; }
        Tween tw = CreateTween().SetParallel(true);
        tw.TweenProperty(lbl, "position:y", lbl.Position.Y + 0.65f, ms * 1.4f / 1000f);
        tw.TweenProperty(lbl, "modulate:a", 0f, ms * 1.4f / 1000f);
        tw.Finished += () => { if (IsInstanceValid(lbl)) lbl.QueueFree(); };
    }
}

