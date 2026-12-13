#nullable enable
using Godot;

namespace Liela.Visuals;

public enum BeanAttackVariant
{
    HeavyTackle,
    ArcaneBurst,
}

public sealed class BeanBattleAnimator
{
    public void SetFaintedGhost(bool isFainted) { }
    public void PlayAttack(BeanAttackVariant variant, float direction) { }
}

public partial class ModularBeanRig2D : Node2D
{
    public string AssetRootPath { get; set; } = string.Empty;
    public BeanBattleAnimator? BattleAnimator { get; set; } = new();

    public sealed record BeanPartLoadout(
        string BodyType,
        string Archetype,
        int VariantIndex,
        string EyesClass,
        int EyesIndex,
        string MawClass,
        int MawIndex,
        string CrestClass,
        int CrestIndex,
        string LimbsClass,
        int LimbsIndex,
        string MantleClass,
        int MantleIndex,
        string TailClass,
        int TailIndex);

    public void LoadPartSet(BeanPartLoadout loadout) { }
}
