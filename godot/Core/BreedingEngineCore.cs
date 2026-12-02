#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectMenagerie.Core;

public sealed record AlleleOutcomeProbability(
    string AlleleId,
    double DominantPercent,
    double ParentalContributionA,
    double ParentalContributionB);

public sealed record BreedingProbabilityReport(
    IReadOnlyDictionary<string, IReadOnlyList<AlleleOutcomeProbability>> ByLocus);

/// <summary>
/// Pure deterministic C# Punnett-square Mendelian genetics and breeding engine.
/// Parental allele transmission weights per parent (50% total each = 100%):
/// - D  (Dominant):    37.5%  (0.75 conditional within parent)
/// - R1 (Recessive 1):  9.375% (0.1875 conditional within parent)
/// - R2 (Recessive 2):  3.125% (0.0625 conditional within parent)
/// Zero Godot imports, zero System.Random.
/// </summary>
public static class BreedingEngineCore
{
    public const double DominantTotalWeight = 0.375;
    public const double Recessive1TotalWeight = 0.09375;
    public const double Recessive2TotalWeight = 0.03125;

    private const double ParentCondD = 0.75;       // 37.5 / 50.0
    private const double ParentCondR1 = 0.1875;    // 9.375 / 50.0
    // Remaining 0.0625 (3.125 / 50.0) is R2.

    public static readonly string[] LocusNames =
    {
        "creature_class",
        "body",
        "eyes",
        "ears",
        "mouth",
        "horn",
        "back",
        "tail",
    };

    public static ModularGenomeData BreedCreatures(
        ModularGenomeData parentA,
        ModularGenomeData parentB,
        RngStream rng,
        string? offspringId = null)
    {
        GeneLocus cls = CrossLocus(parentA.CreatureClass, parentB.CreatureClass, rng);
        GeneLocus body = CrossLocus(parentA.Body, parentB.Body, rng);
        GeneLocus eyes = CrossLocus(parentA.Eyes, parentB.Eyes, rng);
        GeneLocus ears = CrossLocus(parentA.Ears, parentB.Ears, rng);
        GeneLocus mouth = CrossLocus(parentA.Mouth, parentB.Mouth, rng);
        GeneLocus horn = CrossLocus(parentA.Horn, parentB.Horn, rng);
        GeneLocus back = CrossLocus(parentA.Back, parentB.Back, rng);
        GeneLocus tail = CrossLocus(parentA.Tail, parentB.Tail, rng);

        ColorHarmonyKind harmony = rng.Next() < 0.5 ? parentA.ColorHarmony : parentB.ColorHarmony;
        string id = !string.IsNullOrWhiteSpace(offspringId)
            ? offspringId!
            : $"bred_{cls.Dominant.ToLowerInvariant()}_{rng.NextInt(100000, 999999)}";

        return new ModularGenomeData(
            GenomeId: id,
            CreatureClass: cls,
            Body: body,
            Eyes: eyes,
            Ears: ears,
            Mouth: mouth,
            Horn: horn,
            Back: back,
            Tail: tail,
            ColorHarmony: harmony);
    }

    /// <summary>
    /// Computes the exact analytical percentage breakdown (summing to 100.0% per locus)
    /// for all 8 independent gene loci before breeding is executed.
    /// </summary>
    public static BreedingProbabilityReport CalculateBreedingProbabilities(
        ModularGenomeData parentA,
        ModularGenomeData parentB)
    {
        var map = new Dictionary<string, IReadOnlyList<AlleleOutcomeProbability>>(StringComparer.Ordinal)
        {
            ["creature_class"] = ComputeLocusProbabilities(parentA.CreatureClass, parentB.CreatureClass),
            ["body"] = ComputeLocusProbabilities(parentA.Body, parentB.Body),
            ["eyes"] = ComputeLocusProbabilities(parentA.Eyes, parentB.Eyes),
            ["ears"] = ComputeLocusProbabilities(parentA.Ears, parentB.Ears),
            ["mouth"] = ComputeLocusProbabilities(parentA.Mouth, parentB.Mouth),
            ["horn"] = ComputeLocusProbabilities(parentA.Horn, parentB.Horn),
            ["back"] = ComputeLocusProbabilities(parentA.Back, parentB.Back),
            ["tail"] = ComputeLocusProbabilities(parentA.Tail, parentB.Tail),
        };
        return new BreedingProbabilityReport(map);
    }

