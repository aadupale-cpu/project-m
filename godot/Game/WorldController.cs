#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProjectMenagerie.Game;

/// <summary>
/// Phase 4 Open World MVP controller:
/// - Procedural 3D isometric diorama per map (Caravan Sanctuary, Mist Shrouds Ridge, Trial 1)
/// - Keyboard (WASD/Arrows + Enter/Space) + >=48dp mobile D-Pad & Interact touch buttons
/// - NPC flag-setting dialogue, resource node harvesting, in-world Shrine summoning,
///   roaming wild battles + Bond/Taming modal, Trial Boss encounter, 3 save slots + autosave.
/// </summary>
public partial class WorldController : Node
{
    private ContentRegistry _reg = null!;
    private SummonCatalog _summonCatalog = null!;
    private StoryBundle _story = null!;
    private EconomyConfig _econ = null!;
    private RegionCatalog _regions = null!;
    private Dictionary<string, string> _filStrings = new();
    private Dictionary<string, WorldMapDef> _maps = new();
    private SaveFile _save = null!;
    private WorldMapDef _currentMap = null!;
    private List<WildEntityState> _wilds = new();

    private Node3D _mapRoot = null!;
    private MeshInstance3D _playerPawn = null!;
    private Camera3D _cam = null!;
    private readonly Dictionary<string, MeshInstance3D> _wildPawns = new();

    private Label _hudLbl = null!;
    private Label _questObjLbl = null!;
    private Label _toastLbl = null!;
    private PanelContainer _emoteBubble = null!;
    private double _emoteTimer;
    private Control _dialoguePanel = null!;
    private Label _dlgSpeakerLbl = null!;
    private Label _dlgBodyLbl = null!;
    private VBoxContainer _dlgChoicesBox = null!;
    private Control _tamePanel = null!;
    private Label _tameInfoLbl = null!;
    private Control _slotsPanel = null!;
    private VBoxContainer _slotsBox = null!;
    private Control _journalPanel = null!;
    private VBoxContainer _journalBox = null!;
    private Control _cutscenePanel = null!;
    private Label _csSpeakerLbl = null!;
    private Label _csBodyLbl = null!;
    private Label _csMusicLbl = null!;
    private Control _campPanel = null!;
    private VBoxContainer _campBodyBox = null!;
    private string _campTab = "camp";
    private Control _travelPanel = null!;
    private VBoxContainer _travelBox = null!;
    private Control _settingsPanel = null!;
    private VBoxContainer _settingsBox = null!;
    private Control _tutorialPanel = null!;
    private Label _tutTitleLbl = null!;
    private Label _tutBodyLbl = null!;
    private int _tutStep;
    private SynthAudio _audio = null!;
    private SummonPanelController _summonPanel = null!;

    private CutsceneDef? _activeCutscene;
    private int _activeBeatIdx;
    private Vector3 _camOffset = Vector3.Zero;
    private string? _pendingCutsceneId;

    private WildEntityState? _pendingBondWild;
    private double _pendingBondHpRatio = 0.20;
    private double _autosaveTimer;

    public override void _Ready()
    {
        string dataDir = ProjectSettings.GlobalizePath("res://Data");
        _reg = ContentRegistry.LoadFromDirectory(dataDir);
        _summonCatalog = SummonEngine.LoadCatalog(Path.Combine(dataDir, "summon.json"));
        _story = StoryLoader.LoadAll(dataDir);
        _econ = EconomyLoader.Load(Path.Combine(dataDir, "economy", "economy.json"));
        _regions = EndgameLoader.LoadRegions(Path.Combine(dataDir, "story", "regions.json"));
        string filPath = Path.Combine(dataDir, "strings", "fil.json");
        if (File.Exists(filPath))
            _filStrings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(filPath)) ?? new();
        _maps = WorldValidator.LoadAndValidateAll(Path.Combine(dataDir, "world"));

        _save = SaveSlotManager.LoadOrCreate(SaveSlotManager.ActiveSlotId);
        EnsureStarterParty();
        if (!_maps.ContainsKey(_save.Player.MapId))
        {
            _save.Player.MapId = "region1_caravan";
            _save.Player.X = _maps["region1_caravan"].SpawnX;
            _save.Player.Y = _maps["region1_caravan"].SpawnY;
        }

