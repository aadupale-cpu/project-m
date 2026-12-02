#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ProjectMenagerie.Core;

public sealed class RngStream
{
    private readonly uint[] _st;

    private RngStream(uint s0, uint s1, uint s2, uint s3)
    {
        if ((s0 | s1 | s2 | s3) == 0)
        {
            s0 = 0x9e3779b9u;
        }
        _st = new[] { s0, s1, s2, s3 };
    }

    public static RngStream Create(string seed)
    {
        uint sm = HashSeed(seed);
        return new RngStream(
            SplitMix32(ref sm),
            SplitMix32(ref sm),
            SplitMix32(ref sm),
            SplitMix32(ref sm));
    }

    public static RngStream Create(long seed) => Create($"n:{seed}");

    public static RngStream Deserialize(string state)
    {
        Match m = Regex.Match(state ?? "", "^x128:([0-9a-f]{8}):([0-9a-f]{8}):([0-9a-f]{8}):([0-9a-f]{8})$");
        if (!m.Success)
        {
            return Create(state ?? "");
        }
        return new RngStream(
            uint.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            uint.Parse(m.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            uint.Parse(m.Groups[3].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            uint.Parse(m.Groups[4].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
    }

    private static uint HashSeed(string text)
    {
        uint h = 0x811c9dc5u;
        foreach (char c in text)
        {
            h ^= c;
            h *= 0x01000193u;
        }
        return h;
    }

    private static uint SplitMix32(ref uint s)
    {
        s += 0x9e3779b9u;
        uint z = s;
        z = (z ^ (z >> 16)) * 0x85ebca6bu;
        z = (z ^ (z >> 13)) * 0xc2b2ae35u;
        return z ^ (z >> 16);
    }

    private static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));

    private uint StepXoshiro()
    {
        uint s0 = _st[0];
        uint s1 = _st[1];
        uint s2 = _st[2];
        uint s3 = _st[3];
        uint result = Rotl(s1 * 5u, 7) * 9u;
        uint t = s1 << 9;
        uint next2 = s2 ^ s0;
        uint next3 = s3 ^ s1;
        _st[1] = s1 ^ next2;
        _st[0] = s0 ^ next3;
        _st[2] = next2 ^ t;
        _st[3] = Rotl(next3, 11);
        return result;
    }

    public double Next() => StepXoshiro() / 4294967296.0;

    public int NextInt(int min, int maxExclusive)
    {
        if (maxExclusive <= min)
        {
            throw new ArgumentException($"Invalid NextInt bounds: [{min}, {maxExclusive})");
        }
        return min + (int)Math.Floor(Next() * (maxExclusive - min));
    }

    public bool Chance(double prob) => prob > 0.0 && (prob >= 1.0 || Next() < prob);

    public T Pick<T>(IReadOnlyList<T> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Cannot pick from empty list.");
        return items[NextInt(0, items.Count)];
    }

    public List<T> Shuffle<T>(IReadOnlyList<T> items)
    {
        var copy = new List<T>(items);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = NextInt(0, i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }
        return copy;
    }

    public string Serialize() =>
        $"x128:{_st[0]:x8}:{_st[1]:x8}:{_st[2]:x8}:{_st[3]:x8}";

    public RngStream Clone() => new(_st[0], _st[1], _st[2], _st[3]);
}

public sealed class RngBank
{
    public RngStream World { get; set; }
    public RngStream Battle { get; set; }
    public RngStream Gacha { get; set; }
    public RngStream Loot { get; set; }

    public RngBank(RngStream world, RngStream battle, RngStream gacha, RngStream loot)
    {
        World = world;
        Battle = battle;
        Gacha = gacha;
        Loot = loot;
    }

    public static RngBank Create(string masterSeed) => new(
        RngStream.Create($"{masterSeed}:world"),
        RngStream.Create($"{masterSeed}:battle"),
        RngStream.Create($"{masterSeed}:gacha"),
        RngStream.Create($"{masterSeed}:loot"));
}
