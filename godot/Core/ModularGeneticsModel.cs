#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public enum GenomeRollMode
{
    PureClass = 0,
    WeightedClass = 1,
    FullHybrid = 2,
}

public enum ColorHarmonyKind
{
    ClassUnified = 0,
    AccentPreserved = 1,
    SplitComplement = 2,
}

public sealed record GeneLocus(string Dominant, string Recessive1, string Recessive2)
{
    public bool IsHomozygous =>
        string.Equals(Dominant, Recessive1, StringComparison.Ordinal) &&
        string.Equals(Dominant, Recessive2, StringComparison.Ordinal);

    public static GeneLocus Pure(string alleleId) => new(alleleId, alleleId, alleleId);
}

public sealed record PartCardStats(
    string PartId,
    PartSlotKind Slot,
    string OriginClass,
    int Damage,
    int Shield,
    int EnergyCost,
    string EffectTrigger,
    string ClassInteractionTag);

public sealed record CompiledDeckCard(
    string PartId,
    PartSlotKind Slot,
    string OriginClass,
    string CreatureClass,
    int BaseDamage,
    int EffectiveDamage,
    int BaseShield,
    int EffectiveShield,
    int EnergyCost,
    string EffectTrigger,
    float ClassSynergyMult,
    string ClassInteractionTag);

public sealed record RandomizerOptions(
    GenomeRollMode RollMode = GenomeRollMode.WeightedClass,
    string? ForcedClassId = null,
    string? ForcedBodyId = null,
    double ClassAffinityWeight = 0.72,
    ColorHarmonyKind ColorHarmony = ColorHarmonyKind.ClassUnified,
    string? GenomeId = null);

public sealed record ModularGenomeData(
    string GenomeId,
    GeneLocus CreatureClass,
    GeneLocus Body,
    GeneLocus Eyes,
    GeneLocus Ears,
    GeneLocus Mouth,
    GeneLocus Horn,
    GeneLocus Back,
    GeneLocus Tail,
    ColorHarmonyKind ColorHarmony = ColorHarmonyKind.ClassUnified)
{
    public bool IsPureHomozygous =>
        CreatureClass.IsHomozygous &&
        Body.IsHomozygous &&
        Eyes.IsHomozygous &&
        Ears.IsHomozygous &&
        Mouth.IsHomozygous &&
        Horn.IsHomozygous &&
        Back.IsHomozygous &&
        Tail.IsHomozygous;

    public GeneLocus GetPartLocus(PartSlotKind slot) => slot switch
    {
        PartSlotKind.Eyes => Eyes,
        PartSlotKind.Ears => Ears,
        PartSlotKind.Mouth => Mouth,
        PartSlotKind.Horn => Horn,
        PartSlotKind.Back => Back,
        PartSlotKind.Tail => Tail,
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };

    public int CountMatchingClassParts()
    {
        // Rare classes reuse basic-class part graphics, so map Class_07/08/09 to their
        // part-source basic class (Class_01/02/03) before matching against part IDs.
        int basicClassNum = ClassCatalog.BasicClassIndexForParts(CreatureClass.Dominant);
        string clsToken = $"_c{basicClassNum:D2}_";
        int count = 0;
        foreach (PartSlotKind slot in Enum.GetValues<PartSlotKind>())
        {
            if (GetPartLocus(slot).Dominant.Contains(clsToken, StringComparison.Ordinal))
                count++;
        }
        return count;
    }
}

/// <summary>
/// Pure deterministic C# generator for the 36 canonical Pure Archetypes and procedural modular creatures.
/// Zero Godot imports, zero System.Random.
/// </summary>
public static class ModularCreatureGenerator
{
    public static readonly (PartSlotKind Slot, string Prefix)[] SlotPrefixes =
    {
        (PartSlotKind.Eyes, "eyes"),
        (PartSlotKind.Ears, "ears"),
        (PartSlotKind.Mouth, "mouth"),
        (PartSlotKind.Horn, "horn"),
        (PartSlotKind.Back, "back"),
        (PartSlotKind.Tail, "tail"),
    };

    public static string FormatPartId(PartSlotKind slot, int classNumber, int setIndex)
    {
        string prefix = slot switch
        {
            PartSlotKind.Eyes => "eyes",
            PartSlotKind.Ears => "ears",
            PartSlotKind.Mouth => "mouth",
            PartSlotKind.Horn => "horn",
            PartSlotKind.Back => "back",
            PartSlotKind.Tail => "tail",
            _ => throw new ArgumentOutOfRangeException(nameof(slot)),
        };
        return $"{prefix}_c{classNumber:D2}_v{setIndex:D2}";
    }

