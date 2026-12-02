#nullable enable
using Godot;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Game.Resources;

[GlobalClass]
public partial class SocketTransformData : Resource
{
    [Export] public Vector3 Position { get; set; } = Vector3.Zero;
    [Export] public Vector3 RotationDegrees { get; set; } = Vector3.Zero;
    [Export] public Vector3 Scale { get; set; } = Vector3.One;
    [Export] public int BaseRenderPriority { get; set; }

    public static SocketTransformData FromCore(SocketPose3D pose) => new()
    {
        Position = new Vector3(pose.Px, pose.Py, pose.Pz),
        RotationDegrees = new Vector3(pose.Rx, pose.Ry, pose.Rz),
        Scale = new Vector3(pose.Sx, pose.Sy, pose.Sz),
        BaseRenderPriority = pose.BasePriority,
    };
}
