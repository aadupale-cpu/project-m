#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjectMenagerie.Game;

/// <summary>
/// Interactive 3D Creature Lab & Mendelian Breeding Sandbox:
/// - Free 3D orbit/zoom camera + 4 perspective presets + 3 billboard modes
/// - 54 Pure Archetypes browser (6 per 9 classes), 23-body / 216-part live swapper, deterministic randomizer
/// - Parent A / Parent B Mendelian Punnett-square probability preview + live breeding
/// - 8-locus D/R1/R2 inspector + compiled 6-card battle deck readout
/// </summary>
public partial class CreatureLabController : Node3D
{
    private CreatureRegistry _reg = null!;
    private Camera3D _camera = null!;
    private ModularCreature3D _rig = null!;
    private MeshInstance3D _pedestal = null!;

    private CreatureGenomeResource _activeGenome = null!;
    private CreatureGenomeResource _parentA = null!;
    private CreatureGenomeResource _parentB = null!;

    private int _pureIndex = 1;
    private int _rollSeedCounter = 1;
    private int _breedSeedCounter = 1;
    private GenomeRollMode _rollMode = GenomeRollMode.WeightedClass;
    private ColorHarmonyKind _harmonyMode = ColorHarmonyKind.ClassUnified;
    private ModularCreature3D.BillboardModeKind _billboardMode = ModularCreature3D.BillboardModeKind.FixedY;

    private float _camYawDeg = 28f;
    private float _camPitchDeg = 22f;
    private float _camDist = 3.1f;
    private bool _autoRotate = true;
    private bool _dragging;
    private float _bobTime;

    private Label _activeHeaderLbl = null!;
    private Label _billboardLbl = null!;
    private Label _parentALbl = null!;
    private Label _parentBLbl = null!;
    private Label _probsLbl = null!;
    private Label _lociLbl = null!;
    private Label _deckLbl = null!;
    private Button _rollModeBtn = null!;
    private Button _harmonyBtn = null!;
    private Button _autoRotBtn = null!;

    private static readonly (PartData.PartSlot Slot, string Label)[] SlotOrder =
    {
        (PartData.PartSlot.Eyes, "Eyes"),
        (PartData.PartSlot.Ears, "Ears"),
        (PartData.PartSlot.Mouth, "Mouth"),
        (PartData.PartSlot.Horn, "Horn"),
        (PartData.PartSlot.Back, "Back"),
        (PartData.PartSlot.Tail, "Tail"),
    };

    public override void _Ready()
    {
        _reg = CreatureRegistry.Instance ?? throw new InvalidOperationException("CreatureRegistry autoload missing.");
        _reg.EnsureLoaded();

        BuildStage3D();

        _parentA = CloneGenome(_reg.GetPurePreset("pure_01"));
        _parentB = CloneGenome(_reg.GetPurePreset("pure_07"));
        _activeGenome = CloneGenome(_parentA);

        BuildUi();
        RefreshRigAndPanels();
        _ = RunOptionalCaptureAsync();
    }

    private async System.Threading.Tasks.Task RunOptionalCaptureAsync()
    {
        string? outDir = null;
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--capture-dir=", StringComparison.Ordinal))
                outDir = arg["--capture-dir=".Length..];
        }
        if (string.IsNullOrWhiteSpace(outDir)) return;

        System.IO.Directory.CreateDirectory(outDir);
        _autoRotate = false;
        _autoRotBtn.Text = "Auto-Spin: OFF";

