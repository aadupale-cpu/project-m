#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectMenagerie.Core;

public static class GenomeModel
{
    public static readonly string[] AllSlots = { "crest", "eyes", "maw", "mantle", "limbs", "tail" };
    public static readonly string[] CardSlots = { "maw", "mantle", "limbs", "tail" };
    public static readonly string[] PassiveSlots = { "crest", "eyes" };

    private static readonly Dictionary<string, double> RarityMults = new(StringComparer.Ordinal)
    {
        ["common"] = 1.0,
        ["uncommon"] = 1.08,
        ["rare"] = 1.17,
        ["epic"] = 1.28,
        ["legendary"] = 1.4,
    };

    private static readonly double[] StarMults = { 1.0, 1.06, 1.12, 1.19, 1.26 };

    public static List<string> ValidateGenome(Genome genome, ContentRegistry registry)
    {
        var errors = new List<string>();
        if (!registry.FramesById.ContainsKey(genome.FrameId))
            errors.Add($"Unknown frameId: {genome.FrameId}");
        foreach (string slot in AllSlots)
        {
            if (!genome.Parts.TryGetValue(slot, out string? partId) || !registry.PartsById.TryGetValue(partId, out PartDef? part))
                errors.Add($"Unknown partId for {slot}");
            else if (part.Slot != slot)
                errors.Add($"Part {partId} is slot {part.Slot}, expected {slot}");
        }
        return errors;
    }

    private static double GetStarMult(int stars)
    {
        int clamped = Math.Max(1, Math.Min(StarMults.Length, stars));
        return StarMults[clamped - 1];
    }

    public static Stats ComputeCreatureStats(CreatureInstance creature, ContentRegistry registry)
    {
        if (!registry.FramesById.TryGetValue(creature.Genome.FrameId, out FrameDef? frame))
            throw new ArgumentException($"Unknown frameId: {creature.Genome.FrameId}");

        int lvlSteps = Math.Max(0, creature.Level - 1);
        double starMult = GetStarMult(creature.Stars);

        double hp = frame.BaseStats.Hp + frame.Growth.Hp * lvlSteps;
        double speed = frame.BaseStats.Speed + frame.Growth.Speed * lvlSteps;
        double power = frame.BaseStats.Power + frame.Growth.Power * lvlSteps;
        double guard = frame.BaseStats.Guard + frame.Growth.Guard * lvlSteps;
        double focus = frame.BaseStats.Focus + frame.Growth.Focus * lvlSteps;

        foreach (string slot in AllSlots)
        {
            if (!creature.Genome.Parts.TryGetValue(slot, out string? partId) || !registry.PartsById.TryGetValue(partId, out PartDef? part))
                continue;
            double rMult = RarityMults.GetValueOrDefault(part.Rarity, 1.0);
            hp += part.StatMods.GetValueOrDefault("hp", 0.0) * rMult;
            speed += part.StatMods.GetValueOrDefault("speed", 0.0) * rMult;
            power += part.StatMods.GetValueOrDefault("power", 0.0) * rMult;
            guard += part.StatMods.GetValueOrDefault("guard", 0.0) * rMult;
            focus += part.StatMods.GetValueOrDefault("focus", 0.0) * rMult;
        }

        return new Stats
        {
            Hp = Math.Max(1, Math.Round(hp * starMult, MidpointRounding.AwayFromZero)),
            Speed = Math.Max(1, Math.Round(speed * starMult, MidpointRounding.AwayFromZero)),
            Power = Math.Max(0, Math.Round(power * starMult, MidpointRounding.AwayFromZero)),
            Guard = Math.Max(0, Math.Round(guard * starMult, MidpointRounding.AwayFromZero)),
            Focus = Math.Max(0, Math.Round(focus * starMult, MidpointRounding.AwayFromZero)),
        };
    }

    public static List<CardDef> GetCreatureCards(CreatureInstance creature, ContentRegistry registry)
    {
        var cards = new List<CardDef>();
        foreach (string slot in CardSlots)
        {
            string pid = creature.Genome.Parts[slot];
            PartDef part = registry.PartsById[pid];
            if (part.CardId == null || !registry.CardsById.TryGetValue(part.CardId, out CardDef? card))
                throw new InvalidDataException($"Missing card for {creature.Uid} slot {slot}");
            cards.Add(card);
        }
        return cards;
    }

    public static List<PassiveDef> GetCreaturePassives(CreatureInstance creature, ContentRegistry registry)
    {
        var passives = new List<PassiveDef>();
        foreach (string slot in PassiveSlots)
        {
            string pid = creature.Genome.Parts[slot];
            PartDef part = registry.PartsById[pid];
            if (part.PassiveId == null || !registry.PassivesById.TryGetValue(part.PassiveId, out PassiveDef? passive))
                throw new InvalidDataException($"Missing passive for {creature.Uid} slot {slot}");
            passives.Add(passive);
        }
        return passives;
    }

    public static CreatureInstance CreateCreatureFromFrame(
        string uid, string frameId, ContentRegistry registry, int level = 1)
    {
        if (!registry.FramesById.TryGetValue(frameId, out FrameDef? frame))
            throw new ArgumentException($"Unknown frameId: {frameId}");
        ClassDef? cls = registry.ClassesById.GetValueOrDefault(frame.ClassId);
        var parts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string slot in AllSlots)
        {
            parts[slot] = frame.PartPools[slot][0];
        }
        return new CreatureInstance
        {
            Uid = uid,
            Genome = new Genome
            {
                FrameId = frameId,
                Parts = parts,
                Palette = cls?.ColorHex ?? "#7dcfa6",
            },
            Level = level,
            Xp = 0,
            Stars = 1,
            Bond = 0,
            FusedCount = 0,
            AcquiredFrom = "starter",
        };
    }
}
