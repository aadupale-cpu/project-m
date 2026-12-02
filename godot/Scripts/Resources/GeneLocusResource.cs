#nullable enable
using Godot;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

/// <summary>
/// Single Mendelian gene locus storing Dominant (D), Recessive 1 (R1), and Recessive 2 (R2) allele IDs.
/// </summary>
[GlobalClass]
public partial class GeneLocusResource : Resource
{
    [Export] public string Dominant { get; set; } = string.Empty;
    [Export] public string Recessive1 { get; set; } = string.Empty;
    [Export] public string Recessive2 { get; set; } = string.Empty;

    public bool IsHomozygous => Dominant == Recessive1 && Dominant == Recessive2;

    public GeneLocus ToCore() => new(Dominant, Recessive1, Recessive2);

    public static GeneLocusResource Pure(string alleleId) => new()
    {
        Dominant = alleleId,
        Recessive1 = alleleId,
        Recessive2 = alleleId,
    };

    public static GeneLocusResource FromCore(GeneLocus locus) => new()
    {
        Dominant = locus.Dominant,
        Recessive1 = locus.Recessive1,
        Recessive2 = locus.Recessive2,
    };
}
