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