        // 1. pure_01 at Iso 45°
        SelectPure(1);
        _camYawDeg = 38f;
        _camPitchDeg = 28f;
        UpdateCameraTransform();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(outDir, "lab_01_pure01_iso.png"));

        // 2. pure_07 at Side angle
        SelectPure(7);
        _camYawDeg = 0f;
        _camPitchDeg = 12f;
        UpdateCameraTransform();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(outDir, "lab_02_pure07_side.png"));

        // 3. Live bred offspring (pure_01 x pure_07) at Iso 35°
        _activeGenome = BreedingEngine.BreedCreatures(_parentA, _parentB, "preview_breed_01", _reg);
        _activeGenome.ColorHarmonyMode = (int)ColorHarmonyKind.AccentPreserved;
        _harmonyMode = ColorHarmonyKind.AccentPreserved;
        _harmonyBtn.Text = $"Hue: {_harmonyMode}";
        RefreshRigAndPanels();
        _camYawDeg = -34f;
        _camPitchDeg = 26f;
        UpdateCameraTransform();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(outDir, "lab_03_bred_offspring.png"));

        GetTree().Quit(0);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _bobTime += dt;
        if (_autoRotate && !_dragging)
        {
            _camYawDeg = (_camYawDeg + dt * 22f) % 360f;
            UpdateCameraTransform();
        }
        if (_rig != null)
        {
            _rig.Position = new Vector3(0f, 0.56f + Mathf.Sin(_bobTime * 2.6f) * 0.025f, 0f);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left)
            {
                _dragging = mb.Pressed;
                if (mb.Pressed) _autoRotate = false;
                if (_autoRotBtn != null) _autoRotBtn.Text = _autoRotate ? "Auto-Spin: ON" : "Auto-Spin: OFF";
            }
            else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
            {
                _camDist = Mathf.Clamp(_camDist - 0.25f, 1.8f, 6.0f);
                UpdateCameraTransform();
            }
            else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
            {
                _camDist = Mathf.Clamp(_camDist + 0.25f, 1.8f, 6.0f);
                UpdateCameraTransform();
            }
        }
        else if (@event is InputEventMouseMotion mm && _dragging)
        {
            _camYawDeg -= mm.Relative.X * 0.45f;
            _camPitchDeg = Mathf.Clamp(_camPitchDeg + mm.Relative.Y * 0.35f, -5f, 82f);
            UpdateCameraTransform();
        }
    }

    private void BuildStage3D()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("141720"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("485670"),
            AmbientLightEnergy = 0.85f,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
        };
        AddChild(new WorldEnvironment { Environment = env });

        var sun = new DirectionalLight3D
        {
            LightColor = new Color("ffeed0"),
            LightEnergy = 1.45f,
            RotationDegrees = new Vector3(-42f, -35f, 0f),
        };
        AddChild(sun);

        var rimLight = new OmniLight3D
        {
            Position = new Vector3(-2.1f, 1.8f, -1.9f),
            LightColor = new Color("66d4ff"),
            LightEnergy = 1.6f,
            OmniRange = 7f,
        };
        AddChild(rimLight);

        _pedestal = new MeshInstance3D
        {
            Name = "Pedestal",
            Mesh = new CylinderMesh { TopRadius = 0.88f, BottomRadius = 1.02f, Height = 0.22f, RadialSegments = 24 },
            Position = new Vector3(0f, 0.04f, 0f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("252b38"),
                Roughness = 0.72f,
                Metallic = 0.15f,
            },
        };
        AddChild(_pedestal);

        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.84f, OuterRadius = 0.90f },
            Position = new Vector3(0f, 0.15f, 0f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("c9a255"),
                EmissionEnabled = true,
                Emission = new Color("c9a255"),
                EmissionEnergyMultiplier = 0.45f,
            },
        };
        AddChild(ring);

        var packed = GD.Load<PackedScene>("res://Scenes/creatures/ModularCreature3D.tscn");
        _rig = packed.Instantiate<ModularCreature3D>();
        _rig.Position = new Vector3(0f, 0.56f, 0f);
        _rig.BillboardMode = _billboardMode;
        AddChild(_rig);

        _camera = new Camera3D { Name = "LabCamera", Fov = 34f };
        AddChild(_camera);
        _camera.MakeCurrent();
        UpdateCameraTransform();
    }

    private void UpdateCameraTransform()
    {
        float yaw = Mathf.DegToRad(_camYawDeg);
        float pitch = Mathf.DegToRad(_camPitchDeg);
        float cosP = Mathf.Cos(pitch);
        Vector3 target = new(0f, 0.52f, 0f);
        _camera.Position = new Vector3(
            Mathf.Sin(yaw) * cosP * _camDist,
            target.Y + Mathf.Sin(pitch) * _camDist,
            Mathf.Cos(yaw) * cosP * _camDist);
        _camera.LookAt(target, Vector3.Up);
    }

    private void BuildUi()
    {
        var canvas = new CanvasLayer { Name = "LabUI" };
        AddChild(canvas);

        BuildTopBar(canvas);
        BuildLeftAssemblerPanel(canvas);
        BuildRightBreedingPanel(canvas);
    }

    private void BuildTopBar(CanvasLayer canvas)
    {
        var topPanel = new PanelContainer { Position = new Vector2(16, 12), CustomMinimumSize = new Vector2(1248, 52) };
        topPanel.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151921e8"), new Color("c9a255"), 10));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);

        Button backBtn = UiHelper.MakeButton("← Title", new Color("3a2b32"), new Color("d47b8c"), 14);
        backBtn.CustomMinimumSize = new Vector2(90, 34);
        backBtn.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
        row.AddChild(backBtn);

        _activeHeaderLbl = new Label { Text = "3D Creature Lab", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _activeHeaderLbl.AddThemeFontSizeOverride("font_size", 16);
        _activeHeaderLbl.AddThemeColorOverride("font_color", new Color("f9e6b3"));
        row.AddChild(_activeHeaderLbl);

        AddAngleButton(row, "Side", 0f, 10f);
        AddAngleButton(row, "Iso 45°", 45f, 32f);
        AddAngleButton(row, "Rear", 135f, 24f);
        AddAngleButton(row, "Top", 18f, 76f);

        _autoRotBtn = UiHelper.MakeButton("Auto-Spin: ON", new Color("2a3a4a"), new Color("74b8e8"), 13);
        _autoRotBtn.CustomMinimumSize = new Vector2(118, 34);
        _autoRotBtn.Pressed += () =>
        {
            _autoRotate = !_autoRotate;
            _autoRotBtn.Text = _autoRotate ? "Auto-Spin: ON" : "Auto-Spin: OFF";
        };
        row.AddChild(_autoRotBtn);

        Button bbBtn = UiHelper.MakeButton("Billboard: FixedY", new Color("35324a"), new Color("b39ef0"), 13);
        bbBtn.CustomMinimumSize = new Vector2(142, 34);
        bbBtn.Pressed += () =>
        {
            _billboardMode = (ModularCreature3D.BillboardModeKind)(((int)_billboardMode + 1) % 3);
            bbBtn.Text = $"Billboard: {_billboardMode}";
            _rig.SetBillboardMode(_billboardMode);
            if (_billboardLbl != null) _billboardLbl.Text = $"Mode: {_billboardMode} · Drag viewport to orbit · Scroll to zoom";
        };
        row.AddChild(bbBtn);

        Button styleBtn = UiHelper.MakeButton(_reg.PreferPixelStyle ? "Art: Pixel-Style 4x" : "Art: Legacy 1x", new Color("2a4236"), new Color("7ce8b4"), 13);
        styleBtn.CustomMinimumSize = new Vector2(146, 34);
        styleBtn.Pressed += () =>
        {
            _reg.SetStylePack(!_reg.PreferPixelStyle);
            styleBtn.Text = _reg.PreferPixelStyle ? "Art: Pixel-Style 4x" : "Art: Legacy 1x";
            _reg.HydrateGenome(_parentA);
            _reg.HydrateGenome(_parentB);
            _reg.HydrateGenome(_activeGenome);
            RefreshRigAndPanels();
        };
        row.AddChild(styleBtn);

        topPanel.AddChild(row);
        canvas.AddChild(topPanel);

        _billboardLbl = new Label
        {
            Text = "Mode: FixedY · Drag viewport to orbit · Scroll to zoom",
            Position = new Vector2(360, 686),
            CustomMinimumSize = new Vector2(560, 24),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _billboardLbl.AddThemeFontSizeOverride("font_size", 13);
        _billboardLbl.AddThemeColorOverride("font_color", new Color("9aa6bd"));
        canvas.AddChild(_billboardLbl);
    }

    private void AddAngleButton(HBoxContainer row, string label, float yaw, float pitch)
    {
        Button btn = UiHelper.MakeButton(label, new Color("262d3c"), new Color("7e8ba8"), 13);
        btn.CustomMinimumSize = new Vector2(68, 34);
        btn.Pressed += () =>
        {
            _autoRotate = false;
            _autoRotBtn.Text = "Auto-Spin: OFF";
            _camYawDeg = yaw;
            _camPitchDeg = pitch;
            UpdateCameraTransform();
        };
        row.AddChild(btn);
    }

    private void BuildLeftAssemblerPanel(CanvasLayer canvas)
    {
        var panel = new PanelContainer { Position = new Vector2(16, 76), CustomMinimumSize = new Vector2(330, 628) };
        panel.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151921e4"), new Color("5a6a85"), 10));
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 7);

        AddSectionHeading(col, "54 PURE ARCHETYPES (9 Classes)");
        var pureRow = new HBoxContainer();
        pureRow.AddThemeConstantOverride("separation", 6);
        Button prevPure = UiHelper.MakeButton("◀ Prev", new Color("253042"), new Color("74a6d8"), 13);
        prevPure.CustomMinimumSize = new Vector2(96, 34);
        prevPure.Pressed += () => SelectPure(_pureIndex <= 1 ? 54 : _pureIndex - 1);
        Button nextPure = UiHelper.MakeButton("Next ▶", new Color("253042"), new Color("74a6d8"), 13);
        nextPure.CustomMinimumSize = new Vector2(96, 34);
        nextPure.Pressed += () => SelectPure(_pureIndex >= 54 ? 1 : _pureIndex + 1);
        Button rndPure = UiHelper.MakeButton("Pure #?", new Color("2e443c"), new Color("7cd4a6"), 13);
        rndPure.CustomMinimumSize = new Vector2(96, 34);
        rndPure.Pressed += () => SelectPure((_pureIndex + 6) % 54 + 1);
        pureRow.AddChild(prevPure); pureRow.AddChild(nextPure); pureRow.AddChild(rndPure);
        col.AddChild(pureRow);

        AddSectionHeading(col, "PROCEDURAL RANDOMIZER");
        var optRow = new HBoxContainer();
        optRow.AddThemeConstantOverride("separation", 6);
        _rollModeBtn = UiHelper.MakeButton($"Roll: {_rollMode}", new Color("2a2d42"), new Color("96a4d4"), 12);
        _rollModeBtn.CustomMinimumSize = new Vector2(148, 34);
        _rollModeBtn.Pressed += () =>
        {
            _rollMode = (GenomeRollMode)(((int)_rollMode + 1) % 3);
            _rollModeBtn.Text = $"Roll: {_rollMode}";
        };
        _harmonyBtn = UiHelper.MakeButton($"Hue: {_harmonyMode}", new Color("352a42"), new Color("c496e8"), 12);
        _harmonyBtn.CustomMinimumSize = new Vector2(148, 34);
        _harmonyBtn.Pressed += () =>
        {
            _harmonyMode = (ColorHarmonyKind)(((int)_harmonyMode + 1) % 3);
            _harmonyBtn.Text = $"Hue: {_harmonyMode}";
            _activeGenome.ColorHarmonyMode = (int)_harmonyMode;
            RefreshRigAndPanels();
        };
        optRow.AddChild(_rollModeBtn); optRow.AddChild(_harmonyBtn);
        col.AddChild(optRow);

        Button rollBtn = UiHelper.MakeButton("Roll Random Creature", new Color("2e6f56"), new Color("8de0a8"), 14);
        rollBtn.CustomMinimumSize = new Vector2(0, 38);
        rollBtn.Pressed += () =>
        {
            var opts = new Godot.Collections.Dictionary
            {
                ["roll_mode"] = (int)_rollMode,
                ["color_harmony"] = (int)_harmonyMode,
            };
            _activeGenome = CreatureGenerator.GenerateRandomCreature(opts, $"lab_roll_{_rollSeedCounter++}", _reg);
            RefreshRigAndPanels();
        };
        col.AddChild(rollBtn);

        AddSectionHeading(col, "MANUAL BODY & 6-SLOT SWAPPER");
        col.AddChild(MakeStepperRow("Class", () => CycleClass(-1), () => CycleClass(1)));
        col.AddChild(MakeStepperRow("Body (23)", () => CycleBody(-1), () => CycleBody(1)));
        foreach (var (slot, label) in SlotOrder)
        {
            PartData.PartSlot captured = slot;
            col.AddChild(MakeStepperRow($"{label} (36)", () => CyclePart(captured, -1), () => CyclePart(captured, 1)));
        }

        panel.AddChild(col);
        canvas.AddChild(panel);
    }

    private void BuildRightBreedingPanel(CanvasLayer canvas)
    {
        var panel = new PanelContainer { Position = new Vector2(914, 76), CustomMinimumSize = new Vector2(350, 628) };
        panel.AddThemeStyleboxOverride("panel", UiHelper.MakePanelStyle(new Color("151921e4"), new Color("c9a255"), 10));
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 6);

        AddSectionHeading(col, "MENDELIAN BREEDING LAB");
        var setRow = new HBoxContainer();
        setRow.AddThemeConstantOverride("separation", 6);
        Button setABtn = UiHelper.MakeButton("Set Parent A", new Color("2a425e"), new Color("74c2f0"), 13);
        setABtn.CustomMinimumSize = new Vector2(158, 34);
        setABtn.Pressed += () => { _parentA = CloneGenome(_activeGenome); RefreshRigAndPanels(); };
        Button setBBtn = UiHelper.MakeButton("Set Parent B", new Color("5a3242"), new Color("f08ca8"), 13);
        setBBtn.CustomMinimumSize = new Vector2(158, 34);
        setBBtn.Pressed += () => { _parentB = CloneGenome(_activeGenome); RefreshRigAndPanels(); };
        setRow.AddChild(setABtn); setRow.AddChild(setBBtn);
        col.AddChild(setRow);

        _parentALbl = MakeInfoLabel(12, new Color("a8d8f8"));
        _parentBLbl = MakeInfoLabel(12, new Color("f8b8cc"));
        col.AddChild(_parentALbl);
        col.AddChild(_parentBLbl);

        Button breedBtn = UiHelper.MakeButton("Breed Offspring (Punnett Cross)", new Color("7a5320"), new Color("f5cf73"), 14);
        breedBtn.CustomMinimumSize = new Vector2(0, 38);
        breedBtn.Pressed += () =>
        {
            _activeGenome = BreedingEngine.BreedCreatures(_parentA, _parentB, $"lab_breed_{_breedSeedCounter++}", _reg);
            _activeGenome.ColorHarmonyMode = (int)_harmonyMode;
            RefreshRigAndPanels();
        };
        col.AddChild(breedBtn);

        AddSectionHeading(col, "PUNNETT PROBABILITIES (37.5 / 9.375 / 3.125)");
        _probsLbl = MakeInfoLabel(10, new Color("d6dfee"));
        col.AddChild(_probsLbl);

        AddSectionHeading(col, "8-LOCUS GENOME (D | R1 | R2)");
        _lociLbl = MakeInfoLabel(10, new Color("b8e0c8"));
        col.AddChild(_lociLbl);

        AddSectionHeading(col, "COMPILED 6-CARD BATTLE DECK");
        _deckLbl = MakeInfoLabel(10, new Color("f4dfaa"));
        col.AddChild(_deckLbl);

        panel.AddChild(col);
        canvas.AddChild(panel);
    }

    private HBoxContainer MakeStepperRow(string label, Action onPrev, Action onNext)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        var lbl = new Label { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeColorOverride("font_color", new Color("d8e0ec"));
        Button prev = UiHelper.MakeButton("◀", new Color("252c3a"), new Color("6d7a96"), 13);
        prev.CustomMinimumSize = new Vector2(44, 30);
        prev.Pressed += onPrev;
        Button next = UiHelper.MakeButton("▶", new Color("252c3a"), new Color("6d7a96"), 13);
        next.CustomMinimumSize = new Vector2(44, 30);
        next.Pressed += onNext;
        row.AddChild(lbl); row.AddChild(prev); row.AddChild(next);
        return row;
    }

    private static void AddSectionHeading(VBoxContainer parent, string text)
    {
        var lbl = new Label { Text = text };
        lbl.AddThemeFontSizeOverride("font_size", 12);
        lbl.AddThemeColorOverride("font_color", new Color("c9a255"));
        parent.AddChild(lbl);
    }

    private static Label MakeInfoLabel(int fontSize, Color color)
    {
        var lbl = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        lbl.AddThemeConstantOverride("line_spacing", -2);
        return lbl;
    }

    private void SelectPure(int idx)
    {
        _pureIndex = idx;
        _activeGenome = CloneGenome(_reg.GetPurePreset($"pure_{idx:D2}"));
        _activeGenome.ColorHarmonyMode = (int)_harmonyMode;
        RefreshRigAndPanels();
    }

    private void CycleClass(int delta)
    {
        string cur = _activeGenome.CreatureClassLocus?.Dominant ?? "Class_01";
        int idx = Array.IndexOf(ClassCatalog.AllClassIds, cur);
        int next = (idx + delta + ClassCatalog.AllClassIds.Length) % ClassCatalog.AllClassIds.Length;
        string nextId = ClassCatalog.AllClassIds[next];
        _activeGenome.CreatureClassLocus = GeneLocusResource.Pure(nextId);
        RefreshRigAndPanels();
    }

    private void CycleBody(int delta)
    {
        string cur = _activeGenome.BodyLocus?.Dominant ?? "body_01";
        int num = int.TryParse(cur.AsSpan(5), out int n) ? n : 1;
        int next = ((num - 1 + delta + 23) % 23) + 1;
        _activeGenome.BodyLocus = GeneLocusResource.Pure($"body_{next:D2}");
        RefreshRigAndPanels();
    }

    private void CyclePart(PartData.PartSlot slot, int delta)
    {
        IReadOnlyList<PartData> pool = _reg.GetPartsForSlot(slot);
        string curId = _activeGenome.GetPartLocus(slot)?.Dominant ?? pool[0].PartId;
        int idx = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i].PartId == curId) { idx = i; break; }
        }
        PartData nextPart = pool[(idx + delta + pool.Count) % pool.Count];
        GeneLocusResource locus = GeneLocusResource.Pure(nextPart.PartId);
        switch (slot)
        {
            case PartData.PartSlot.Eyes: _activeGenome.EyesLocus = locus; break;
            case PartData.PartSlot.Ears: _activeGenome.EarsLocus = locus; break;
            case PartData.PartSlot.Mouth: _activeGenome.MouthLocus = locus; break;
            case PartData.PartSlot.Horn: _activeGenome.HornLocus = locus; break;
            case PartData.PartSlot.Back: _activeGenome.BackLocus = locus; break;
            case PartData.PartSlot.Tail: _activeGenome.TailLocus = locus; break;
        }
        RefreshRigAndPanels();
    }

    private void RefreshRigAndPanels()
    {
        CreatureGenerator.MountGenomeWithHarmony(_rig, _activeGenome, _reg);

        ModularGenomeData core = _activeGenome.ToCoreGenome();
        int purity = core.CountMatchingClassParts();
        string homTag = core.IsPureHomozygous ? "HOMOZYGOUS" : "HETEROZYGOUS";
        _activeHeaderLbl.Text = $"{core.GenomeId} · {core.CreatureClass.Dominant} · {core.Body.Dominant} · Purity {purity}/6 ({homTag})";

        _parentALbl.Text = $"Parent A: {_parentA.GenomeId} ({_parentA.CreatureClassLocus?.Dominant}, {_parentA.BodyLocus?.Dominant})";
        _parentBLbl.Text = $"Parent B: {_parentB.GenomeId} ({_parentB.CreatureClassLocus?.Dominant}, {_parentB.BodyLocus?.Dominant})";

        BreedingProbabilityReport report = BreedingEngineCore.CalculateBreedingProbabilities(
            _parentA.ToCoreGenome(), _parentB.ToCoreGenome());
        var probSb = new StringBuilder();
        foreach (string locus in new[] { "creature_class", "body", "eyes", "horn" })
        {
            string top = string.Join(", ", report.ByLocus[locus].Take(3).Select(x => $"{x.AlleleId} {x.DominantPercent:F1}%"));
            probSb.AppendLine($"{locus}: {top}");
        }
        _probsLbl.Text = probSb.ToString().TrimEnd();

        var lociSb = new StringBuilder();
        lociSb.AppendLine($"class: {core.CreatureClass.Dominant} | {core.CreatureClass.Recessive1} | {core.CreatureClass.Recessive2}");
        lociSb.AppendLine($"body : {core.Body.Dominant} | {core.Body.Recessive1} | {core.Body.Recessive2}");
        foreach (var (slot, label) in SlotOrder)
        {
            GeneLocus l = core.GetPartLocus((PartSlotKind)(int)slot);
            lociSb.AppendLine($"{label,-5}: {l.Dominant} | {l.Recessive1} | {l.Recessive2}");
        }
        _lociLbl.Text = lociSb.ToString().TrimEnd();

        IReadOnlyList<CompiledDeckCard> deck = CreatureGenerator.CompileBattleDeck(_activeGenome, _reg);
        var deckSb = new StringBuilder();
        foreach (CompiledDeckCard c in deck)
        {
            string syn = c.ClassSynergyMult > 1.01f ? " [1.1x]" : "";
            deckSb.AppendLine($"{c.PartId,-14} E{c.EnergyCost} DMG:{c.EffectiveDamage,-2} SHD:{c.EffectiveShield,-2}{syn}");
        }
        _deckLbl.Text = deckSb.ToString().TrimEnd();
    }

    private CreatureGenomeResource CloneGenome(CreatureGenomeResource src)
    {
        return _reg.HydrateGenome(CreatureGenomeResource.FromCoreGenome(src.ToCoreGenome()));
    }
}