        SetupEnvironmentAndCamera();
        _audio = new SynthAudio { Name = "SynthAudio" };
        AddChild(_audio);
        BuildHud();
        LoadMap(_save.Player.MapId);
        SyncAndCheckCutscenes();
        if (!QuestEngine.HasFlag(_save, "tutorial_completed"))
            StartTutorial();
    }

    public override void _Process(double delta)
    {
        _save.PlaytimeSec += delta;
        _autosaveTimer += delta;
        if (_autosaveTimer >= 60.0)
        {
            _autosaveTimer = 0.0;
            SaveSlotManager.SaveActiveAndAuto(_save);
        }
        if (_emoteTimer > 0.0)
        {
            _emoteTimer -= delta;
            if (_emoteTimer <= 0.0) _emoteBubble.Visible = false;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_dialoguePanel.Visible || _tamePanel.Visible || _slotsPanel.Visible || _summonPanel.Visible || _journalPanel.Visible || _cutscenePanel.Visible || _campPanel.Visible || _travelPanel.Visible || _settingsPanel.Visible || _tutorialPanel.Visible)
            return;
        if (@event is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode is Key.W or Key.Up) StepPlayer(0, -1);
            else if (k.Keycode is Key.S or Key.Down) StepPlayer(0, 1);
            else if (k.Keycode is Key.A or Key.Left) StepPlayer(-1, 0);
            else if (k.Keycode is Key.D or Key.Right) StepPlayer(1, 0);
            else if (k.Keycode is Key.E or Key.Space or Key.Enter) Interact();
        }
    }

    private void EnsureStarterParty()
    {
        if (_save.Party.Count == 0)
        {
            var starter = GenomeModel.CreateCreatureFromFrame("starter_tide", "frame_tide", _reg);
            _save.Party.Add(starter);
            _save.Box.Add(starter);
            SaveSlotManager.SaveActiveAndAuto(_save);
        }
    }

    private void SetupEnvironmentAndCamera()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("141923"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("9ab0c4"),
            AmbientLightEnergy = 0.85f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        var sun = new DirectionalLight3D { RotationDegrees = new Vector3(-50, 35, 0), LightEnergy = 1.15f };
        AddChild(sun);

        _cam = new Camera3D { Fov = 42f, Position = new Vector3(0, 10, 9) };
        AddChild(_cam);
        _mapRoot = new Node3D { Name = "MapRoot" };
        AddChild(_mapRoot);
    }

    private void BuildHud()
    {
        var canvas = new CanvasLayer { Name = "WorldUI" };
        AddChild(canvas);

        var topBar = new PanelContainer { Position = new Vector2(16, 16) };
        topBar.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151921e8"), new Color("c9a255")));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        _hudLbl = new Label { Text = "" };
        _hudLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        Button campBtn = UiHelper.MakeButton("Camp / Shop", new Color("2e6f56"), new Color("8de0a8"), 14);
        campBtn.CustomMinimumSize = new Vector2(116, 48);
        campBtn.Pressed += () => OpenCampModal("camp");
        Button travelBtn = UiHelper.MakeButton("Travel", new Color("2d3b4e"), new Color("c084fc"), 14);
        travelBtn.CustomMinimumSize = new Vector2(88, 48);
        travelBtn.Pressed += OpenTravelModal;
        Button journalBtn = UiHelper.MakeButton(Str("ui.journal.button", "Journal"), new Color("2d3b4e"), new Color("f9e6b3"), 14);
        journalBtn.CustomMinimumSize = new Vector2(96, 48);
        journalBtn.Pressed += OpenJournalModal;
        Button saveBtn = UiHelper.MakeButton("Save / Load", new Color("2d3b4e"), new Color("7dd3fc"), 14);
        saveBtn.CustomMinimumSize = new Vector2(110, 48);
        saveBtn.Pressed += OpenSlotsModal;
        Button setBtn = UiHelper.MakeButton("Settings", new Color("2d3b4e"), new Color("9de8c7"), 14);
        setBtn.CustomMinimumSize = new Vector2(92, 48);
        setBtn.Pressed += OpenSettingsModal;
        Button titleBtn = UiHelper.MakeButton("Title", new Color("3b2a2f"), new Color("d47474"), 14);
        titleBtn.CustomMinimumSize = new Vector2(80, 48);
        titleBtn.Pressed += () =>
        {
            SaveSlotManager.SaveActiveAndAuto(_save);
            GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
        };
        row.AddChild(_hudLbl);
        row.AddChild(campBtn);
        row.AddChild(travelBtn);
        row.AddChild(journalBtn);
        row.AddChild(saveBtn);
        row.AddChild(setBtn);
        row.AddChild(titleBtn);
        topBar.AddChild(row);
        canvas.AddChild(topBar);

        _questObjLbl = new Label { Position = new Vector2(20, 74), Text = "" };
        _questObjLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        canvas.AddChild(_questObjLbl);

        _toastLbl = new Label { Position = new Vector2(20, 98), Text = "WASD/Arrows: Move  ·  E/Space: Interact" };
        _toastLbl.AddThemeColorOverride("font_color", UiHelper.VitalSage);
        canvas.AddChild(_toastLbl);

        _emoteBubble = UiHelper.MakeEmoteBubble("[?] Ready", UiHelper.BrassGold);
        _emoteBubble.Position = new Vector2(20, 124);
        canvas.AddChild(_emoteBubble);

        // Mobile >=48dp touch controls
        var dpad = new GridContainer { Columns = 3, Position = new Vector2(20, 520) };
        dpad.AddChild(new Control { CustomMinimumSize = new Vector2(52, 52) });
        Button up = UiHelper.MakeButton("▲", new Color("222836"), new Color("8ba7d9")); up.CustomMinimumSize = new Vector2(52, 52); up.Pressed += () => StepPlayer(0, -1); dpad.AddChild(up);
        dpad.AddChild(new Control { CustomMinimumSize = new Vector2(52, 52) });
        Button lf = UiHelper.MakeButton("◀", new Color("222836"), new Color("8ba7d9")); lf.CustomMinimumSize = new Vector2(52, 52); lf.Pressed += () => StepPlayer(-1, 0); dpad.AddChild(lf);
        Button dn = UiHelper.MakeButton("▼", new Color("222836"), new Color("8ba7d9")); dn.CustomMinimumSize = new Vector2(52, 52); dn.Pressed += () => StepPlayer(0, 1); dpad.AddChild(dn);
        Button rt = UiHelper.MakeButton("▶", new Color("222836"), new Color("8ba7d9")); rt.CustomMinimumSize = new Vector2(52, 52); rt.Pressed += () => StepPlayer(1, 0); dpad.AddChild(rt);
        canvas.AddChild(dpad);

        Button actBtn = UiHelper.MakeButton("Interact", new Color("2e6f56"), new Color("8de0a8"), 16);
        actBtn.Position = new Vector2(210, 574);
        actBtn.CustomMinimumSize = new Vector2(110, 52);
        actBtn.Pressed += Interact;
        canvas.AddChild(actBtn);

        BuildDialoguePanel(canvas);
        BuildTamePanel(canvas);
        BuildSlotsPanel(canvas);
        BuildJournalPanel(canvas);
        BuildCutscenePanel(canvas);
        BuildCampPanel(canvas);
        BuildTravelPanel(canvas);
        BuildSettingsPanel(canvas);
        BuildTutorialPanel(canvas);

        _summonPanel = new SummonPanelController { Name = "WorldSummonPanel" };
        _summonPanel.Initialize(_save, _summonCatalog, _reg, () =>
        {
            SaveSlotManager.SaveActiveAndAuto(_save);
            RefreshHud();
        });
        canvas.AddChild(_summonPanel);
    }

    private void BuildDialoguePanel(CanvasLayer canvas)
    {
        _dialoguePanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(560, 240) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("c9a255")));
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 10);
        _dlgSpeakerLbl = new Label { Text = "" }; _dlgSpeakerLbl.AddThemeFontSizeOverride("font_size", 18); _dlgSpeakerLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        _dlgBodyLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _dlgChoicesBox = new VBoxContainer(); _dlgChoicesBox.AddThemeConstantOverride("separation", 6);
        Button close = UiHelper.MakeButton("Leave", new Color("3b2a2f"), new Color("d47474")); close.Pressed += () => _dialoguePanel.Visible = false;
        box.AddChild(_dlgSpeakerLbl); box.AddChild(_dlgBodyLbl); box.AddChild(_dlgChoicesBox); box.AddChild(close);
        card.AddChild(box);
        _dialoguePanel.AddChild(card);
        canvas.AddChild(_dialoguePanel);
    }

    private void BuildTamePanel(CanvasLayer canvas)
    {
        _tamePanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(460, 220) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("8de0a8")));
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 10);
        _tameInfoLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
        Button bond = UiHelper.MakeButton("Attempt Bond", new Color("2e6f56"), new Color("8de0a8")); bond.Pressed += () => DoBond(0);
        Button bait = UiHelper.MakeButton("Bait (-10 Coins)", new Color("5a4424"), new Color("f5cf73")); bait.Pressed += () => DoBond(1);
        Button rel = UiHelper.MakeButton("Release", new Color("3b2a2f"), new Color("d47474")); rel.Pressed += () => { _tamePanel.Visible = false; _pendingBondWild = null; };
        row.AddChild(bond); row.AddChild(bait); row.AddChild(rel);
        box.AddChild(_tameInfoLbl); box.AddChild(row);
        card.AddChild(box);
        _tamePanel.AddChild(card);
        canvas.AddChild(_tamePanel);
    }

    private void BuildSlotsPanel(CanvasLayer canvas)
    {
        _slotsPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(640, 360) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("7dd3fc")));
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 8);
        var hdr = new Label { Text = "Save Slots & Autosave" }; hdr.AddThemeFontSizeOverride("font_size", 18);
        _slotsBox = new VBoxContainer(); _slotsBox.AddThemeConstantOverride("separation", 6);
        Button close = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474")); close.Pressed += () => _slotsPanel.Visible = false;
        box.AddChild(hdr); box.AddChild(_slotsBox); box.AddChild(close);
        card.AddChild(box);
        _slotsPanel.AddChild(card);
        canvas.AddChild(_slotsPanel);
    }

    private void LoadMap(string mapId)
    {
        _currentMap = _maps[mapId];
        _wilds = WorldEngine.CreateWildStates(_currentMap);
        foreach (Node ch in _mapRoot.GetChildren()) ch.QueueFree();
        _wildPawns.Clear();

        for (int y = 0; y < _currentMap.Height; y++)
        {
            for (int x = 0; x < _currentMap.Width; x++)
            {
                char ch = _currentMap.Rows[y][x];
                Color col = ch switch
                {
                    '#' => new Color("2f3644"),
                    ',' => new Color("6e6250"),
                    'g' => new Color("396b47"),
                    'r' => new Color("626875"),
                    '~' => new Color("244c6e"),
                    'S' => new Color("6c5299"),
                    'P' => new Color("38807a"),
                    'B' => new Color("822e3c"),
                    'N' => new Color("8f7332"),
                    _ => new Color("3d4552"),
                };
                float h = ch == '#' ? 1.1f : 0.25f;
                var tile = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.94f, h, 0.94f) },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = col },
                    Position = new Vector3(x, h * 0.5f - 0.25f, y),
                };
                _mapRoot.AddChild(tile);
            }
        }

        foreach (WorldNpcDef npc in _currentMap.Npcs)
            SpawnPawn($"npc_{npc.Id}", npc.X, npc.Y, new Color("f5cf73"), 0.85f);
        foreach (WildEntityState w in _wilds)
            _wildPawns[w.Uid] = SpawnPawn(w.Uid, w.X, w.Y, new Color("f87171"), 0.65f);

        _playerPawn = SpawnPawn("PlayerPawn", _save.Player.X, _save.Player.Y, new Color("60a5fa"), 0.95f);
        RefreshHud();
    }

    private MeshInstance3D SpawnPawn(string name, int x, int y, Color col, float h)
    {
        var m = new MeshInstance3D
        {
            Name = name,
            Mesh = new BoxMesh { Size = new Vector3(0.55f, h, 0.55f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = col },
            Position = new Vector3(x, h * 0.5f, y),
        };
        _mapRoot.AddChild(m);
        return m;
    }

    private void StepPlayer(int dx, int dy)
    {
        MoveResult res = WorldEngine.TryMove(_currentMap, _save, _wilds, dx, dy);
        if (!res.Moved) return;

        EconomyEngine.AdvanceClockSteps(_save, 1, _econ);
        List<CreatureInstance> hatched = EconomyEngine.AdvanceEggSteps(_save, 1, _reg);
        if (hatched.Count > 0)
        {
            _toastLbl.Text = $"Egg hatched! {hatched[0].Genome.FrameId} joined your Box!";
            _audio.PlayHatch((float)_save.Settings.MasterVolume);
        }

        if (res.PortalTriggered != null)
        {
            SaveSlotManager.SaveActiveAndAuto(_save);
            _toastLbl.Text = res.PortalTriggered.Label;
            LoadMap(_save.Player.MapId);
            return;
        }

        _playerPawn.Position = new Vector3(_save.Player.X, 0.48f, _save.Player.Y);
        foreach (WildEntityState w in _wilds)
        {
            if (_wildPawns.TryGetValue(w.Uid, out var wp))
            {
                wp.Visible = !w.Defeated;
                wp.Position = new Vector3(w.X, 0.32f, w.Y);
            }
        }
        RefreshHud();

        if (res.EncounteredWild != null)
            ResolveWildBattle(res.EncounteredWild);
    }

    private void Interact()
    {
        WorldInteraction? hit = WorldEngine.FindInteraction(_currentMap, _save);
        if (hit == null) { _toastLbl.Text = "Nothing nearby to interact with."; return; }

        if (hit.Kind == "npc" && hit.Npc != null) { _audio.PlayTap((float)_save.Settings.MasterVolume); ShowEmote($"{UiHelper.Icon("quest")} {hit.Npc.Name}", UiHelper.BrassGold); OpenNpcDialogue(hit.Npc); }
        else if (hit.Kind == "shrine") { _audio.PlaySummon((float)_save.Settings.MasterVolume); ShowEmote($"{UiHelper.Icon("shrine")} Shrine", UiHelper.SutureTeal); _summonPanel.OpenPanel(); }
        else if (hit.Kind == "node" && hit.Node != null)
        {
            if (WorldEngine.HarvestResourceNode(_save, hit.Node))
            {
                if (_currentMap.Id == "region1_route")
                    _save.Counters["ch1_ridge_actions"] = QuestEngine.GetCounter(_save, "ch1_ridge_actions") + 1;
                ShowEmote($"{UiHelper.Icon("coins")} +{hit.Node.Amount}", UiHelper.VitalSage);
                _toastLbl.Text = $"Harvested +{hit.Node.Amount} {hit.Node.Currency}!";
                SyncAndCheckCutscenes();
                SaveSlotManager.SaveActiveAndAuto(_save);
                RefreshHud();
            }
        }
        else if (hit.Kind == "boss" && hit.Boss != null) { ShowEmote($"{UiHelper.Icon("boss")} {hit.Boss.Name}", UiHelper.TaintCrimson); ResolveBossBattle(hit.Boss); }
    }

    private void OpenNpcDialogue(WorldNpcDef npc)
    {
        DialogueGraphDef? graph = DialogueEngine.GetGraphForNpc(_story, npc.Id);
        if (graph != null)
        {
            OpenDialogueGraph(graph);
            return;
        }
        _dlgSpeakerLbl.Text = npc.Name;
        _dlgBodyLbl.Text = npc.Greeting;
        foreach (Node ch in _dlgChoicesBox.GetChildren()) ch.QueueFree();
        foreach (DialogueChoiceDef c in npc.Choices)
        {
            DialogueChoiceDef choice = c;
            Button btn = UiHelper.MakeButton(choice.Text, new Color("222836"), new Color("8ba7d9"), 13);
            btn.Pressed += () =>
            {
                _save.Flags[choice.FlagKey] = true;
                _dlgBodyLbl.Text = choice.Reply;
                SyncAndCheckCutscenes();
                SaveSlotManager.SaveActiveAndAuto(_save);
            };
            _dlgChoicesBox.AddChild(btn);
        }
        _dialoguePanel.Visible = true;
    }

    private void OpenDialogueGraph(DialogueGraphDef graph)
    {
        DialogueNodeDef? entry = DialogueEngine.GetNode(graph, graph.EntryNodeId);
        if (entry == null) return;
        DialogueEngine.ApplyNodeEffects(_save, entry);
        _pendingCutsceneId = entry.TriggerCutsceneId;
        ShowDialogueNode(graph, entry);
    }

    private void ShowDialogueNode(DialogueGraphDef graph, DialogueNodeDef node)
    {
        _dlgSpeakerLbl.Text = Str(node.SpeakerKey, node.SpeakerKey);
        _dlgBodyLbl.Text = Str(node.TextKey, node.TextKey);
        foreach (Node ch in _dlgChoicesBox.GetChildren()) ch.QueueFree();

        foreach (DialogueChoiceGraphDef c in DialogueEngine.GetAvailableChoices(_save, node))
        {
            DialogueChoiceGraphDef choice = c;
            Button btn = UiHelper.MakeButton(Str(choice.TextKey, choice.TextKey), new Color("222836"), new Color("8ba7d9"), 13);
            btn.CustomMinimumSize = new Vector2(0, 48);
            btn.Pressed += () =>
            {
                (DialogueNodeDef? next, string? csId) = DialogueEngine.SelectChoice(_save, graph, choice);
                if (!string.IsNullOrEmpty(csId)) _pendingCutsceneId = csId;
                QuestEngine.SyncQuests(_save, _story);
                SaveSlotManager.SaveActiveAndAuto(_save);
                RefreshHud();

                if (next != null)
                {
                    ShowDialogueNode(graph, next);
                }
                else
                {
                    _dialoguePanel.Visible = false;
                    SyncAndCheckCutscenes();
                }
            };
            _dlgChoicesBox.AddChild(btn);
        }
        _dialoguePanel.Visible = true;
    }

    private void ResolveWildBattle(WildEntityState wild)
    {
        var enemy = GenomeModel.CreateCreatureFromFrame($"wild_{wild.Uid}", wild.FrameId, _reg);
        enemy.Level = wild.Level;
        BattleState res = BattleAi.RunAutoBattle(_save.Party.Take(3).ToArray(), new[] { enemy }, _reg, $"world:{_save.Rng.Battle}:{wild.Uid}", AiTier.Normal, AiTier.Normal);
        if (res.Winner == "player")
        {
            _save.Currencies.Coins += 15;
            _save.Currencies.Sigils += 1;
            EconomyEngine.AwardPartyXp(_save, _econ.XpRewards.WildBattle, wild.Level, _econ);
            int fragSigils = EconomyEngine.AwardWildBattleFragments(_save, _econ);
            if (_currentMap.Id == "region1_route")
                _save.Counters["ch1_ridge_actions"] = QuestEngine.GetCounter(_save, "ch1_ridge_actions") + 1;
            SyncAndCheckCutscenes();
            SaveSlotManager.SaveActiveAndAuto(_save);
            _pendingBondWild = wild;
            _pendingBondHpRatio = 0.20;
            string fragNote = fragSigils > 0 ? $" (+{fragSigils} Fragment Sigil!)" : "";
            _tameInfoLbl.Text = $"Victory vs Lv.{wild.Level} {wild.FrameId} ({wild.Rarity})!\nEarned +15 Coins, +1 Sigil{fragNote}. Attempt Bond?";
            _tamePanel.Visible = true;
        }
        else
        {
            _toastLbl.Text = $"Defeated by {wild.FrameId} — retreated to spawn.";
            _save.Player.X = _currentMap.SpawnX;
            _save.Player.Y = _currentMap.SpawnY;
            _playerPawn.Position = new Vector3(_save.Player.X, 0.48f, _save.Player.Y);
        }
        RefreshHud();
    }

    private void DoBond(int baitTier)
    {
        if (_pendingBondWild == null) return;
        BondOutcome outc = TamingEngine.AttemptBond(_save, _pendingBondWild, _pendingBondHpRatio, baitTier, _reg);
        _toastLbl.Text = outc.Message;
        if (outc.Success && _wildPawns.TryGetValue(_pendingBondWild.Uid, out var wp))
            wp.Visible = false;
        SaveSlotManager.SaveActiveAndAuto(_save);
        _tamePanel.Visible = false;
        _pendingBondWild = null;
        RefreshHud();
    }

    private void ResolveBossBattle(TrialBossDef boss)
    {
        var enemies = boss.FrameIds.Select((fid, i) => GenomeModel.CreateCreatureFromFrame($"boss_{i}_{fid}", fid, _reg)).ToArray();
        BattleState res = BattleAi.RunAutoBattle(_save.Party.Take(3).ToArray(), enemies, _reg, $"boss:{boss.Id}", AiTier.Normal, AiTier.Hard);
        if (res.Winner == "player")
        {
            _audio.PlayVictory((float)_save.Settings.MasterVolume);
            _save.Flags[boss.ClearFlag] = true;
            _save.Currencies.Coins += boss.RewardCoins;
            _save.Currencies.Sigils += boss.RewardSigils;
            EconomyEngine.AwardPartyXp(_save, _econ.XpRewards.BossBattle, 5, _econ);
            QuestEngine.SyncQuests(_save, _story);
            SaveSlotManager.SaveActiveAndAuto(_save);
            _toastLbl.Text = $"Trial 1 Cleared! +{boss.RewardCoins} Coins, +{boss.RewardSigils} Sigils!";
            DialogueGraphDef? dilemma = DialogueEngine.GetGraphForNpc(_story, boss.Id);
            if (dilemma != null && !QuestEngine.HasFlag(_save, "ch1_dilemma_resolved"))
                OpenDialogueGraph(dilemma);
            else
                SyncAndCheckCutscenes();
        }
        else
        {
            _toastLbl.Text = $"{boss.Name} repelled your squad. Summon or tame to power up!";
        }
        RefreshHud();
    }

    private void OpenSlotsModal()
    {
        foreach (Node ch in _slotsBox.GetChildren()) ch.QueueFree();
        foreach (SaveSlotSummary s in SaveSlotManager.ListSummaries())
        {
            string sid = s.SlotId;
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
            string desc = s.Exists ? $"{sid}: {s.MapId} | Party:{s.PartyCount} Box:{s.BoxCount} | {s.Coins}c {s.Sigils}s" : $"{sid}: [Empty]";
            row.AddChild(new Label { Text = desc, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            if (sid != "autosave")
            {
                Button sv = UiHelper.MakeButton("Save", new Color("2e6f56"), new Color("8de0a8"), 12);
                sv.Pressed += () => { SaveSlotManager.ActiveSlotId = sid; SaveSlotManager.SaveToSlot(sid, _save); OpenSlotsModal(); };
                row.AddChild(sv);
            }
            Button ld = UiHelper.MakeButton("Load", new Color("2d3b4e"), new Color("7dd3fc"), 12);
            ld.Disabled = !s.Exists;
            ld.Pressed += () =>
            {
                _save = SaveSlotManager.LoadOrCreate(sid);
                _slotsPanel.Visible = false;
                LoadMap(_save.Player.MapId);
            };
            row.AddChild(ld);
            _slotsBox.AddChild(row);
        }
        _slotsPanel.Visible = true;
    }

    private void BuildJournalPanel(CanvasLayer canvas)
    {
        _journalPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(620, 380) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("f9e6b3")));
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 8);
        var hdr = new Label { Text = Str("ui.journal.title", "Quest Journal") }; hdr.AddThemeFontSizeOverride("font_size", 18);
        _journalBox = new VBoxContainer(); _journalBox.AddThemeConstantOverride("separation", 6);
        Button close = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474"));
        close.CustomMinimumSize = new Vector2(0, 48);
        close.Pressed += () => _journalPanel.Visible = false;
        box.AddChild(hdr); box.AddChild(_journalBox); box.AddChild(close);
        card.AddChild(box);
        _journalPanel.AddChild(card);
        canvas.AddChild(_journalPanel);
    }

    private void OpenJournalModal()
    {
        foreach (Node ch in _journalBox.GetChildren()) ch.QueueFree();
        List<QuestJournalEntry> entries = QuestEngine.SyncQuests(_save, _story);
        if (entries.Count == 0)
        {
            _journalBox.AddChild(new Label { Text = Str("ui.journal.none", "No active quests.") });
        }
        else
        {
            foreach (QuestJournalEntry e in entries)
            {
                string title = Str(e.TitleKey, e.QuestId);
                string obj = Str(e.CurrentObjectiveKey, e.CurrentObjectiveKey);
                string tag = e.Status == "completed" ? "[DONE]" : $"[{e.CurrentStepIndex}/{e.TotalSteps}]";
                var lbl = new Label { Text = $"{tag} {title}\n  -> {obj}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
                lbl.AddThemeColorOverride("font_color", e.Status == "completed" ? new Color("9de8c7") : new Color("f9e6b3"));
                _journalBox.AddChild(lbl);
            }
        }
        string activeFlags = string.Join(", ", _save.Flags.Where(kv => kv.Value && !kv.Key.StartsWith("quest_reward_")).Select(kv => kv.Key));
        var flagLbl = new Label { Text = $"Flags: {(string.IsNullOrEmpty(activeFlags) ? "none" : activeFlags)}", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        flagLbl.AddThemeColorOverride("font_color", new Color("9ab0c4"));
        _journalBox.AddChild(flagLbl);
        _journalPanel.Visible = true;
    }

    private void BuildCutscenePanel(CanvasLayer canvas)
    {
        _cutscenePanel = new Control { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var topBar = new ColorRect { AnchorRight = 1, CustomMinimumSize = new Vector2(0, 68), Color = new Color("07090ee8") };
        var botBar = new PanelContainer { AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = -165 };
        botBar.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("0b0f18f4"), new Color("c9a255")));

        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 8);
        var topRow = new HBoxContainer(); topRow.AddThemeConstantOverride("separation", 12);
        _csSpeakerLbl = new Label { Text = "", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _csSpeakerLbl.AddThemeFontSizeOverride("font_size", 17);
        _csSpeakerLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        _csMusicLbl = new Label { Text = "" };
        _csMusicLbl.AddThemeColorOverride("font_color", new Color("9ab0c4"));
        topRow.AddChild(_csSpeakerLbl);
        topRow.AddChild(_csMusicLbl);

        _csBodyLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        var btnRow = new HBoxContainer(); btnRow.AddThemeConstantOverride("separation", 10);
        Button nextBtn = UiHelper.MakeButton("Next", new Color("2e6f56"), new Color("8de0a8"), 14);
        nextBtn.CustomMinimumSize = new Vector2(110, 48);
        nextBtn.Pressed += AdvanceCutsceneBeat;
        Button skipBtn = UiHelper.MakeButton("Skip", new Color("3b2a2f"), new Color("d47474"), 14);
        skipBtn.CustomMinimumSize = new Vector2(96, 48);
        skipBtn.Pressed += FinishCutscene;
        btnRow.AddChild(nextBtn);
        btnRow.AddChild(skipBtn);

        box.AddChild(topRow);
        box.AddChild(_csBodyLbl);
        box.AddChild(btnRow);
        botBar.AddChild(box);
        _cutscenePanel.AddChild(topBar);
        _cutscenePanel.AddChild(botBar);
        canvas.AddChild(_cutscenePanel);
    }

    private void SyncAndCheckCutscenes()
    {
        QuestEngine.SyncQuests(_save, _story);
        if (_cutscenePanel.Visible) return;

        CutsceneDef? cs = null;
        if (!string.IsNullOrEmpty(_pendingCutsceneId))
        {
            cs = CutsceneEngine.GetCutsceneById(_story, _pendingCutsceneId);
            _pendingCutsceneId = null;
            if (cs != null && QuestEngine.HasFlag(_save, cs.SeenFlag)) cs = null;
        }
        cs ??= CutsceneEngine.FindPendingCutscene(_save, _story);
        if (cs != null) StartCutscene(cs);
        RefreshHud();
    }

    private void StartCutscene(CutsceneDef cs)
    {
        _activeCutscene = cs;
        _activeBeatIdx = 0;
        _cutscenePanel.Visible = true;
        ShowCutsceneBeat();
    }

    private void ShowCutsceneBeat()
    {
        if (_activeCutscene == null || _activeBeatIdx >= _activeCutscene.Beats.Count)
        {
            FinishCutscene();
            return;
        }
        CutsceneBeatDef b = _activeCutscene.Beats[_activeBeatIdx];
        _csSpeakerLbl.Text = Str(b.SpeakerKey, b.SpeakerKey);
        _csBodyLbl.Text = Str(b.TextKey, b.TextKey);
        _csMusicLbl.Text = string.IsNullOrEmpty(b.MusicCue) ? "" : $"[Music: {b.MusicCue}]";
        _camOffset = new Vector3(b.CameraOffsetX, b.CameraOffsetY, b.CameraOffsetZ);
        RefreshHud();
    }

    private void AdvanceCutsceneBeat()
    {
        _activeBeatIdx++;
        ShowCutsceneBeat();
    }

    private void FinishCutscene()
    {
        if (_activeCutscene != null)
        {
            CutsceneEngine.MarkSeen(_save, _activeCutscene);
            SaveSlotManager.SaveActiveAndAuto(_save);
        }
        _activeCutscene = null;
        _camOffset = Vector3.Zero;
        _cutscenePanel.Visible = false;
        RefreshHud();
    }

    private void BuildCampPanel(CanvasLayer canvas)
    {
        _campPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(660, 420) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("8de0a8")));
        var root = new VBoxContainer(); root.AddThemeConstantOverride("separation", 8);

        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 8);
        Button tCamp = UiHelper.MakeButton("Camp", new Color("2e6f56"), new Color("8de0a8"), 13); tCamp.CustomMinimumSize = new Vector2(100, 48); tCamp.Pressed += () => OpenCampModal("camp");
        Button tRefit = UiHelper.MakeButton("Refit & Fusion", new Color("2d3b4e"), new Color("7dd3fc"), 13); tRefit.CustomMinimumSize = new Vector2(140, 48); tRefit.Pressed += () => OpenCampModal("refit");
        Button tShop = UiHelper.MakeButton("Shop", new Color("5a4424"), new Color("f5cf73"), 13); tShop.CustomMinimumSize = new Vector2(100, 48); tShop.Pressed += () => OpenCampModal("shop");
        tabs.AddChild(tCamp); tabs.AddChild(tRefit); tabs.AddChild(tShop);

        _campBodyBox = new VBoxContainer(); _campBodyBox.AddThemeConstantOverride("separation", 6);
        Button close = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474"));
        close.CustomMinimumSize = new Vector2(0, 48);
        close.Pressed += () => _campPanel.Visible = false;

        root.AddChild(tabs); root.AddChild(_campBodyBox); root.AddChild(close);
        card.AddChild(root);
        _campPanel.AddChild(card);
        canvas.AddChild(_campPanel);
    }

    private void OpenCampModal(string tab)
    {
        _campTab = tab;
        foreach (Node ch in _campBodyBox.GetChildren()) ch.QueueFree();

        if (_campTab == "camp")
        {
            int hh = _save.Clock.Minute / 60;
            int mm = _save.Clock.Minute % 60;
            _campBodyBox.AddChild(new Label { Text = $"In-Game Clock: Day {_save.Clock.Day}, {hh:D2}:{mm:D2}  |  Eggs: {_save.Eggs.Count}" });
            foreach (EggInstance egg in _save.Eggs)
                _campBodyBox.AddChild(new Label { Text = $"  Egg {egg.Genome.FrameId}: {egg.StepsRemaining}/{egg.TotalSteps} steps left" });
            foreach (CreatureInstance c in _save.Party)
                _campBodyBox.AddChild(new Label { Text = $"  {c.Genome.FrameId} Lv.{c.Level} (XP {c.Xp}/{EconomyEngine.XpToNextLevel(_econ, c.Level)})" });

            Button restBtn = UiHelper.MakeButton("Camp Rest (+1 Daily Sigil, Next Morning)", new Color("2e6f56"), new Color("8de0a8"), 13);
            restBtn.CustomMinimumSize = new Vector2(0, 48);
            restBtn.Pressed += () =>
            {
                (int sigils, int newDay) = EconomyEngine.CampRest(_save, _econ);
                _toastLbl.Text = sigils > 0 ? $"Rested to Day {newDay}! +{sigils} Sigil." : $"Rested to Day {newDay}.";
                SaveSlotManager.SaveActiveAndAuto(_save);
                RefreshHud();
                OpenCampModal("camp");
            };
            _campBodyBox.AddChild(restBtn);
        }
        else if (_campTab == "refit")
        {
            CreatureInstance lead = _save.Party[0];
            _campBodyBox.AddChild(new Label { Text = $"Lead: {lead.Genome.FrameId} | Spare Parts: {_save.PartInventory.Values.Sum()} | Box: {_save.Box.Count}" });

            foreach (var kv in _save.PartInventory.Take(3))
            {
                string pid = kv.Key;
                if (_reg.PartsById.TryGetValue(pid, out PartDef? pDef))
                {
                    Button swapBtn = UiHelper.MakeButton($"Equip {pDef.Name} ({pDef.Slot}) x{kv.Value}", new Color("2d3b4e"), new Color("7dd3fc"), 12);
                    swapBtn.CustomMinimumSize = new Vector2(0, 48);
                    swapBtn.Pressed += () =>
                    {
                        EconomyEngine.SwapPart(_save, lead, pDef.Slot, pid, _reg, out string msg);
                        _toastLbl.Text = msg;
                        SaveSlotManager.SaveActiveAndAuto(_save);
                        OpenCampModal("refit");
                    };
                    _campBodyBox.AddChild(swapBtn);
                }
            }

            if (_save.Box.Count >= 2)
            {
                Button fuseBtn = UiHelper.MakeButton($"Fuse {_save.Box[0].Genome.FrameId} + {_save.Box[1].Genome.FrameId} ({_econ.Fusion.CoinCost}c, {_econ.Fusion.EssenceCost} Ess)", new Color("6c5299"), new Color("e9d5ff"), 12);
                fuseBtn.CustomMinimumSize = new Vector2(0, 48);
                fuseBtn.Pressed += () =>
                {
                    EconomyEngine.FuseToEgg(_save, _save.Box[0], _save.Box[1], _reg, _econ, out _, out string msg);
                    _toastLbl.Text = msg;
                    SaveSlotManager.SaveActiveAndAuto(_save);
                    RefreshHud();
                    OpenCampModal("refit");
                };
                _campBodyBox.AddChild(fuseBtn);
            }

            if (_save.Box.Count > 1)
            {
                CreatureInstance spare = _save.Box[^1];
                Button relBtn = UiHelper.MakeButton($"Release {spare.Genome.FrameId} for Essence", new Color("3b2a2f"), new Color("d47474"), 12);
                relBtn.CustomMinimumSize = new Vector2(0, 48);
                relBtn.Pressed += () =>
                {
                    EconomyEngine.ReleaseCreature(_save, spare.Uid, _reg, _econ, out _, out string msg);
                    _toastLbl.Text = msg;
                    SaveSlotManager.SaveActiveAndAuto(_save);
                    RefreshHud();
                    OpenCampModal("refit");
                };
                _campBodyBox.AddChild(relBtn);
            }
        }
        else if (_campTab == "shop")
        {
            foreach (ShopItemDef item in _econ.ShopItems)
            {
                ShopItemDef sItem = item;
                Button buyBtn = UiHelper.MakeButton($"{sItem.Name} — {sItem.Cost} {sItem.Currency}", new Color("5a4424"), new Color("f5cf73"), 13);
                buyBtn.CustomMinimumSize = new Vector2(0, 48);
                buyBtn.Pressed += () =>
                {
                    EconomyEngine.BuyShopItem(_save, _econ, sItem.Id, out string msg);
                    _toastLbl.Text = msg;
                    SaveSlotManager.SaveActiveAndAuto(_save);
                    RefreshHud();
                    OpenCampModal("shop");
                };
                _campBodyBox.AddChild(buyBtn);
            }
        }

        _campPanel.Visible = true;
    }

    private void BuildTravelPanel(CanvasLayer canvas)
    {
        _travelPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(680, 440) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("c084fc")));
        var root = new VBoxContainer(); root.AddThemeConstantOverride("separation", 8);
        var hdr = new Label { Text = "Caravan Fast Travel, Codex & Endgame" }; hdr.AddThemeFontSizeOverride("font_size", 18);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(640, 320) };
        _travelBox = new VBoxContainer(); _travelBox.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_travelBox);
        Button close = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474"));
        close.CustomMinimumSize = new Vector2(0, 48);
        close.Pressed += () => _travelPanel.Visible = false;
        root.AddChild(hdr); root.AddChild(scroll); root.AddChild(close);
        card.AddChild(root);
        _travelPanel.AddChild(card);
        canvas.AddChild(_travelPanel);
    }

    private void OpenTravelModal()
    {
        foreach (Node ch in _travelBox.GetChildren()) ch.QueueFree();
        CodexProgress codex = EndgameEngine.GetCodexProgress(_save, _reg);
        int bonus = EndgameEngine.ClaimCodexMilestone(_save, _reg);
        if (bonus > 0) _toastLbl.Text = $"Codex Milestone! +{bonus} Sigils!";
        _travelBox.AddChild(new Label { Text = $"Codex Completion: {codex.OwnedFrames}/{codex.TotalFrames} ({codex.Pct:F0}%)" });

        Button homeBtn = UiHelper.MakeButton("Caravan Sanctuary (Hub)", new Color("2e6f56"), new Color("8de0a8"), 13);
        homeBtn.CustomMinimumSize = new Vector2(0, 48);
        homeBtn.Pressed += () =>
        {
            EndgameEngine.FastTravel(_save, "region1_caravan", _maps);
            _travelPanel.Visible = false;
            LoadMap(_save.Player.MapId);
        };
        _travelBox.AddChild(homeBtn);

        foreach (RegionCardDef r in _regions.Regions)
        {
            RegionCardDef regDef = r;
            string rName = Str(regDef.NameKey, regDef.Biome);
            Button btn = UiHelper.MakeButton($"{rName} (Lv.{regDef.LevelBand}) [{regDef.AmbientCue}]", new Color("222836"), new Color("8ba7d9"), 12);
            btn.CustomMinimumSize = new Vector2(0, 48);
            btn.Pressed += () =>
            {
                EndgameEngine.FastTravel(_save, regDef.MapId, _maps);
                _travelPanel.Visible = false;
                LoadMap(_save.Player.MapId);
            };
            _travelBox.AddChild(btn);
        }

        if (QuestEngine.HasFlag(_save, "ch1_complete") || QuestEngine.HasFlag(_save, "ch12_complete"))
        {
            int wave = QuestEngine.GetCounter(_save, "gauntlet_wins") + 1;
            Button gBtn = UiHelper.MakeButton($"Endgame Reliquary Gauntlet (Wave {wave})", new Color("6c5299"), new Color("e9d5ff"), 13);
            gBtn.CustomMinimumSize = new Vector2(0, 48);
            gBtn.Pressed += () =>
            {
                GauntletResult res = EndgameEngine.RunGauntletWave(_save, wave, _reg, _econ);
                _toastLbl.Text = res.Won
                    ? $"Gauntlet Wave {wave} Won! +{res.CoinsAwarded}c +{res.EssenceAwarded} Ess +{res.SigilsAwarded}s"
                    : $"Gauntlet Wave {wave} failed — level up or refit!";
                SaveSlotManager.SaveActiveAndAuto(_save);
                RefreshHud();
                OpenTravelModal();
            };
            _travelBox.AddChild(gBtn);
        }

        _travelPanel.Visible = true;
    }

    private void BuildSettingsPanel(CanvasLayer canvas)
    {
        _settingsPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(620, 460) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("9de8c7")));
        var root = new VBoxContainer(); root.AddThemeConstantOverride("separation", 8);
        var hdr = new Label { Text = "Settings, Accessibility & Save Transfer" }; hdr.AddThemeFontSizeOverride("font_size", 18);
        _settingsBox = new VBoxContainer(); _settingsBox.AddThemeConstantOverride("separation", 6);
        Button close = UiHelper.MakeButton("Close", new Color("3b2a2f"), new Color("d47474"));
        close.CustomMinimumSize = new Vector2(0, 48);
        close.Pressed += () => _settingsPanel.Visible = false;
        root.AddChild(hdr); root.AddChild(_settingsBox); root.AddChild(close);
        card.AddChild(root);
        _settingsPanel.AddChild(card);
        canvas.AddChild(_settingsPanel);
    }

    private void OpenSettingsModal()
    {
        foreach (Node ch in _settingsBox.GetChildren()) ch.QueueFree();
        SettingsSaveState st = _save.Settings;

        Button volBtn = UiHelper.MakeButton($"Master Volume: {(int)(st.MasterVolume * 100)}%", new Color("222836"), new Color("8ba7d9"), 13);
        volBtn.CustomMinimumSize = new Vector2(0, 48);
        volBtn.Pressed += () =>
        {
            st.MasterVolume = st.MasterVolume < 0.1 ? 0.5 : (st.MasterVolume < 0.8 ? 1.0 : 0.0);
            _audio.PlayTap((float)st.MasterVolume);
            SaveSlotManager.SaveActiveAndAuto(_save);
            OpenSettingsModal();
        };

        Button textBtn = UiHelper.MakeButton($"Large Text: {(st.LargeText ? "ON" : "OFF")}", new Color("222836"), new Color("8ba7d9"), 13);
        textBtn.CustomMinimumSize = new Vector2(0, 48);
        textBtn.Pressed += () => { st.LargeText = !st.LargeText; RefreshHud(); SaveSlotManager.SaveActiveAndAuto(_save); OpenSettingsModal(); };

        Button cbBtn = UiHelper.MakeButton($"Colorblind Palette: {(st.ColorblindPalette ? "ON" : "OFF")}", new Color("222836"), new Color("8ba7d9"), 13);
        cbBtn.CustomMinimumSize = new Vector2(0, 48);
        cbBtn.Pressed += () => { st.ColorblindPalette = !st.ColorblindPalette; SaveSlotManager.SaveActiveAndAuto(_save); OpenSettingsModal(); };

        Button spdBtn = UiHelper.MakeButton($"Battle Speed: {st.BattleSpeed}x  |  Skip Anim: {(st.SkipAnimations ? "ON" : "OFF")}", new Color("222836"), new Color("8ba7d9"), 13);
        spdBtn.CustomMinimumSize = new Vector2(0, 48);
        spdBtn.Pressed += () =>
        {
            st.BattleSpeed = st.BattleSpeed >= 3 ? 1 : st.BattleSpeed + 1;
            st.SkipAnimations = st.BattleSpeed == 3;
            SaveSlotManager.SaveActiveAndAuto(_save);
            OpenSettingsModal();
        };

        Button langBtn = UiHelper.MakeButton($"Language: {(_save.Settings.Language == "fil" ? "Filipino (FIL)" : "English (EN)")}", new Color("222836"), new Color("8ba7d9"), 13);
        langBtn.CustomMinimumSize = new Vector2(0, 48);
        langBtn.Pressed += () =>
        {
            st.Language = st.Language == "fil" ? "en" : "fil";
            RefreshHud();
            SaveSlotManager.SaveActiveAndAuto(_save);
            OpenSettingsModal();
        };

        Button tutBtn = UiHelper.MakeButton("Replay Quick Tutorial", new Color("2d3b4e"), new Color("f9e6b3"), 13);
        tutBtn.CustomMinimumSize = new Vector2(0, 48);
        tutBtn.Pressed += () => { _settingsPanel.Visible = false; StartTutorial(); };

        var ioRow = new HBoxContainer(); ioRow.AddThemeConstantOverride("separation", 8);
        Button expBtn = UiHelper.MakeButton("Export Save (.json)", new Color("2e6f56"), new Color("8de0a8"), 13);
        expBtn.CustomMinimumSize = new Vector2(280, 48);
        expBtn.Pressed += () =>
        {
            string path = ProjectSettings.GlobalizePath("user://export_save.json");
            File.WriteAllText(path, SaveSystem.ExportJson(_save));
            _toastLbl.Text = "Exported save to user://export_save.json";
        };
        Button impBtn = UiHelper.MakeButton("Import Save (.json)", new Color("5a4424"), new Color("f5cf73"), 13);
        impBtn.CustomMinimumSize = new Vector2(280, 48);
        impBtn.Pressed += () =>
        {
            string path = ProjectSettings.GlobalizePath("user://export_save.json");
            if (File.Exists(path) && SaveSystem.ImportJson(File.ReadAllText(path), out SaveFile? loaded, out string err) && loaded != null)
            {
                _save = loaded;
                SaveSlotManager.SaveActiveAndAuto(_save);
                _settingsPanel.Visible = false;
                LoadMap(_save.Player.MapId);
                _toastLbl.Text = "Save imported and verified!";
            }
            else _toastLbl.Text = "Import failed: missing or invalid user://export_save.json";
        };
        ioRow.AddChild(expBtn); ioRow.AddChild(impBtn);

        _settingsBox.AddChild(volBtn);
        _settingsBox.AddChild(textBtn);
        _settingsBox.AddChild(cbBtn);
        _settingsBox.AddChild(spdBtn);
        _settingsBox.AddChild(langBtn);
        _settingsBox.AddChild(tutBtn);
        _settingsBox.AddChild(ioRow);
        _settingsPanel.Visible = true;
    }

    private void BuildTutorialPanel(CanvasLayer canvas)
    {
        _tutorialPanel = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, Visible = false };
        var card = new PanelContainer { CustomMinimumSize = new Vector2(540, 230) };
        card.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151923f8"), new Color("f9e6b3")));
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 10);
        _tutTitleLbl = new Label { Text = "" }; _tutTitleLbl.AddThemeFontSizeOverride("font_size", 18); _tutTitleLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        _tutBodyLbl = new Label { Text = "", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
        Button next = UiHelper.MakeButton("Next", new Color("2e6f56"), new Color("8de0a8"), 13); next.CustomMinimumSize = new Vector2(120, 48);
        next.Pressed += () => { _tutStep++; ShowTutorialStep(); };
        Button skip = UiHelper.MakeButton("Skip Tutorial", new Color("3b2a2f"), new Color("d47474"), 13); skip.CustomMinimumSize = new Vector2(140, 48);
        skip.Pressed += FinishTutorial;
        row.AddChild(next); row.AddChild(skip);
        box.AddChild(_tutTitleLbl); box.AddChild(_tutBodyLbl); box.AddChild(row);
        card.AddChild(box);
        _tutorialPanel.AddChild(card);
        canvas.AddChild(_tutorialPanel);
    }

    private void StartTutorial()
    {
        _tutStep = 0;
        _tutorialPanel.Visible = true;
        ShowTutorialStep();
    }

    private void ShowTutorialStep()
    {
        (string title, string body)[] steps =
        {
            ("1/3: Move & Interact", "Use WASD / Arrow keys or the touch D-Pad to move. Press E / Space / Interact near NPCs, Shrines, or resource caches."),
            ("2/3: Summon & Tame", "Earn Coins and Sigils from battles, quests, and Camp Rest. Summon at Shrines or Bond with weakened wild vessels."),
            ("3/3: Camp, Refit & Travel", "Open Camp / Shop to rest, fuse eggs, or refit parts. Open Travel to fast-travel across all 9 regions & check Codex!"),
        };
        if (_tutStep >= steps.Length) { FinishTutorial(); return; }
        _tutTitleLbl.Text = steps[_tutStep].title;
        _tutBodyLbl.Text = steps[_tutStep].body;
    }

    private void FinishTutorial()
    {
        _save.Flags["tutorial_completed"] = true;
        SaveSlotManager.SaveActiveAndAuto(_save);
        _tutorialPanel.Visible = false;
    }

    private void ShowEmote(string text, Color accent)
    {
        if (_emoteBubble.GetNodeOrNull<Label>("EmoteText") is Label lbl)
        {
            lbl.Text = text;
            lbl.AddThemeColorOverride("font_color", accent);
        }
        _emoteBubble.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(UiHelper.SlateDark, accent, 8));
        _emoteBubble.Visible = true;
        _emoteTimer = 2.5;
    }

    private string Str(string key, string fallback)
    {
        if (_save != null && _save.Settings.Language == "fil" && _filStrings.TryGetValue(key, out string? fv))
            return fv;
        return _reg.Strings.TryGetValue(key, out string? v) ? v : fallback;
    }

    private void RefreshHud()
    {
        _hudLbl.AddThemeFontSizeOverride("font_size", _save.Settings.LargeText ? 18 : 14);
        _hudLbl.Text = $"{_currentMap.Name} · Day {_save.Clock.Day}  |  {UiHelper.Icon("coins")}{_save.Currencies.Coins} {UiHelper.Icon("sigils")}{_save.Currencies.Sigils} {UiHelper.Icon("echo")}{_save.Currencies.Echo} {UiHelper.Icon("essence")}{_save.Currencies.Essence}";
        List<QuestJournalEntry> qEntries = QuestEngine.SyncQuests(_save, _story);
        QuestJournalEntry? activeQ = qEntries.FirstOrDefault(q => q.Status == "active");
        _questObjLbl.Text = activeQ != null
            ? $"Objective ({activeQ.CurrentStepIndex}/{activeQ.TotalSteps}): {Str(activeQ.CurrentObjectiveKey, activeQ.CurrentObjectiveKey)}"
            : (qEntries.Count > 0 ? "Chapter 1 Complete — Explore freely!" : "");
        _cam.Position = new Vector3(_save.Player.X + _camOffset.X, 9.5f + _camOffset.Y, _save.Player.Y + 8.5f + _camOffset.Z);
        _cam.LookAt(new Vector3(_save.Player.X, 0f, _save.Player.Y), Vector3.Up);
    }
}
