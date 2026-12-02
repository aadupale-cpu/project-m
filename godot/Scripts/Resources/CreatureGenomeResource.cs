#nullable enable
using Godot;
using Godot.Collections;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class CreatureGenomeResource : Resource
{
    [Export] public CreatureClassData? CreatureClass { get; set; }
    [Export] public BodyData? Body { get; set; }

    [ExportGroup("Expressed Dominant Parts (D)")]
    [Export] public Dictionary<PartData.PartSlot, PartData?> DominantParts { get; set; } = new();

    [ExportGroup("Hidden Recessive Alleles (R1 / R2)")]
    [Export] public Dictionary<PartData.PartSlot, PartData?> Recessive1Parts { get; set; } = new();
    [Export] public Dictionary<PartData.PartSlot, PartData?> Recessive2Parts { get; set; } = new();

    public PartData? GetEquippedPart(PartData.PartSlot slot)
    {
        return DominantParts.TryGetValue(slot, out PartData? part) ? part : null;
    }
}
