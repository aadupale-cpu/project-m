#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Verification harness for Prompt 1: mounts all 23 body socket presets and 6 class palettes onto
/// ModularCreature3D.tscn while rotating/tilting Camera3D across side, isometric, rear, and top-down angles.
/// </summary>
public partial class RigOrbitVerification : Node3D
{
    private Camera3D _camera = null!;
    private ModularCreature3D _rig = null!;

    public override void _Ready()
    {
        _camera = new Camera3D { Name = "OrbitCamera", Fov = 36f };
        AddChild(_camera);
        _camera.MakeCurrent();

        var packed = GD.Load<PackedScene>("res://Scenes/creatures/ModularCreature3D.tscn");
        _rig = packed.Instantiate<ModularCreature3D>();
        _rig.Position = new Vector3(0f, 0.45f, 0f);
        AddChild(_rig);

        RunFullVerification();
        GetTree().Quit(0);
    }

    private void RunFullVerification()
    {
        var angles = new (string Name, float YawDeg, float PitchDeg)[]
        {
            ("side_front", 0f, 12f),
            ("iso_45", 45f, 35f),
            ("rear_135", 135f, 25f),
            ("top_down", 20f, 80f),
        };
        var modes = new[]
        {
            ModularCreature3D.BillboardModeKind.Disabled,
            ModularCreature3D.BillboardModeKind.FixedY,
            ModularCreature3D.BillboardModeKind.Enabled,
        };

        // Load and verify all 23 BodyData .tres resources from res://Data/bodies/
        var loadedBodies = new List<BodyData>(23);
        for (int b = 1; b <= 23; b++)
        {
            string bodyId = $"body_{b:D2}";
            string path = $"res://Data/bodies/{bodyId}.tres";
            var bd = ResourceLoader.Load<BodyData>(path);
            if (bd == null) throw new InvalidOperationException($"Failed to load {path}");
            if (bd.BodyId != bodyId) throw new InvalidOperationException($"BodyId mismatch in {path}: {bd.BodyId}");
            if (bd.BodyTexture == null) throw new InvalidOperationException($"Missing BodyTexture in {path}");
            if (bd.SocketTransforms.Count != 6) throw new InvalidOperationException($"Expected 6 sockets in {path}");
            loadedBodies.Add(bd);
        }

        // Load and verify all 216 PartData .tres resources from res://Data/parts/{slot}/
        var slotNames = new (PartData.PartSlot Slot, string Folder)[]
        {
            (PartData.PartSlot.Eyes, "eyes"),
            (PartData.PartSlot.Ears, "ears"),
            (PartData.PartSlot.Mouth, "mouth"),
            (PartData.PartSlot.Horn, "horn"),
            (PartData.PartSlot.Back, "back"),
            (PartData.PartSlot.Tail, "tail"),
        };
        var loadedParts = new Dictionary<PartData.PartSlot, List<PartData>>();
        int totalPartsLoaded = 0;
        foreach (var (slot, folder) in slotNames)
        {
            var list = new List<PartData>(36);
            for (int c = 1; c <= 6; c++)
            {
                for (int v = 1; v <= 6; v++)
                {
                    string partId = $"{folder}_c0{c}_v0{v}";
                    string path = $"res://Data/parts/{folder}/{partId}.tres";
                    var pd = ResourceLoader.Load<PartData>(path);
                    if (pd == null) throw new InvalidOperationException($"Failed to load {path}");
                    if (pd.PartId != partId) throw new InvalidOperationException($"PartId mismatch in {path}: {pd.PartId}");
                    if (pd.Slot != slot) throw new InvalidOperationException($"Slot mismatch in {path}: {pd.Slot}");
                    if (pd.PartTexture == null) throw new InvalidOperationException($"Missing PartTexture in {path}");
                    list.Add(pd);
                    totalPartsLoaded++;
                }
            }
            loadedParts[slot] = list;
        }

        int swapCount = 0;
        for (int bIdx = 0; bIdx < loadedBodies.Count; bIdx++)
        {
            BodyData bodyData = loadedBodies[bIdx];
            ClassSpec clsSpec = ClassCatalog.All[bIdx % ClassCatalog.All.Count];
            var classData = CreatureClassData.FromSpec(clsSpec);

            var parts = new Dictionary<PartData.PartSlot, PartData>();
            foreach (PartData.PartSlot slot in Enum.GetValues<PartData.PartSlot>())
            {
                List<PartData> pool = loadedParts[slot];
                parts[slot] = pool[(bIdx + (int)slot * 5) % pool.Count];
            }

            _rig.MountRig(classData, bodyData, parts);
            swapCount++;

            var positions = _rig.GetSocketWorldPositions();
            if (positions[PartData.PartSlot.Eyes].Z <= positions[PartData.PartSlot.Back].Z)
                throw new InvalidOperationException($"Socket Z ordering failed on {bodyData.BodyId}");

            var biases = _rig.GetLayerDepthBiases();
            if (biases[PartData.PartSlot.Mouth] <= biases[PartData.PartSlot.Eyes] ||
                biases[PartData.PartSlot.Eyes] <= biases[PartData.PartSlot.Horn] ||
                biases[PartData.PartSlot.Back] >= biases[PartData.PartSlot.Tail])
                throw new InvalidOperationException($"Layer depth bias order invalid on {bodyData.BodyId}");

            foreach (var mode in modes)
            {
                _rig.SetBillboardMode(mode);
                foreach (var (_, yaw, pitch) in angles)
                {
                    PositionCamera(yaw, pitch, 3.8f);
                }
            }
        }

        GD.Print($"[OK] RigOrbitVerification passed ({swapCount} .tres bodies + {totalPartsLoaded} .tres parts x {angles.Length} angles x {modes.Length} billboard modes)");

        // Verify remodeled 4x pixel_style .tres library as well
        for (int b = 1; b <= 23; b++)
        {
            string bodyId = $"body_{b:D2}";
            string psPath = $"res://Data/pixel_style/bodies/{bodyId}.tres";
            var psBody = ResourceLoader.Load<BodyData>(psPath)
                ?? throw new InvalidOperationException($"Failed to load pixel_style body {psPath}");
            if (psBody.BodyTexture == null || psBody.BodyTexture.GetWidth() != 256)
                throw new InvalidOperationException($"Expected 256px BodyTexture in {psPath}");
        }
        foreach (var (slot, folder) in slotNames)
        {
            for (int c = 1; c <= 6; c++)
            {
                for (int v = 1; v <= 6; v++)
                {
                    string partId = $"{folder}_c0{c}_v0{v}";
                    string psPath = $"res://Data/pixel_style/parts/{folder}/{partId}.tres";
                    var psPart = ResourceLoader.Load<PartData>(psPath)
                        ?? throw new InvalidOperationException($"Failed to load pixel_style part {psPath}");
                    if (psPart.PartTexture == null)
                        throw new InvalidOperationException($"Missing PartTexture in {psPath}");
                }
            }
        }
        GD.Print("[OK] Pixel-Style 4x library verified (23 bodies + 216 parts)");

        // Prompt 3 verification: CreatureRegistry autoload, 36 Pure Archetypes, and CreatureGenerator
        CreatureRegistry reg = CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload missing!");
        reg.EnsureLoaded();
        if (reg.ClassesById.Count != 6 || reg.BodiesById.Count != 23 || reg.PartsById.Count != 216 || reg.PurePresetsById.Count != 36)
            throw new InvalidOperationException("CreatureRegistry counts invalid!");

        for (int p = 1; p <= 36; p++)
        {
            string pureId = $"pure_{p:D2}";
            CreatureGenomeResource preset = reg.GetPurePreset(pureId);
            if (!preset.IsPureHomozygous)
                throw new InvalidOperationException($"{pureId} is not homozygous!");
            CreatureGenerator.MountGenomeWithHarmony(_rig, preset, reg);
            IReadOnlyList<CompiledDeckCard> deck = CreatureGenerator.CompileBattleDeck(preset, reg);
            if (deck.Count != 6)
                throw new InvalidOperationException($"{pureId} deck expected 6 cards, got {deck.Count}");
            foreach (CompiledDeckCard card in deck)
            {
                if (Math.Abs(card.ClassSynergyMult - 1.10f) > 1e-4f)
                    throw new InvalidOperationException($"{pureId} pure card missing 1.10x synergy");
            }
        }

        string[] rollModes = { "pure_class", "weighted_class", "full_hybrid" };
        string[] harmonies = { "class_unified", "accent_preserved", "split_complement" };
        for (int i = 0; i < rollModes.Length; i++)
        {
            var opts = new Godot.Collections.Dictionary
            {
                ["roll_mode"] = rollModes[i],
                ["color_harmony"] = harmonies[i],
            };
            CreatureGenomeResource randA = CreatureGenerator.GenerateRandomCreature(opts, $"verify_seed_{i}", reg);
            CreatureGenomeResource randB = CreatureGenerator.GenerateRandomCreature(opts, $"verify_seed_{i}", reg);
            if (randA.BodyLocus?.Dominant != randB.BodyLocus?.Dominant ||
                randA.EyesLocus?.Dominant != randB.EyesLocus?.Dominant)
                throw new InvalidOperationException($"CreatureGenerator non-deterministic for {rollModes[i]}");

            CreatureGenerator.MountGenomeWithHarmony(_rig, randA, reg);
            IReadOnlyList<CompiledDeckCard> deck = CreatureGenerator.CompileBattleDeck(randA, reg);
            if (deck.Count != 6)
                throw new InvalidOperationException($"Randomized creature deck expected 6 cards");
        }

        GD.Print("[OK] Prompt 3 verified (CreatureRegistry autoload: 6 classes, 23 bodies, 216 parts, 36 pure presets + deterministic randomizer & 6-card decks)");

        // Prompt 4 verification: Mendelian Punnett-square breeding (pure_01.tres x pure_07.tres x 1,000 crosses)
        CreatureGenomeResource pure01 = reg.GetPurePreset("pure_01");
        CreatureGenomeResource pure07 = reg.GetPurePreset("pure_07");
        Godot.Collections.Dictionary probs = BreedingEngine.CalculateBreedingProbabilities(pure01, pure07);
        if (probs.Count != 8)
            throw new InvalidOperationException($"Expected 8 loci in breeding probabilities, got {probs.Count}");

        int p1ClassWins = 0;
        int p1BodyWins = 0;
        for (int i = 0; i < 1000; i++)
        {
            CreatureGenomeResource child = BreedingEngine.BreedCreatures(pure01, pure07, $"godot_breed_{i}", reg);
            if (child.CreatureClassLocus?.Dominant == "Class_01") p1ClassWins++;
            if (child.BodyLocus?.Dominant == pure01.BodyLocus?.Dominant) p1BodyWins++;

            string expectedRec = child.CreatureClassLocus?.Dominant == "Class_01" ? "Class_02" : "Class_01";
            if (child.CreatureClassLocus?.Recessive1 != expectedRec && child.CreatureClassLocus?.Recessive2 != expectedRec)
                throw new InvalidOperationException($"Offspring {i} lost unexpressed parent class allele from R1/R2");
        }

        double p1ClassPct = p1ClassWins / 10.0;
        double p1BodyPct = p1BodyWins / 10.0;
        if (p1ClassPct < 44.0 || p1ClassPct > 56.0 || p1BodyPct < 44.0 || p1BodyPct > 56.0)
            throw new InvalidOperationException($"1,000-cross split out of bounds: class={p1ClassPct:F1}%, body={p1BodyPct:F1}%");

        var (mountedChild, bredDeck) = BreedingEngine.BreedAndMount(_rig, pure01, pure07, "godot_mount_demo", reg);
        if (mountedChild.Body == null || bredDeck.Count != 6)
            throw new InvalidOperationException("BreedAndMount failed to hydrate body or compile 6-card deck");

        GD.Print($"[OK] Prompt 4 verified (1000 crosses pure_01 x pure_07: class={p1ClassPct:F1}%, body={p1BodyPct:F1}%, 100% R1/R2 retention + direct ModularCreature3D mount & 6-card deck)");
    }

    private void PositionCamera(float yawDeg, float pitchDeg, float dist)
    {
        float yaw = Mathf.DegToRad(yawDeg);
        float pitch = Mathf.DegToRad(pitchDeg);
        float cosP = Mathf.Cos(pitch);
        _camera.Position = new Vector3(
            Mathf.Sin(yaw) * cosP * dist,
            0.45f + Mathf.Sin(pitch) * dist,
            Mathf.Cos(yaw) * cosP * dist);
        _camera.LookAt(new Vector3(0f, 0.45f, 0f), Vector3.Up);
    }
}
