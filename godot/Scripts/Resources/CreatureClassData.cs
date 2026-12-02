#nullable enable
using Godot;
using Godot.Collections;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class CreatureClassData : Resource
{
    [Export] public string ClassId { get; set; } = "Class_01";
    [Export] public Color OutlineColor { get; set; } = new("1c1e26");
    [Export] public Color PrimaryColor { get; set; } = new("4caed8");
    [Export] public Color SecondaryColor { get; set; } = new("76ecff");
    [Export] public Color ShadowColor { get; set; } = new("2a5c8a");
    [Export] public Color HighlightColor { get; set; } = new("94e2f4");
    [Export] public Color BellyColor { get; set; } = new("f8f0da");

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
            OutlineColor = new Color(spec.HexOutline),
            PrimaryColor = new Color(spec.HexPrimary),
            SecondaryColor = new Color(spec.HexSecondary),
            ShadowColor = new Color(spec.HexShadow),
            HighlightColor = new Color(spec.HexHighlight),
            BellyColor = new Color(spec.HexBelly),
            BaseHp = spec.BaseHp,
            BaseSpeed = spec.BaseSpeed,
            BasePower = spec.BasePower,
            BaseGuard = spec.BaseGuard,
            BaseFocus = spec.BaseFocus,
            AdvantageMultipliers = mults,
        };
    }
}
