#nullable enable
using Godot;
using Godot.Collections;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class BodyData : Resource
{
    [Export] public string BodyId { get; set; } = "body_01";
    [Export] public Texture2D? BodyTexture { get; set; }
    [Export] public Mesh? BodyMesh { get; set; }
    [Export] public Vector3 BodyScale { get; set; } = Vector3.One;
    [Export] public Dictionary<PartData.PartSlot, SocketTransformData> SocketTransforms { get; set; } = new();

    public SocketTransformData GetSocket(PartData.PartSlot slot)
    {
        if (SocketTransforms.TryGetValue(slot, out SocketTransformData? t) && t != null)
            return t;
        return new SocketTransformData();
    }

    public static BodyData FromSpec(BodySocketSpec spec, Texture2D? bodyTex = null)
    {
        var map = new Dictionary<PartData.PartSlot, SocketTransformData>();
        foreach (var kv in spec.Sockets)
        {
            map[(PartData.PartSlot)(int)kv.Key] = SocketTransformData.FromCore(kv.Value);
        }
        return new BodyData
        {
            BodyId = spec.BodyId,
            BodyTexture = bodyTex,
            BodyScale = new Vector3(spec.AspectWidth, spec.AspectHeight, 1f),
            SocketTransforms = map,
        };
    }
}
