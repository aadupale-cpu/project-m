#nullable enable
using Godot;
using Godot.Collections;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class CreatureClassData : Resource
{
    [Export] public string ClassId { get; set; } = "Class_01";
    [Export] public string Name { get; set; } = "Aerial";
    [Export] public bool IsRareClass { get; set; } = false;

    [ExportGroup("Base Palette")]
    [Export] public Color OutlineColor { get; set; } = new("1c1e26");
    [Export] public Color PrimaryColor { get; set; } = new("4caed8");
    [Export] public Color SecondaryColor { get; set; } = new("76ecff");
    [Export] public Color ShadowColor { get; set; } = new("2a5c8a");
    [Export] public Color HighlightColor { get; set; } = new("94e2f4");
    [Export] public Color BellyColor { get; set; } = new("f8f0da");

    [ExportGroup("Rare Shiny Palette")]
    [Export] public Color OutlineColorShiny { get; set; } = new("1c1e26");
    [Export] public Color PrimaryColorShiny { get; set; } = new("4caed8");
    [Export] public Color SecondaryColorShiny { get; set; } = new("76ecff");
    [Export] public Color ShadowColorShiny { get; set; } = new("2a5c8a");
    [Export] public Color HighlightColorShiny { get; set; } = new("94e2f4");
    [Export] public Color BellyColorShiny { get; set; } = new("f8f0da");

    [ExportGroup("Variant")]
    [Export] public int PaletteVariant { get; set; } = 0; // 0 = base, 1 = rare shiny

    [ExportGroup("Base Stats")]
    [Export] public int BaseHp { get; set; } = 145;
    [Export] public int BaseSpeed { get; set; } = 31;
    [Export] public int BasePower { get; set; } = 31;
    [Export] public int BaseGuard { get; set; } = 29;
    [Export] public int BaseFocus { get; set; } = 25;

    [ExportGroup("Directional Multipliers")]
    [Export] public Dictionary<string, float> AdvantageMultipliers { get; set; } = new();

    public float GetMultiplierAgainst(string targetClassId)
    {
        return AdvantageMultipliers.TryGetValue(targetClassId, out float mult) ? mult : 1.0f;
    }

    public static CreatureClassData FromSpec(ClassSpec spec)
    {
        var mults = new Dictionary<string, float>();
        foreach (var kv in spec.AdvantageMults)
            mults[kv.Key] = kv.Value;

        return new CreatureClassData
        {
            ClassId = spec.ClassId,
            Name = spec.Name,
            IsRareClass = spec.Type == ClassType.Rare,
            OutlineColor = new Color(spec.HexOutline),
            PrimaryColor = new Color(spec.HexPrimary),
            SecondaryColor = new Color(spec.HexSecondary),
            ShadowColor = new Color(spec.HexShadow),
            HighlightColor = new Color(spec.HexHighlight),
            BellyColor = new Color(spec.HexBelly),
            OutlineColorShiny = spec.HexOutlineShiny != null ? new Color(spec.HexOutlineShiny) : new Color(spec.HexOutline),
            PrimaryColorShiny = spec.HexPrimaryShiny != null ? new Color(spec.HexPrimaryShiny) : new Color(spec.HexPrimary),
            SecondaryColorShiny = spec.HexSecondaryShiny != null ? new Color(spec.HexSecondaryShiny) : new Color(spec.HexSecondary),
            ShadowColorShiny = spec.HexShadowShiny != null ? new Color(spec.HexShadowShiny) : new Color(spec.HexShadow),
            HighlightColorShiny = spec.HexHighlightShiny != null ? new Color(spec.HexHighlightShiny) : new Color(spec.HexHighlight),
            BellyColorShiny = spec.HexBellyShiny != null ? new Color(spec.HexBellyShiny) : new Color(spec.HexBelly),
            PaletteVariant = spec.Type == ClassType.Rare ? 1 : 0,
            BaseHp = spec.BaseHp,
            BaseSpeed = spec.BaseSpeed,
            BasePower = spec.BasePower,
            BaseGuard = spec.BaseGuard,
            BaseFocus = spec.BaseFocus,
            AdvantageMultipliers = mults,
        };
    }
}
