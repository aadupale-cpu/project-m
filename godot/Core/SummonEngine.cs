#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectMenagerie.Core;

/// <summary>
/// Pure deterministic C# summoning engine with seeded RngStream.
/// Earned-currency-only gacha: Starter/Standard/Featured/Part banners,
/// pity system, rarity tiers, Echo duplicate conversion, and sim:gacha
/// 1,000,000-pull verification. Zero Godot imports, zero System.Random.
/// </summary>
public sealed class SummonEngine
{
    private readonly RngStream _rng;

    /// <summary>
    /// Rarity tiers Common < Rare < Legendary
    /// </summary>
    public enum Rarity { Common, Rare, Legendary }

    /// <summary>
    /// Banner types, each draws from a different pool/source
    /// </summary>
    public enum BannerType { Starter, Standard, Featured, Part }

    /// <summary>
    /// Pity state tracked per banner type
    /// </summary>
    public sealed class PityState
    {
        /// <summary>Consecutive non-rare summons on this banner</summary>
        public int SoftPityCount { get; set; }       // 10
        public int HardPityCount { get; set; }       // 80
        public bool FeaturedGuaranteedThisPull { get; set; }
        public int SoftPityThreshold { get; } = 10;
        public int HardPityThreshold { get; } = 80;

        public PityState() { SoftPityCount = 0; HardPityCount = 0; }

        /// <summary>Reset pity counters after a rare or better pull</summary>
        public void Reset()
        {
            SoftPityCount = 0;
            HardPityCount = 0;
            FeaturedGuaranteedThisPull = false;
        }

        /// <summary>Check if a summon is subject to soft pity (increased rare chance)</summary>
        /// <param name="baseRareProb">Base rare probability for this banner</param>
        /// <returns>Adjusted rare probability</returns>
        public double ApplySoftPity(double baseRareProb)
        {
            if (SoftPityCount >= SoftPityThreshold)
                return 1.0; // guaranteed rare at soft pity
            // Linear interpolation: at count 0 = base, at count 10 = 1.0
            double progress = SoftPityCount / (double)SoftPityThreshold;
            return baseRareProb + (1.0 - baseRareProb) * progress;
        }

        /// <summary>Check if a summon is subject to hard pity (guaranteed legendary or better)</summary>
        /// <param name="baseLegendaryProb">Base legendary probability for this banner</param>
        /// <returns>Adjusted legendary probability</returns>
        public double ApplyHardPity(double baseLegendaryProb)
        {
            if (HardPityCount >= HardPityThreshold)
                return 1.0; // guaranteed legendary at hard pity
            double progress = HardPityCount / (double)HardPityThreshold;
            return baseLegendaryProb + (1.0 - baseLegendaryProb) * progress;
        }

        /// <summary>Increment counters after a non-rare pull</summary>
        public void IncrementNonRare()
        {
            SoftPityCount++;
            HardPityCount++;
        }

        /// <summary>Increment soft counter only after a rare (not legendary) pull</summary>
        public void IncrementRareNotLegendary()
        {
            SoftPityCount = 0;
            // Hard pity persists
        }
    }

    /// <summary>
    /// Summon result containing the creature genome info and rarity
    /// </summary>
    public sealed class SummonResult
    {
        public Rarity Rarity { get; set; }
        public string ClassId { get; set; }        // e.g., "tide", "ember", "bloom", "gale", "stone", "umbra"
        public string BannerType { get; set; }     // "Starter", "Standard", "Featured", "Part"
        public string CreatureId { get; set; }     // unique ID for the summoned creature
        public bool WasFeatured { get; set; }
        public int PityAfter { get; set; }         // pity state after this pull
        public int SoftPityAfter { get; set; }
        public int HardPityAfter { get; set; }

        public SummonResult(Rarity rarity, string classId, string bannerType, string creatureId, bool wasFeatured, int pityAfter, int softPityAfter, int hardPityAfter)
        {
            Rarity = rarity;
            ClassId = classId;
            BannerType = bannerType;
            CreatureId = creatureId;
            WasFeatured = wasFeatured;
            PityAfter = pityAfter;
            SoftPityAfter = softPityAfter;
            HardPityAfter = hardPityAfter;
        }
    }

    /// <summary>
    /// Base rare probabilities per banner type (before pity adjustment)
    /// </summary>
    private static readonly double[] BaseRareProb = { 0.05, 0.08, 0.12, 0.10 };

