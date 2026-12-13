#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;

namespace ProjectMenagerie.Game;

/// <summary>
/// 3D-stage view of a V6 bean creature: a ModularBeanRig2D rendered in a SubViewport onto a
/// billboard quad. Replaces the legacy ModularCreature3D for the lab, breeding and summoning.
/// Fed directly from the core genome so generator and breeding output render their real parts.
/// </summary>
public partial class BeanCreatureView3D : Node3D
{
    public ModularCreature3D.BillboardModeKind BillboardMode { get; set; } = ModularCreature3D.BillboardModeKind.FixedY;

    private SubViewport? _vp;
    private ModularBeanRig2D? _rig;
    private MeshInstance3D? _quad;
    private ShaderMaterial? _mat;
    private float _t;
    private string _pose = "ready";

    public override void _Ready() => EnsureBuilt();

    private void EnsureBuilt()
    {
        if (_quad != null) return;
        _vp = new SubViewport
        {
            Size = new Vector2I(256, 256),
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
        };
        AddChild(_vp);

        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/creature_billboard.gdshader") };
        _mat.SetShaderParameter("sprite_tex", _vp.GetTexture());
        _quad = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(1.5f, 1.5f) },
            MaterialOverride = _mat,
            Position = new Vector3(0, 0.72f, 0),
        };
        AddChild(_quad);
        SetBillboardMode(BillboardMode);
    }

    public void SetBillboardMode(ModularCreature3D.BillboardModeKind mode)
    {
        BillboardMode = mode;
        // The creature_billboard shader always faces the camera on Y; other modes just toggle visibility cues.
        if (_quad != null) _quad.RotationDegrees = Vector3.Zero;
    }

    public void SetPose(string pose) => _pose = pose;

    /// <summary>Mounts a core genome. harmony decides how part colors mix between classes.</summary>
    public void Mount(ModularGenomeData g, ColorHarmonyKind harmony, CreatureRegistry reg)
    {
        EnsureBuilt();
        _rig?.QueueFree();

        _rig = new ModularBeanRig2D
        {
            AssetRootPath = "res://assets/creatures/bean_v6",
            Position = new Vector2(128, 150),
            Scale = new Vector2(1.0f, 1.0f),
        };
        _vp!.AddChild(_rig);

        string creatureClass = g.CreatureClass.Dominant;
        _rig.PartRamps["Body"] = RampFor(reg, creatureClass);
        _rig.PartRamps["Leg"] = RampFor(reg, creatureClass);

        // ClassUnified: every part uses the creature class ramp.
        // AccentPreserved / SplitComplement: parts keep the ramp of the class they came from.
        bool unified = harmony == ColorHarmonyKind.ClassUnified;
        _rig.PartRamps["Tail"] = RampFor(reg, unified ? creatureClass : PartClass(g.Tail.Dominant, creatureClass));
        _rig.PartRamps["Mantle"] = RampFor(reg, unified ? creatureClass : PartClass(g.Back.Dominant, creatureClass));
        _rig.PartRamps["Crest"] = RampFor(reg, unified ? creatureClass : PartClass(g.Ears.Dominant, creatureClass));

        _rig.LoadPartSet(BeanLoadoutMapper.FromGenome(g));
        _rig.SetEyeExpression(_pose);
        _rig.SetMawExpression(_pose);
    }

    private static string PartClass(string partId, string fallback)
    {
        int i = partId.IndexOf("_c", System.StringComparison.Ordinal);
        if (i < 0 || i + 4 > partId.Length || !int.TryParse(partId.Substring(i + 2, 2), out int n)) return fallback;
        return $"Class_{n:D2}";
    }

    private static (Color Shadow, Color Mid, Color Hi) RampFor(CreatureRegistry reg, string classId)
    {
        CreatureClassData c = reg.GetClass(classId);
        return c.PaletteVariant == 1
            ? (c.ShadowColorShiny, c.PrimaryColorShiny, c.HighlightColorShiny)
            : (c.ShadowColor, c.PrimaryColor, c.HighlightColor);
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        _rig?.Animate((float)delta, _t, true, _pose);
    }
}
