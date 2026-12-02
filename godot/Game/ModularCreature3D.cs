#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Perspective-safe 2.5D/3D modular creature assembler driven by BodyData socket Marker3D nodes
/// and directional ShaderMaterial palette swapping without 2D Z-fighting across camera orbits/tilts.
/// </summary>
[GlobalClass]
public partial class ModularCreature3D : Node3D
{
    public enum BillboardModeKind
    {
        Disabled = 0,
        FixedY = 1,
        Enabled = 2,
    }

    [Export] public BillboardModeKind BillboardMode { get; set; } = BillboardModeKind.FixedY;
    [Export] public float SpritePixelSize { get; set; } = 0.018f;
    [Export] public CreatureGenomeResource? InitialGenome { get; set; }

    private static readonly (PartData.PartSlot Slot, string SocketName, int DefaultPrio)[] SlotDefs =
    {
        (PartData.PartSlot.Back, "SocketBack", -2),
        (PartData.PartSlot.Tail, "SocketTail", -1),
        (PartData.PartSlot.Ears, "SocketEars", 1),
        (PartData.PartSlot.Horn, "SocketHorn", 2),
        (PartData.PartSlot.Eyes, "SocketEyes", 3),
        (PartData.PartSlot.Mouth, "SocketMouth", 4),
    };

    private Sprite3D _bodyVisual = null!;
    private ShaderMaterial _bodyMat = null!;
    private Shader _partShader = null!;

    private readonly Dictionary<PartData.PartSlot, Marker3D> _sockets = new();
    private readonly Dictionary<PartData.PartSlot, Sprite3D> _partVisuals = new();
    private readonly Dictionary<PartData.PartSlot, ShaderMaterial> _partMats = new();
    private readonly Dictionary<PartData.PartSlot, int> _basePriorities = new();

    private CreatureClassData? _activeClass;
    private bool _wired;

    public override void _Ready()
    {
        EnsureNodeWiring();
        SetBillboardMode(BillboardMode);
        if (InitialGenome != null)
            LoadGenome(InitialGenome);
    }

    public void EnsureNodeWiring()
    {
        if (_wired) return;
        _partShader = GD.Load<Shader>("res://Shaders/modular_part_spatial.gdshader");
        _bodyVisual = GetNode<Sprite3D>("BodyVisual");
        _bodyVisual.PixelSize = SpritePixelSize;
        _bodyVisual.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        _bodyMat = CreatePartMaterial(0);
        _bodyVisual.MaterialOverride = _bodyMat;

        foreach (var (slot, socketName, defPrio) in SlotDefs)
        {
            Marker3D marker = GetNode<Marker3D>(socketName);
            Sprite3D spr = marker.GetNode<Sprite3D>("PartVisual");
            spr.PixelSize = SpritePixelSize;
            spr.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
            ShaderMaterial mat = CreatePartMaterial(defPrio);
            spr.MaterialOverride = mat;

            _sockets[slot] = marker;
            _partVisuals[slot] = spr;
            _partMats[slot] = mat;
            _basePriorities[slot] = defPrio;
        }
        _wired = true;
    }

    public void LoadGenome(CreatureGenomeResource genome)
    {
        EnsureNodeWiring();
        _activeClass = genome.CreatureClass;
        if (genome.Body != null)
            ApplyBodyLayout(genome.Body);

        foreach (var (slot, _, _) in SlotDefs)
        {
            PartData? part = genome.GetEquippedPart(slot);
            if (part != null) SwapPart(part);
        }

        if (_activeClass != null)
            ApplyClassPalette(_activeClass);
    }

    public void MountRig(
        CreatureClassData classData,
        BodyData bodyData,
        IReadOnlyDictionary<PartData.PartSlot, PartData> parts)
    {
        EnsureNodeWiring();
        _activeClass = classData;
        ApplyBodyLayout(bodyData);
        foreach (var kv in parts)
            SwapPart(kv.Value);
        ApplyClassPalette(classData);
    }

    public void ApplyBodyLayout(BodyData body)
    {
        EnsureNodeWiring();
        _bodyVisual.Texture = body.BodyTexture;
        _bodyVisual.PixelSize = ComputeSlotPixelSize(body.BodyTexture, 64);
        _bodyVisual.Scale = body.BodyScale;
        _bodyVisual.SortingOffset = 0f;
        if (body.BodyTexture != null) _bodyMat.SetShaderParameter("sprite_tex", body.BodyTexture);
        _bodyMat.SetShaderParameter("depth_layer_bias", 0.0f);

        foreach (var (slot, _, _) in SlotDefs)
        {
            SocketTransformData t = body.GetSocket(slot);
            Marker3D marker = _sockets[slot];
            marker.Position = t.Position;
            marker.RotationDegrees = t.RotationDegrees;
            marker.Scale = t.Scale;
            _basePriorities[slot] = t.BaseRenderPriority;
            ApplyLayerPriority(slot, t.BaseRenderPriority, 0);
        }
    }

    public void SwapPart(PartData part)
    {
        EnsureNodeWiring();
        Sprite3D spr = _partVisuals[part.Slot];
        ShaderMaterial mat = _partMats[part.Slot];
        spr.Texture = part.PartTexture;
        spr.PixelSize = ComputeSlotPixelSize(part.PartTexture, GetLegacySlotRefWidth(part.Slot));
        spr.Position = part.PivotOffset;
        if (part.PartTexture != null) mat.SetShaderParameter("sprite_tex", part.PartTexture);
        mat.SetShaderParameter("enable_palette_swap", part.InheritClassPalette ? 1.0f : 0.0f);

        int basePrio = _basePriorities.GetValueOrDefault(part.Slot, 0);
        ApplyLayerPriority(part.Slot, basePrio, part.RenderPriorityOffset);
    }