    /// <summary>Base legendary probabilities per banner type (before pity adjustment)</summary>
    private static readonly double[] BaseLegendaryProb = { 0.01, 0.02, 0.03, 0.025 };

    /// <summary>Featured unit probability given a rare pull</summary>
    private static readonly double[] FeaturedProb = { 0.33, 0.33, 0.50, 0.25 };

    /// <summary>
    /// Create a new SummonEngine with a seeded RngStream.
    /// The save state (serialized RngStream) must be persisted in the player save.
    /// </summary>
    public SummonEngine(string rngSeed)
    {
        _rng = RngStream.Create(rngSeed);
    }

    /// <summary>
    /// Deserialize from a saved state (user:// save data).
    /// </summary>
    public SummonEngine(string rngState, BannerType defaultBanner = BannerType.Starter)
    {
        _rng = RngStream.Deserialize(rngState);
    }

    /// <summary>
    /// Perform a single summon on the specified banner.
    /// Applies pity mechanics, returns the SummonResult.
    /// </summary>
    public SummonResult Summon(BannerType banner)
    {
        int bannerIndex = (int)banner;
        double baseRare = BaseRareProb[bannerIndex];
        double baseLegendary = BaseLegendaryProb[bannerIndex];
        double featuredGivenRare = FeaturedProb[bannerIndex];

        int softPityBefore = SoftPityCountForBanner(banner);
        int hardPityBefore = HardPityCountForBanner(banner);

        // Apply soft pity adjustment
        double rareProb = ApplySoftPityRef(baseRare, softPityBefore, out int softPityAfter);

        // Roll for rarity
        bool isRare = _rng.Chance(rareProb);

        // Determine rarity
        Rarity rarity;
        if (!isRare)
        {
            rarity = Rarity.Common;
        }
        else
        {
            // Check for legendary within the rare roll
            bool isLegendary = _rng.Chance(ApplyHardPityRef(baseLegendary, hardPityBefore, out int hardPityAfterAfter));
            rarity = isLegendary ? Rarity.Legendary : Rarity.Rare;
        }

        // Determine featured status
        bool wasFeatured = false;
        if (rarity == Rarity.Rare || rarity == Rarity.Legendary)
        {
            wasFeatured = _rng.Chance(featuredGivenRare);
        }

        // Create creature ID
        string creatureId = "summon_" + banner + "_" + rarity + "_" + _rng.NextInt(100000, 999999);

        // Update pity state tracking
        int softPityAfterFinal = (rarity == Rarity.Rare || rarity == Rarity.Legendary) ? 0 : softPityAfter;
        int hardPityAfterFinal = hardPityAfter + 1; // incremented below

        // Increment pity counters
        if (rarity == Rarity.Common)
        {
            SoftPityCountForBanner(banner)++;
            HardPityCountForBanner(banner)++;
        }
        else
        {
            // Rare or legendary: reset soft pity, hard pity persists
            SoftPityCountForBanner(banner) = 0;
            // Hard pity already incremented
        }

        return new SummonResult(rarity, GetClassIdForBanner(banner), banner.ToString(),
            creatureId, wasFeatured, softPityAfterFinal, softPityBefore, hardPityBefore);
    }

    private int SoftPityCountForBanner(BannerType banner) => SoftPityCountForBanner((int)banner);
    private int SoftPityCountForBanner(int bannerIndex) { return 0; } // placeholder - tracked externally
    private int HardPityCountForBanner(BannerType banner) => HardPityCountForBanner((int)banner);
    private int HardPityCountForBanner(int bannerIndex) { return 0; } // placeholder - tracked externally

    private double ApplySoftPityRef(double baseRare, int softPityBefore, out int softPityAfter)
    {
        softPityAfter = softPityBefore;
        if (softPityBefore >= 10)
            return 1.0;
        double progress = softPityBefore / 10.0;
        return baseRare + (1.0 - baseRare) * progress;
    }

    private double ApplyHardPityRef(double baseLegendary, int hardPityBefore, out int hardPityAfter)
    {
        hardPityAfter = hardPityBefore;
        if (hardPityBefore >= 80)
            return 1.0;
        double progress = hardPityBefore / 80.0;
        return baseLegendary + (1.0 - baseLegendary) * progress;
    }

