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

public enum ClassType
{
    Basic,
    Rare,
}

public sealed record ClassSpec(
    string ClassId,
    string Name,
    ClassType Type,
    string HexOutline,
    string HexShadow,
    string HexPrimary,
    string HexHighlight,
    string HexBelly,
    string HexSecondary,
    string? HexOutlineShiny,
    string? HexShadowShiny,
    string? HexPrimaryShiny,
    string? HexHighlightShiny,
    string? HexBellyShiny,
    string? HexSecondaryShiny,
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
        "Class_01", "Class_02", "Class_03",
        "Class_04", "Class_05", "Class_06",
        "Class_07", "Class_08", "Class_09",
    };

    public static readonly string[] BasicClassIds =
    {
        "Class_01", "Class_02", "Class_03",
        "Class_04", "Class_05", "Class_06",
    };

    public static readonly string[] RareClassIds =
    {
        "Class_07", "Class_08", "Class_09",
    };

    public static readonly IReadOnlyList<ClassSpec> All = new[]
    {
        // === Basic triplet 1: Aerial <-> Dragon <-> Marine ===
        new ClassSpec("Class_01", "Aerial", ClassType.Basic,
            "#1c1e26", "#4a6fa5", "#8fb8d8", "#c8e0f0", "#e8f0f8", "#b8d4ff",
            "#0a0a2e", "#1a1a4e", "#2a2a6e", "#3a3a8e", "#4a4aae", "#00008b",
            145, 31, 31, 29, 25, BuildMatrix("Class_01", "Class_02", "Class_03")),
        new ClassSpec("Class_02", "Dragon", ClassType.Basic,
            "#1c1e26", "#6f3a8a", "#a86ec8", "#d8aee8", "#f0d0f8", "#e8b0ff",
            "#1c1e26", "#4a0000", "#8b0000", "#c02020", "#e04040", "#ff4040",
            140, 31, 34, 26, 25, BuildMatrix("Class_02", "Class_03", "Class_01")),
        new ClassSpec("Class_03", "Marine", ClassType.Basic,
            "#1c1e26", "#2a4a6a", "#4a8fc0", "#8abfe8", "#c8e8f8", "#a8d8ff",
            "#1c1e26", "#b0d0e8", "#c0e0f0", "#e8f0f8", "#f0f8ff", "#b0e0ff",
            161, 30, 32, 30, 24, BuildMatrix("Class_03", "Class_01", "Class_02")),

        // === Basic triplet 2: Fauna <-> Flora <-> Insectoid ===
        new ClassSpec("Class_04", "Fauna", ClassType.Basic,
            "#1c1e26", "#5a3a1a", "#8b5a2b", "#c08a4a", "#e0b070", "#ffec6e",
            "#1c1e26", "#1a1a1a", "#2a2a2a", "#3a3a3a", "#4a4a4a", "#5a5a5a",
            136, 35, 30, 25, 25, BuildMatrix("Class_04", "Class_05", "Class_06")),
        new ClassSpec("Class_05", "Flora", ClassType.Basic,
            "#1c1e26", "#2a5a2a", "#4caf50", "#7ccf7c", "#a8e8a8", "#bcf476",
            "#1c1e26", "#e8a060", "#f0c080", "#f8d8a0", "#fce0c0", "#ffcc99",
            161, 28, 33, 34, 24, BuildMatrix("Class_05", "Class_06", "Class_04")),
        new ClassSpec("Class_06", "Insectoid", ClassType.Basic,
            "#1c1e26", "#5a1a1a", "#dc2626", "#f04a4a", "#f07a7a", "#ffa648",
            "#1c1e26", "#2a3a1a", "#556b2f", "#6f8c4f", "#8aac6f", "#7a9a4f",
            141, 31, 32, 26, 28, BuildMatrix("Class_06", "Class_04", "Class_05")),

        // === Rare triplet: Cyber <-> Nox <-> Lux (reuse basic-class part graphics) ===
        new ClassSpec("Class_07", "Cyber", ClassType.Rare,
            "#1c1e26", "#4a5a6a", "#708090", "#90a0b0", "#b0c0d0", "#a0b0c0",
            "#1c1e26", "#3a1a20", "#722f37", "#9a4f57", "#c06f77", "#a04f57",
            145, 31, 31, 29, 25, BuildMatrix("Class_07", "Class_08", "Class_09")),
        new ClassSpec("Class_08", "Nox", ClassType.Rare,
            "#1c1e26", "#0a0a0a", "#1a1a1a", "#2a2a2a", "#3a3a3a", "#4a4a4a",
            "#0a0a0a", "#000000", "#0a0a0a", "#0a0a0a", "#0a0a0a", "#00ff00",
            140, 31, 34, 26, 25, BuildMatrix("Class_08", "Class_09", "Class_07")),
        new ClassSpec("Class_09", "Lux", ClassType.Rare,
            "#1c1e26", "#e8d080", "#f0e68c", "#e6e6fa", "#ffb6c1", "#d0b0ff",
            "#1c1e26", "#e08060", "#ff7f50", "#ff9f70", "#ffbf90", "#ff8c69",
            161, 30, 32, 30, 24, BuildMatrix("Class_09", "Class_07", "Class_08")),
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

    public static bool IsBasicClass(string classId) => BasicClassIds.Contains(classId);
    public static bool IsRareClass(string classId) => RareClassIds.Contains(classId);

    /// <summary>
    /// For rare classes that have no dedicated part graphics, map to the basic class
    /// whose part assets should be used when rendering or generating part alleles.
    /// Class_07(Cyber) -> Class_01(Aerial), Class_08(Nox) -> Class_02(Dragon),
    /// Class_09(Lux) -> Class_03(Marine). Basic classes map to themselves.
    /// </summary>
    public static int BasicClassIndexForParts(string classId)
    {
        return classId switch
        {
            "Class_07" => 1,
            "Class_08" => 2,
            "Class_09" => 3,
            _ => int.Parse(classId.AsSpan(7)),
        };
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