    public static string GetPureBodyId(int classIdx, int setIndex)
    {
        // Deterministic mapping across all 23 bodies so every body_01..body_23 is covered across the 36 pure archetypes.
        int bodyNum = ((classIdx * 4 + (setIndex - 1)) % 23) + 1;
        return $"body_{bodyNum:D2}";
    }

    /// <summary>
    /// Creates one of the 54 canonical Pure Archetypes (pureIndex 1..54).
    /// 6 presets per class (Class_01..Class_09), matching set_index 1..6 across all 6 part slots,
    /// with pure homozygous genetics (D == R1 == R2) on all 8 loci.
    /// Rare classes (Class_07..Class_09) reuse part graphics from their mapped basic class.
    /// </summary>
    public static ModularGenomeData CreatePureArchetype(int pureIndex)
    {
        if (pureIndex < 1 || pureIndex > 54)
            throw new ArgumentOutOfRangeException(nameof(pureIndex), "pureIndex must be 1..54");

        int zeroBased = pureIndex - 1;
        int classIdx = zeroBased / 6; // 0..8
        int classNum = classIdx + 1;  // 1..9
        int setIndex = (zeroBased % 6) + 1; // 1..6

        string classId = $"Class_{classNum:D2}";
        string bodyId = GetPureBodyId(classIdx, setIndex);

        // Rare classes reuse part graphics from their mapped basic class (Class_01/02/03).
        int partClassNum = ClassCatalog.BasicClassIndexForParts(classId);

        return new ModularGenomeData(
            GenomeId: $"pure_{pureIndex:D2}",
            CreatureClass: GeneLocus.Pure(classId),
            Body: GeneLocus.Pure(bodyId),
            Eyes: GeneLocus.Pure(FormatPartId(PartSlotKind.Eyes, partClassNum, setIndex)),
            Ears: GeneLocus.Pure(FormatPartId(PartSlotKind.Ears, partClassNum, setIndex)),
            Mouth: GeneLocus.Pure(FormatPartId(PartSlotKind.Mouth, partClassNum, setIndex)),
            Horn: GeneLocus.Pure(FormatPartId(PartSlotKind.Horn, partClassNum, setIndex)),
            Back: GeneLocus.Pure(FormatPartId(PartSlotKind.Back, partClassNum, setIndex)),
            Tail: GeneLocus.Pure(FormatPartId(PartSlotKind.Tail, partClassNum, setIndex)),
            ColorHarmony: ColorHarmonyKind.ClassUnified
        );
    }

    public static IReadOnlyList<ModularGenomeData> CreateAllPureArchetypes()
    {
        var list = new List<ModularGenomeData>(54);
        for (int i = 1; i <= 54; i++)
            list.Add(CreatePureArchetype(i));
        return list;
    }

    public static ModularGenomeData GenerateRandomGenome(RngStream rng, RandomizerOptions? options = null)
    {
        options ??= new RandomizerOptions();

        int domClassNum = ParseClassNumberOrRoll(options.ForcedClassId, rng);
        string domClassId = $"Class_{domClassNum:D2}";
        GeneLocus classLocus = options.RollMode == GenomeRollMode.PureClass
            ? GeneLocus.Pure(domClassId)
            : new GeneLocus(
                domClassId,
                RollClassId(rng, domClassNum, options.RollMode, options.ClassAffinityWeight),
                RollClassId(rng, domClassNum, options.RollMode, options.ClassAffinityWeight));

        string domBodyId = !string.IsNullOrWhiteSpace(options.ForcedBodyId)
            ? options.ForcedBodyId!
            : $"body_{rng.NextInt(1, 23):D2}";
        GeneLocus bodyLocus = options.RollMode == GenomeRollMode.PureClass
            ? GeneLocus.Pure(domBodyId)
            : new GeneLocus(
                domBodyId,
                $"body_{rng.NextInt(1, 23):D2}",
                $"body_{rng.NextInt(1, 23):D2}");

        GeneLocus RollSlot(PartSlotKind slot)
        {
            string d = RollPartAllele(rng, slot, domClassNum, options.RollMode, options.ClassAffinityWeight);
            string r1 = RollPartAllele(rng, slot, domClassNum, options.RollMode, options.ClassAffinityWeight);
            string r2 = RollPartAllele(rng, slot, domClassNum, options.RollMode, options.ClassAffinityWeight);
            return new GeneLocus(d, r1, r2);
        }

        string genomeId = !string.IsNullOrWhiteSpace(options.GenomeId)
            ? options.GenomeId!
            : $"rand_{domClassId.ToLowerInvariant()}_{rng.NextInt(100000, 999999)}";

        return new ModularGenomeData(
            GenomeId: genomeId,
            CreatureClass: classLocus,
            Body: bodyLocus,
            Eyes: RollSlot(PartSlotKind.Eyes),
            Ears: RollSlot(PartSlotKind.Ears),
            Mouth: RollSlot(PartSlotKind.Mouth),
            Horn: RollSlot(PartSlotKind.Horn),
            Back: RollSlot(PartSlotKind.Back),
            Tail: RollSlot(PartSlotKind.Tail),
            ColorHarmony: options.ColorHarmony);
    }