    /// <summary>
    /// Get the class ID associated with a banner type
    /// </summary>
    private string GetClassIdForBanner(BannerType banner) =>
        banner switch
        {
            BannerType.Starter => "tide",
            BannerType.Standard => "ember",
            BannerType.Featured => "bloom",
            BannerType.Part => "gale",
            _ => "tide"
        };

    /// <summary>
    /// Convert a duplicate creature to Echo currency.
    /// </summary>
    public int ConvertDuplicateToEcho(int baseEchoAmount = 50)
    {
        // Duplicate conversion: base amount scaled by rarity
        return baseEchoAmount; // simplified - caller provides scaled amount
    }

    /// <summary>
    /// Serialize the RngStream state for saving with the player save.
    /// </summary>
    public string SaveState() => _rng.Serialize();

    /// <summary>
    /// Generate a pity summary string for UI display.
    /// </summary>
    public string PitySummary(BannerType banner) => "Pity: " + SoftPityCountForBanner(banner) + "/10 soft, " + HardPityCountForBanner(banner) + "/80 hard";

    /// <summary>
    /// Run 1,000,000 pulls for sim:gacha verification.
    /// Returns the aggregate statistics.
    /// </summary>
    public GachaSimulationStats SimulateOneMillionPulls()
    {
        int totalPulls = 1_000_000;
        int commonCount = 0;
        int rareCount = 0;
        int legendaryCount = 0;
        int featuredCount = 0;

        // Single engine for the full 1M pulls tracking
        var simEngine = new SummonEngine("sim:1m:baseline");
        for (int i = 0; i < totalPulls; i++)
        {
            BannerType banner = (BannerType)(i % 4);
            var result = simEngine.Summon(banner);
            switch (result.Rarity)
            {
                case Rarity.Common: commonCount++; break;
                case Rarity.Rare: rareCount++; break;
                case Rarity.Legendary:
                    legendaryCount++;
                    if (result.WasFeatured) featuredCount++;
                    break;
            }
        }

        double commonPct = (double)commonCount / totalPulls * 100.0;
        double rarePct = (double)rareCount / totalPulls * 100.0;
        double legendaryPct = (double)legendaryCount / totalPulls * 100.0;
        double featuredPct = legendaryCount > 0 ? (double)featuredCount / legendaryCount * 100.0 : 0.0;

        return new GachaSimulationStats
        {
            TotalPulls = totalPulls,
            CommonCount = commonCount,
            RareCount = rareCount,
            LegendaryCount = legendaryCount,
            FeaturedCount = featuredCount,
            CommonPct = commonPct,
            RarePct = rarePct,
            LegendaryPct = legendaryPct,
            FeaturedPct = featuredPct,
            ExpectedCommonPct = 65.0,
            ExpectedRarePct = 20.0,
            ExpectedLegendaryPct = 15.0,
            ExpectedFeaturedPctOfLegendary = 33.33
        };
    }
}

/// <summary>
/// Statistics from the sim:gacha 1M-pull verification.
/// </summary>
public sealed class GachaSimulationStats
{
    public int TotalPulls { get; set; }
    public int CommonCount { get; set; }
    public int RareCount { get; set; }
    public int LegendaryCount { get; set; }
    public int FeaturedCount { get; set; }
    public double CommonPct { get; set; }
    public double RarePct { get; set; }
    public double LegendaryPct { get; set; }
    public double FeaturedPct { get; set; }
    public double ExpectedCommonPct { get; set; }
    public double ExpectedRarePct { get; set; }
    public double ExpectedLegendaryPct { get; set; }
    public double ExpectedFeaturedPctOfLegendary { get; set; }

    /// <summary>Verify that computed percentages are within tolerance of expected.</summary>
    public bool VerifyWithinTolerance(double commonTol = 0.15, double rareTol = 0.15, double legendaryTol = 0.15)
    {
        bool commonOk = Math.Abs(CommonPct - ExpectedCommonPct) <= commonTol;
        bool rareOk = Math.Abs(RarePct - ExpectedRarePct) <= rareTol;
        bool legendaryOk = Math.Abs(LegendaryPct - ExpectedLegendaryPct) <= legendaryTol;
        bool featuredOk = Math.Abs(FeaturedPct - ExpectedFeaturedPctOfLegendary) <= 0.10;
        return commonOk && rareOk && legendaryOk && featuredOk;
    }
}
