#nullable enable
using ProjectMenagerie.Core;
using System;

namespace ProjectMenagerie.Game;

/// <summary>
/// Bridges the deterministic core genome (ModularGenomeData / ModularCreatureGenerator output)
/// to the V6 2D bean rig loadout, so generated and bred creatures render their real parts.
/// </summary>
public static class BeanLoadoutMapper
{
    private static readonly string[] V6Classes = { "aerial", "dragon", "marine", "fauna", "flora", "nox" };
    private static readonly string[] PaletteIds = { "gale", "ember", "tide", "stone", "bloom", "umbra" };
    private static readonly string[] BodyTypes =
        { "normal", "curly", "spiky", "sumo", "fuzzy", "bigyak", "frosty", "wavy", "wetdog" };

    /// <summary>Class_NN -> V6 art folder (rare classes reuse their basic class art).</summary>
    public static string V6ClassFor(string classId)
    {
        int n = ClassCatalog.BasicClassIndexForParts(classId);
        return V6Classes[Math.Clamp(n - 1, 0, V6Classes.Length - 1)];
    }

    /// <summary>Class_NN -> palette LUT key used by the washi body-color ramp.</summary>
    public static string PaletteFor(string classId)
    {
        int n = ClassCatalog.BasicClassIndexForParts(classId);
        return PaletteIds[Math.Clamp(n - 1, 0, PaletteIds.Length - 1)];
    }

    public static string BodyTypeFor(string bodyId)
    {
        int n = TrailingNumber(bodyId, "body_", 1);
        return BodyTypes[(Math.Max(n, 1) - 1) % BodyTypes.Length];
    }

    public static ModularBeanRig2D.BeanPartLoadout FromGenome(ModularGenomeData g)
    {
        string arch = V6ClassFor(g.CreatureClass.Dominant);

        (string cls, int idx) Part(GeneLocus locus)
        {
            // Part ids look like "eyes_c03_v02".
            string id = locus.Dominant;
            int c = TokenNumber(id, "_c", 1);
            int v = TokenNumber(id, "_v", 1);
            return (V6Classes[Math.Clamp(c - 1, 0, V6Classes.Length - 1)], Math.Clamp(v, 1, 6));
        }

        var eyes = Part(g.Eyes);
        var maw = Part(g.Mouth);
        var crest = Part(g.Ears);
        var mantle = Part(g.Back);
        var tail = Part(g.Tail);
        // The core genome has no limb slot; limbs follow the creature's class art.
        int seed = Math.Abs(g.GenomeId.GetHashCode());
        var limbs = (arch, (seed % 6) + 1);

        return new ModularBeanRig2D.BeanPartLoadout(
            BodyTypeFor(g.Body.Dominant), arch, seed % 5,
            eyes.cls, eyes.idx, maw.cls, maw.idx, crest.cls, crest.idx,
            limbs.arch, limbs.Item2, mantle.cls, mantle.idx, tail.cls, tail.idx);
    }

    private const string AssetRoot = "res://assets/creatures/bean_v6";

    // (part id prefix) -> (file stem, folders to try in order)
    private static readonly System.Collections.Generic.Dictionary<string, (string Stem, string[] Folders)> SlotArt = new()
    {
        ["eyes"] = ("eye", new[] { "eye" }),
        ["ears"] = ("ear", new[] { "ear_near", "ear_far" }),
        ["mouth"] = ("mouth", new[] { "mouth" }),
        ["horn"] = ("horn", new[] { "horn_near", "horn_far" }),
        ["back"] = ("back", new[] { "back_near", "back_far" }),
        ["tail"] = ("tail", new[] { "tail" }),
    };

    /// <summary>Loads the V6 texture for a part id such as "eyes_c03_v02". Null if no art exists.</summary>
    public static Godot.Texture2D? LoadPartTexture(string partId)
    {
        int us = partId.IndexOf('_');
        if (us <= 0 || !SlotArt.TryGetValue(partId[..us], out var art)) return null;
        int c = TokenNumber(partId, "_c", 1);
        int v = Math.Clamp(TokenNumber(partId, "_v", 1), 1, 6);
        string cls = V6Classes[Math.Clamp(c - 1, 0, V6Classes.Length - 1)];
        // Try the requested variant first, then fall back to any existing variant so no slot is blank.
        for (int step = 0; step < 6; step++)
        {
            int idx = ((v - 1 + step) % 6) + 1;
            foreach (string folder in art.Folders)
            {
                string path = $"{AssetRoot}/parts/{cls}/{folder}/{cls}_{art.Stem}_{idx:D2}.png";
                if (Godot.ResourceLoader.Exists(path))
                    return Godot.GD.Load<Godot.Texture2D>(path);
            }
        }
        return null;
    }

    public static Godot.Texture2D? LoadBodyTexture(string bodyId)
    {
        string path = $"{AssetRoot}/bodies/body_{BodyTypeFor(bodyId)}.png";
        return Godot.ResourceLoader.Exists(path) ? Godot.GD.Load<Godot.Texture2D>(path) : null;
    }

    private static int TokenNumber(string id, string token, int fallback)
    {
        int i = id.IndexOf(token, StringComparison.Ordinal);
        return i < 0 ? fallback : ParseDigits(id, i + token.Length, fallback);
    }

    private static int TrailingNumber(string id, string prefix, int fallback) =>
        id.StartsWith(prefix, StringComparison.Ordinal) ? ParseDigits(id, prefix.Length, fallback) : fallback;

    private static int ParseDigits(string s, int start, int fallback)
    {
        int end = start;
        while (end < s.Length && char.IsDigit(s[end])) end++;
        return end > start && int.TryParse(s.AsSpan(start, end - start), out int v) ? v : fallback;
    }
}