    private float ComputeSlotPixelSize(Texture2D? tex, int legacyRefWidth)
    {
        if (tex == null) return SpritePixelSize;
        int w = tex.GetWidth();
        if (w <= 0) return SpritePixelSize;
        return SpritePixelSize * ((float)legacyRefWidth / w);
    }

    private static int GetLegacySlotRefWidth(PartData.PartSlot slot) => slot switch
    {
        PartData.PartSlot.Eyes => 44,
        PartData.PartSlot.Ears => 48,
        PartData.PartSlot.Mouth => 28,
        PartData.PartSlot.Horn => 40,
        PartData.PartSlot.Back => 48,
        PartData.PartSlot.Tail => 40,
        _ => 48,
    };

    public void ApplyClassPalette(CreatureClassData classData)
    {
        EnsureNodeWiring();
        _activeClass = classData;
        SetPaletteUniforms(_bodyMat, classData);
        foreach (ShaderMaterial mat in _partMats.Values)
            SetPaletteUniforms(mat, classData);
    }

    /// <summary>
    /// Applies cohesive color harmony rules across the body and 6 modular part layers:
    /// - ClassUnified: all parts inherit the creature's primary & secondary class palette.
    /// - AccentPreserved: body & primary fur use creature class, while cross-class parts keep their origin class secondary accent.
    /// - SplitComplement: blends creature primary ramp with origin-class accent softened toward creature belly tone.
    /// </summary>
    public void ApplyColorHarmony(
        CreatureClassData primaryClass,
        ColorHarmonyKind harmony,
        Godot.Collections.Dictionary<PartData.PartSlot, PartData?> equippedParts,
        CreatureRegistry registry)
    {
        EnsureNodeWiring();
        _activeClass = primaryClass;
        SetPaletteUniforms(_bodyMat, primaryClass);

        foreach (var (slot, _, _) in SlotDefs)
        {
            ShaderMaterial mat = _partMats[slot];
            SetPaletteUniforms(mat, primaryClass);

            if (harmony == ColorHarmonyKind.ClassUnified) continue;
            if (!equippedParts.TryGetValue(slot, out PartData? part) || part == null) continue;
            if (part.OriginClass == primaryClass.ClassId) continue;

            CreatureClassData originCls = registry.GetClass(part.OriginClass);
            Color blendedAccent = harmony == ColorHarmonyKind.AccentPreserved
                ? originCls.SecondaryColor
                : originCls.SecondaryColor.Lerp(primaryClass.SecondaryColor, 0.45f);
            mat.SetShaderParameter("secondary_color", blendedAccent);
        }
    }

    public void SetBillboardMode(BillboardModeKind mode)
    {
        EnsureNodeWiring();
        BillboardMode = mode;
        _bodyMat.SetShaderParameter("billboard_mode", (int)mode);
        foreach (ShaderMaterial mat in _partMats.Values)
            mat.SetShaderParameter("billboard_mode", (int)mode);
    }

    public void SetFacingFlipX(bool flip)
    {
        EnsureNodeWiring();
        float f = flip ? 1.0f : 0.0f;
        _bodyMat.SetShaderParameter("flip_x", f);
        foreach (ShaderMaterial mat in _partMats.Values)
            mat.SetShaderParameter("flip_x", f);
    }

    public IReadOnlyDictionary<PartData.PartSlot, Vector3> GetSocketWorldPositions()
    {
        EnsureNodeWiring();
        var map = new Dictionary<PartData.PartSlot, Vector3>();
        foreach (var kv in _sockets)
            map[kv.Key] = kv.Value.GlobalPosition;
        return map;
    }

    public IReadOnlyDictionary<PartData.PartSlot, float> GetLayerDepthBiases()
    {
        EnsureNodeWiring();
        var map = new Dictionary<PartData.PartSlot, float>();
        foreach (var kv in _partMats)
            map[kv.Key] = kv.Value.GetShaderParameter("depth_layer_bias").AsSingle();
        return map;
    }

    private ShaderMaterial CreatePartMaterial(int renderPriority) => new()
    {
        Shader = _partShader,
        RenderPriority = renderPriority,
    };

    private void ApplyLayerPriority(PartData.PartSlot slot, int basePrio, int offset)
    {
        int prio = basePrio + offset;
        Sprite3D spr = _partVisuals[slot];
        ShaderMaterial mat = _partMats[slot];
        spr.SortingOffset = prio * 0.01f;
        mat.RenderPriority = prio;
        mat.SetShaderParameter("depth_layer_bias", (float)prio);
    }

    private static void SetPaletteUniforms(ShaderMaterial mat, CreatureClassData cls)
    {
        mat.SetShaderParameter("outline_color", cls.OutlineColor);
        mat.SetShaderParameter("shadow_color", cls.ShadowColor);
        mat.SetShaderParameter("primary_color", cls.PrimaryColor);
        mat.SetShaderParameter("highlight_color", cls.HighlightColor);
        mat.SetShaderParameter("belly_color", cls.BellyColor);
        mat.SetShaderParameter("secondary_color", cls.SecondaryColor);
        mat.SetShaderParameter("use_shiny_palette", cls.PaletteVariant == 1);
        mat.SetShaderParameter("outline_color_shiny", cls.OutlineColorShiny);
        mat.SetShaderParameter("shadow_color_shiny", cls.ShadowColorShiny);
        mat.SetShaderParameter("primary_color_shiny", cls.PrimaryColorShiny);
        mat.SetShaderParameter("highlight_color_shiny", cls.HighlightColorShiny);
        mat.SetShaderParameter("belly_color_shiny", cls.BellyColorShiny);
        mat.SetShaderParameter("secondary_color_shiny", cls.SecondaryColorShiny);
    }
}
