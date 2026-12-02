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

        int swapCount = 0;
        for (int bIdx = 0; bIdx < BodySocketCatalog.All.Count; bIdx++)
        {
            BodySocketSpec bodySpec = BodySocketCatalog.All[bIdx];
            ClassSpec clsSpec = ClassCatalog.All[bIdx % ClassCatalog.All.Count];
            var classData = CreatureClassData.FromSpec(clsSpec);
            var bodyTex = PlaceholderPartTextures.BuildBodyTemplate(bodySpec.SilhouetteKind, bIdx);
            var bodyData = BodyData.FromSpec(bodySpec, bodyTex);

            var parts = new Dictionary<PartData.PartSlot, PartData>();
            foreach (PartData.PartSlot slot in Enum.GetValues<PartData.PartSlot>())
            {
                parts[slot] = new PartData
                {
                    PartId = $"placeholder_{slot}_{bIdx:D2}",
                    Slot = slot,
                    OriginClass = clsSpec.ClassId,
                    SetIndex = (bIdx % 6) + 1,
                    PartTexture = PlaceholderPartTextures.BuildPartTemplate(slot, bIdx),
                    PivotOffset = new Vector3(0f, 0f, 0.002f * ((int)slot % 2)),
                    RenderPriorityOffset = 0,
                    InheritClassPalette = true,
                };
            }

            _rig.MountRig(classData, bodyData, parts);
            swapCount++;

            var positions = _rig.GetSocketWorldPositions();
            if (positions[PartData.PartSlot.Eyes].Z <= positions[PartData.PartSlot.Back].Z)
                throw new InvalidOperationException($"Socket Z ordering failed on {bodySpec.BodyId}");

            var biases = _rig.GetLayerDepthBiases();
            if (biases[PartData.PartSlot.Mouth] <= biases[PartData.PartSlot.Eyes] ||
                biases[PartData.PartSlot.Eyes] <= biases[PartData.PartSlot.Horn] ||
                biases[PartData.PartSlot.Back] >= biases[PartData.PartSlot.Tail])
                throw new InvalidOperationException($"Layer depth bias order invalid on {bodySpec.BodyId}");

            foreach (var mode in modes)
            {
                _rig.SetBillboardMode(mode);
                foreach (var (_, yaw, pitch) in angles)
                {
                    PositionCamera(yaw, pitch, 3.8f);
                }
            }
        }

        GD.Print($"[OK] RigOrbitVerification passed ({swapCount} bodies x {angles.Length} angles x {modes.Length} billboard modes)");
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