    public static IReadOnlyList<CompiledDeckCard> CompileBattleDeck(
        ModularGenomeData genome,
        Func<string, PartCardStats> resolvePartStats)
    {
        ClassSpec creatureClass = ClassCatalog.Get(genome.CreatureClass.Dominant);
        var deck = new List<CompiledDeckCard>(6);

        foreach (var (slot, _) in SlotPrefixes)
        {
            string partId = genome.GetPartLocus(slot).Dominant;
            PartCardStats stats = resolvePartStats(partId);
            float synergy = string.Equals(stats.OriginClass, creatureClass.ClassId, StringComparison.Ordinal)
                ? creatureClass.AdvantageMults[creatureClass.ClassId] // 1.10f same-class synergy
                : 1.00f;

            int effDmg = (int)Math.Round(stats.Damage * synergy, MidpointRounding.AwayFromZero);
            int effShd = (int)Math.Round(stats.Shield * synergy, MidpointRounding.AwayFromZero);

            deck.Add(new CompiledDeckCard(
                PartId: stats.PartId,
                Slot: slot,
                OriginClass: stats.OriginClass,
                CreatureClass: creatureClass.ClassId,
                BaseDamage: stats.Damage,
                EffectiveDamage: effDmg,
                BaseShield: stats.Shield,
                EffectiveShield: effShd,
                EnergyCost: stats.EnergyCost,
                EffectTrigger: stats.EffectTrigger,
                ClassSynergyMult: synergy,
                ClassInteractionTag: stats.ClassInteractionTag));
        }

        return deck;
    }

    private static int ParseClassNumberOrRoll(string? forcedClassId, RngStream rng)
    {
        if (!string.IsNullOrWhiteSpace(forcedClassId) &&
            forcedClassId.StartsWith("Class_", StringComparison.Ordinal) &&
            int.TryParse(forcedClassId.AsSpan(6), out int parsed) &&
            parsed >= 1 && parsed <= 9)
        {
            return parsed;
        }
        return rng.NextInt(1, 9);
    }

    private static string RollClassId(RngStream rng, int domClassNum, GenomeRollMode mode, double affinityWeight)
    {
        if (mode == GenomeRollMode.PureClass)
            return $"Class_{domClassNum:D2}";
        if (mode == GenomeRollMode.WeightedClass && rng.Next() < Math.Clamp(affinityWeight, 0.0, 1.0))
            return $"Class_{domClassNum:D2}";
        return $"Class_{rng.NextInt(1, 9):D2}";
    }

    private static string RollPartAllele(
        RngStream rng, PartSlotKind slot, int domClassNum, GenomeRollMode mode, double affinityWeight)
    {
        // Rare classes (7-9) don't have dedicated part graphics; roll from basic classes (1-6).
        int partClassNum = domClassNum switch
        {
            7 => 1,
            8 => 2,
            9 => 3,
            _ => domClassNum,
        };

        int classNum = mode switch
        {
            GenomeRollMode.PureClass => partClassNum,
            GenomeRollMode.WeightedClass => rng.Next() < Math.Clamp(affinityWeight, 0.0, 1.0)
                ? partClassNum
                : rng.NextInt(1, 6),
            _ => rng.NextInt(1, 6),
        };
        int setIndex = rng.NextInt(1, 6);
        return FormatPartId(slot, classNum, setIndex);
    }
}
