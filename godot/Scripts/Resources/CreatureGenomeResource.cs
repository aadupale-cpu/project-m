#nullable enable
using Godot;
using Godot.Collections;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class CreatureGenomeResource : Resource
{
    [Export] public string GenomeId { get; set; } = "genome_unnamed";
    [Export(PropertyHint.Enum, "ClassUnified,AccentPreserved,SplitComplement")]
    public int ColorHarmonyMode { get; set; } = (int)ColorHarmonyKind.ClassUnified;

    [ExportGroup("8 Independent Mendelian Gene Loci (D / R1 / R2)")]
    [Export] public GeneLocusResource? CreatureClassLocus { get; set; }
    [Export] public GeneLocusResource? BodyLocus { get; set; }
    [Export] public GeneLocusResource? EyesLocus { get; set; }
    [Export] public GeneLocusResource? EarsLocus { get; set; }
    [Export] public GeneLocusResource? MouthLocus { get; set; }
    [Export] public GeneLocusResource? HornLocus { get; set; }
    [Export] public GeneLocusResource? BackLocus { get; set; }
    [Export] public GeneLocusResource? TailLocus { get; set; }

    [ExportGroup("Resolved Resource References")]
    [Export] public CreatureClassData? CreatureClass { get; set; }
    [Export] public BodyData? Body { get; set; }
    [Export] public Dictionary<PartData.PartSlot, PartData?> DominantParts { get; set; } = new();
    [Export] public Dictionary<PartData.PartSlot, PartData?> Recessive1Parts { get; set; } = new();
    [Export] public Dictionary<PartData.PartSlot, PartData?> Recessive2Parts { get; set; } = new();

    public bool IsPureHomozygous =>
        CreatureClassLocus is { IsHomozygous: true } &&
        BodyLocus is { IsHomozygous: true } &&
        EyesLocus is { IsHomozygous: true } &&
        EarsLocus is { IsHomozygous: true } &&
        MouthLocus is { IsHomozygous: true } &&
        HornLocus is { IsHomozygous: true } &&
        BackLocus is { IsHomozygous: true } &&
        TailLocus is { IsHomozygous: true };

    public PartData? GetEquippedPart(PartData.PartSlot slot)
    {
        return DominantParts.TryGetValue(slot, out PartData? part) ? part : null;
    }

    public GeneLocusResource? GetPartLocus(PartData.PartSlot slot) => slot switch
    {
        PartData.PartSlot.Eyes => EyesLocus,
        PartData.PartSlot.Ears => EarsLocus,
        PartData.PartSlot.Mouth => MouthLocus,
        PartData.PartSlot.Horn => HornLocus,
        PartData.PartSlot.Back => BackLocus,
        PartData.PartSlot.Tail => TailLocus,
        _ => null,
    };

    public ModularGenomeData ToCoreGenome()
    {
        string clsId = CreatureClassLocus?.Dominant ?? CreatureClass?.ClassId ?? "Class_01";
        string bodyId = BodyLocus?.Dominant ?? Body?.BodyId ?? "body_01";

        GeneLocus ResolveSlot(PartData.PartSlot slot, GeneLocusResource? res)
        {
            if (res != null && !string.IsNullOrEmpty(res.Dominant))
                return res.ToCore();
            string d = DominantParts.TryGetValue(slot, out PartData? pd) && pd != null ? pd.PartId : string.Empty;
            string r1 = Recessive1Parts.TryGetValue(slot, out PartData? p1) && p1 != null ? p1.PartId : d;
            string r2 = Recessive2Parts.TryGetValue(slot, out PartData? p2) && p2 != null ? p2.PartId : d;
            return new GeneLocus(d, r1, r2);
        }

        return new ModularGenomeData(
            GenomeId: GenomeId,
            CreatureClass: CreatureClassLocus?.ToCore() ?? GeneLocus.Pure(clsId),
            Body: BodyLocus?.ToCore() ?? GeneLocus.Pure(bodyId),
            Eyes: ResolveSlot(PartData.PartSlot.Eyes, EyesLocus),
            Ears: ResolveSlot(PartData.PartSlot.Ears, EarsLocus),
            Mouth: ResolveSlot(PartData.PartSlot.Mouth, MouthLocus),
            Horn: ResolveSlot(PartData.PartSlot.Horn, HornLocus),
            Back: ResolveSlot(PartData.PartSlot.Back, BackLocus),
            Tail: ResolveSlot(PartData.PartSlot.Tail, TailLocus),
            ColorHarmony: (ColorHarmonyKind)ColorHarmonyMode);
    }

    public static CreatureGenomeResource FromCoreGenome(ModularGenomeData core)
    {
        return new CreatureGenomeResource
        {
            GenomeId = core.GenomeId,
            ColorHarmonyMode = (int)core.ColorHarmony,
            CreatureClassLocus = GeneLocusResource.FromCore(core.CreatureClass),
            BodyLocus = GeneLocusResource.FromCore(core.Body),
            EyesLocus = GeneLocusResource.FromCore(core.Eyes),
            EarsLocus = GeneLocusResource.FromCore(core.Ears),
            MouthLocus = GeneLocusResource.FromCore(core.Mouth),
            HornLocus = GeneLocusResource.FromCore(core.Horn),
            BackLocus = GeneLocusResource.FromCore(core.Back),
            TailLocus = GeneLocusResource.FromCore(core.Tail),
        };
    }
}