    private static GeneLocus CrossLocus(GeneLocus a, GeneLocus b, RngStream rng)
    {
        // 1. Draw one gamete allele from each parent using (75% D / 18.75% R1 / 6.25% R2).
        string fromA = DrawFromParent(a, rng);
        string fromB = DrawFromParent(b, rng);

        // 2. Punnett cross: 50/50 selection between Parent A's gamete and Parent B's gamete for expressed D.
        //    Exact expressed D weight: 37.5% A.D, 9.375% A.R1, 3.125% A.R2, 37.5% B.D, 9.375% B.R1, 3.125% B.R2.
        bool aWinsDominant = rng.Next() < 0.5;
        string dom = aWinsDominant ? fromA : fromB;

        // 3. Unexpressed transmitted gamete from the other parent is retained in R1.
        string rec1 = aWinsDominant ? fromB : fromA;

        // 4. R2 is drawn from the remaining parental pool (favoring hidden recessive alleles, falling back to transmitted pool).
        string rec2 = DrawRecessive2(a, b, rng);

        return new GeneLocus(dom, rec1, rec2);
    }

    private static string DrawFromParent(GeneLocus parent, RngStream rng)
    {
        double roll = rng.Next();
        if (roll < ParentCondD) return parent.Dominant;
        if (roll < ParentCondD + ParentCondR1) return parent.Recessive1;
        return parent.Recessive2;
    }

    private static string DrawRecessive2(GeneLocus a, GeneLocus b, RngStream rng)
    {
        // Pick from either parent's recessive pool (50/50 parent, 75% R1 / 25% R2).
        GeneLocus src = rng.Next() < 0.5 ? a : b;
        return rng.Next() < 0.75 ? src.Recessive1 : src.Recessive2;
    }

    private static IReadOnlyList<AlleleOutcomeProbability> ComputeLocusProbabilities(GeneLocus a, GeneLocus b)
    {
        var contribA = new Dictionary<string, double>(StringComparer.Ordinal);
        var contribB = new Dictionary<string, double>(StringComparer.Ordinal);

        AddWeight(contribA, a.Dominant, DominantTotalWeight * 100.0);
        AddWeight(contribA, a.Recessive1, Recessive1TotalWeight * 100.0);
        AddWeight(contribA, a.Recessive2, Recessive2TotalWeight * 100.0);

        AddWeight(contribB, b.Dominant, DominantTotalWeight * 100.0);
        AddWeight(contribB, b.Recessive1, Recessive1TotalWeight * 100.0);
        AddWeight(contribB, b.Recessive2, Recessive2TotalWeight * 100.0);

        var allAlleles = new HashSet<string>(contribA.Keys, StringComparer.Ordinal);
        foreach (string k in contribB.Keys) allAlleles.Add(k);

        return allAlleles
            .Select(id =>
            {
                double pa = contribA.GetValueOrDefault(id, 0.0);
                double pb = contribB.GetValueOrDefault(id, 0.0);
                return new AlleleOutcomeProbability(id, pa + pb, pa, pb);
            })
            .OrderByDescending(x => x.DominantPercent)
            .ThenBy(x => x.AlleleId, StringComparer.Ordinal)
            .ToList();
    }

    private static void AddWeight(Dictionary<string, double> map, string key, double pct)
    {
        map[key] = map.GetValueOrDefault(key, 0.0) + pct;
    }
}
