#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public enum PartSlotKind
{
    Eyes = 0,
    Ears = 1,
    Mouth = 2,
    Horn = 3,
    Back = 4,
    Tail = 5,
}

public readonly record struct SocketPose3D(
    float Px, float Py, float Pz,
    float Rx, float Ry, float Rz,
    float Sx, float Sy, float Sz,
    int BasePriority);

public sealed record BodySocketSpec(
    string BodyId,
    float AspectWidth,
    float AspectHeight,
    string SilhouetteKind,
    IReadOnlyDictionary<PartSlotKind, SocketPose3D> Sockets);

public sealed record ClassSpec(
    string ClassId,
    string HexOutline,
    string HexShadow,
    string HexPrimary,
    string HexHighlight,
    string HexBelly,
    string HexSecondary,
    int BaseHp,
    int BaseSpeed,
    int BasePower,
    int BaseGuard,
    int BaseFocus,
    IReadOnlyDictionary<string, float> AdvantageMults);

public static class ClassCatalog
{
    public static readonly string[] AllClassIds =
    {
        "Class_01", "Class_02", "Class_03", "Class_04", "Class_05", "Class_06",
    };

    public static readonly IReadOnlyList<ClassSpec> All = new[]
    {
        new ClassSpec("Class_01", "#1c1e26", "#2a5c8a", "#4caed8", "#94e2f4", "#f8f0da", "#76ecff",
            145, 31, 31, 29, 25, BuildMatrix("Class_01", "Class_02", "Class_03")),
        new ClassSpec("Class_02", "#1c1e26", "#98362a", "#f27e38", "#ffc05c", "#fceac2", "#ffa648",
            140, 31, 34, 26, 25, BuildMatrix("Class_02", "Class_03", "Class_01")),
        new ClassSpec("Class_03", "#1c1e26", "#2e6c4e", "#5cc080", "#b0ea98", "#f8f0da", "#bcf476",
            161, 30, 32, 30, 24, BuildMatrix("Class_03", "Class_01", "Class_02")),
        new ClassSpec("Class_04", "#1c1e26", "#926226", "#eeb242", "#ffe080", "#fcf4d4", "#ffec6e",
            136, 35, 30, 25, 25, BuildMatrix("Class_04", "Class_05", "Class_06")),
        new ClassSpec("Class_05", "#1c1e26", "#52586c", "#98a0b2", "#d8dce2", "#f4eee0", "#e0d6b8",
            161, 28, 33, 34, 24, BuildMatrix("Class_05", "Class_06", "Class_04")),
        new ClassSpec("Class_06", "#1c1e26", "#4e347c", "#9868d4", "#cca4f2", "#f2e8f6", "#d492ff",
            141, 31, 32, 26, 28, BuildMatrix("Class_06", "Class_04", "Class_05")),
    };

    private static IReadOnlyDictionary<string, float> BuildMatrix(string self, string beats, string weakTo)
    {
        var map = new Dictionary<string, float>(StringComparer.Ordinal);
        foreach (string other in AllClassIds)
        {
            map[other] = other == self ? 1.10f : other == beats ? 1.25f : other == weakTo ? 0.80f : 1.00f;
        }
        return map;
    }

    public static ClassSpec Get(string classId)
    {
        foreach (ClassSpec c in All)
        {
            if (c.ClassId == classId) return c;
        }
        return All[0];
    }
}

public static class BodySocketCatalog
{
    public static readonly IReadOnlyList<BodySocketSpec> All = BuildAll23Bodies();

    private static IReadOnlyList<BodySocketSpec> BuildAll23Bodies()
    {
        string[] kinds = { "bean", "elongated", "plump", "bastion" };
        var list = new List<BodySocketSpec>(23);
        for (int i = 1; i <= 23; i++)
        {
            string id = $"body_{i:D2}";
            int band = (i - 1) / 6; // 0..3
            int step = (i - 1) % 6;
            string kind = kinds[Math.Min(band, kinds.Length - 1)];

            float w = band switch
            {
                0 => 0.96f + step * 0.04f,
                1 => 1.18f + step * 0.04f,
                2 => 0.90f + step * 0.03f,
                _ => 1.12f + step * 0.05f,
            };
            float h = band switch
            {
                0 => 0.88f + step * 0.025f,
                1 => 0.76f + step * 0.02f,
                2 => 1.04f + step * 0.04f,
                _ => 0.94f + step * 0.035f,
            };
            float arch = (step - 2.5f) * 0.02f;
            float partScale = 0.94f + (step % 3) * 0.06f;

            var sockets = new Dictionary<PartSlotKind, SocketPose3D>
            {
                [PartSlotKind.Back] = new(-0.11f * w, (0.17f + arch) * h, -0.16f, 0f, 0f, -6f + step, partScale, partScale, 1f, -2),
                [PartSlotKind.Tail] = new(-0.37f * w, (0.03f + arch * 0.5f) * h, -0.12f, 0f, 0f, 8f - step * 2f, partScale, partScale, 1f, -1),
                [PartSlotKind.Ears] = new(-0.02f * w, (0.29f + arch) * h, 0.04f, 0f, 0f, 0f, partScale, partScale, 1f, 1),
                [PartSlotKind.Horn] = new(0.08f * w, (0.35f + arch) * h, 0.07f, 0f, 0f, -4f + step, partScale, partScale, 1f, 2),
                [PartSlotKind.Eyes] = new(0.19f * w, (0.09f + arch * 0.5f) * h, 0.17f, 0f, 0f, 0f, partScale, partScale, 1f, 3),
                [PartSlotKind.Mouth] = new(0.23f * w, (-0.05f + arch * 0.3f) * h, 0.19f, 0f, 0f, 0f, partScale, partScale, 1f, 4),
            };
            list.Add(new BodySocketSpec(id, w, h, kind, sockets));
        }
        return list;
    }

    public static BodySocketSpec Get(string bodyId)
    {
        foreach (BodySocketSpec b in All)
        {
            if (b.BodyId == bodyId) return b;
        }
        return All[0];
    }
}
