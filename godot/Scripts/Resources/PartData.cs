#nullable enable
using Godot;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class PartData : Resource
{
    public enum PartSlot
    {
        Eyes = 0,
        Ears = 1,
        Mouth = 2,
        Horn = 3,
        Back = 4,
        Tail = 5,
    }

    [Export] public string PartId { get; set; } = "part_01";
    [Export] public PartSlot Slot { get; set; } = PartSlot.Eyes;
    [Export] public string OriginClass { get; set; } = "Class_01";
    [Export(PropertyHint.Range, "1,6,1")] public int SetIndex { get; set; } = 1;

    [ExportGroup("Visuals & Socket Alignment")]
    [Export] public Texture2D? PartTexture { get; set; }
    [Export] public Mesh? PartMesh { get; set; }
    [Export] public Vector3 PivotOffset { get; set; } = Vector3.Zero;
    [Export] public int RenderPriorityOffset { get; set; }
    [Export] public bool InheritClassPalette { get; set; } = true;
    [Export] public float PairedSeparationX { get; set; }

    [ExportGroup("Card Effect Data")]
    [Export] public int CardDamage { get; set; } = 24;
    [Export] public int CardShield { get; set; }
    [Export] public int EnergyCost { get; set; } = 1;
    [Export] public string EffectTrigger { get; set; } = "on_play";
    [Export] public string ClassInteractionTag { get; set; } = "Class_01";

    public PartSlotKind ToCoreSlot() => (PartSlotKind)(int)Slot;
}
