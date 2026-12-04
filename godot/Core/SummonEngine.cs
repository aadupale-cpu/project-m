#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public enum SummonRarity
{
    Common = 0,
    Uncommon = 1,
    Rare = 2,
    Epic = 3,
    Legendary = 4,
}

public sealed class PityConfig
{
    [JsonPropertyName("epicGuaranteedAt")] public int EpicGuaranteedAt { get; set; } = 10;
    [JsonPropertyName("legendarySoftStart")] public int LegendarySoftStart { get; set; } = 60;
    [JsonPropertyName("legendarySoftStep")] public double LegendarySoftStep { get; set; } = 0.05;
    [JsonPropertyName("legendaryHardAt")] public int LegendaryHardAt { get; set; } = 80;
}

public sealed class BannerDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonPropertyName("pityGroup")] public string PityGroup { get; set; } = "";
    [JsonPropertyName("isOneTime")] public bool IsOneTime { get; set; }
    [JsonPropertyName("guaranteedMinRarity")] public string GuaranteedMinRarity { get; set; } = "Common";
    [JsonPropertyName("featuredRate")] public double FeaturedRate { get; set; } = 0.50;
    [JsonPropertyName("featuredIds")] public List<string> FeaturedIds { get; set; } = new();
    [JsonPropertyName("poolType")] public string PoolType { get; set; } = "creature";
    [JsonPropertyName("poolIds")] public List<string> PoolIds { get; set; } = new();
    [JsonPropertyName("description")] public string Description { get; set; } = "";

    public SummonRarity MinRarityEnum => Enum.TryParse<SummonRarity>(GuaranteedMinRarity, true, out var r)
        ? r
        : SummonRarity.Common;
}

public sealed class SummonCatalog
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; }
    [JsonPropertyName("costSingle")] public int CostSingle { get; set; } = 1;
    [JsonPropertyName("costTen")] public int CostTen { get; set; } = 10;
    [JsonPropertyName("maxHistory")] public int MaxHistory { get; set; } = 200;
    [JsonPropertyName("pity")] public PityConfig Pity { get; set; } = new();
    [JsonPropertyName("baseRates")] public Dictionary<string, double> BaseRates { get; set; } = new();
    [JsonPropertyName("duplicateEcho")] public Dictionary<string, int> DuplicateEcho { get; set; } = new();
    [JsonPropertyName("starPromoteCosts")] public List<int> StarPromoteCosts { get; set; } = new();
    [JsonPropertyName("banners")] public List<BannerDef> Banners { get; set; } = new();

    public BannerDef GetBanner(string bannerId) =>
        Banners.FirstOrDefault(b => string.Equals(b.Id, bannerId, StringComparison.Ordinal))
        ?? throw new ArgumentException($"Unknown bannerId: {bannerId}");

    public double GetBaseRate(SummonRarity r) =>
        BaseRates.TryGetValue(r.ToString(), out double v) ? v : 0.0;

    public int GetDuplicateEcho(SummonRarity r) =>
        DuplicateEcho.TryGetValue(r.ToString(), out int v) ? v : 10;
}

public sealed class BannerPityState
{
    [JsonPropertyName("epicPity")] public int EpicPity { get; set; }
    [JsonPropertyName("legendaryPity")] public int LegendaryPity { get; set; }
    [JsonPropertyName("featuredGuaranteed")] public bool FeaturedGuaranteed { get; set; }
}

public sealed class SummonHistoryEntry
{
    [JsonPropertyName("pullIndex")] public int PullIndex { get; set; }
    [JsonPropertyName("bannerId")] public string BannerId { get; set; } = "";
    [JsonPropertyName("itemId")] public string ItemId { get; set; } = "";
    [JsonPropertyName("poolType")] public string PoolType { get; set; } = "creature";
    [JsonPropertyName("rarity")] public string Rarity { get; set; } = "Common";
    [JsonPropertyName("wasFeatured")] public bool WasFeatured { get; set; }
    [JsonPropertyName("wasDuplicate")] public bool WasDuplicate { get; set; }
    [JsonPropertyName("echoGranted")] public int EchoGranted { get; set; }
}

public sealed class CodexEntry
{
    [JsonPropertyName("itemId")] public string ItemId { get; set; } = "";
    [JsonPropertyName("poolType")] public string PoolType { get; set; } = "creature";
    [JsonPropertyName("highestRarity")] public string HighestRarity { get; set; } = "Common";
    [JsonPropertyName("stars")] public int Stars { get; set; } = 1;
    [JsonPropertyName("ownedCount")] public int OwnedCount { get; set; }
    [JsonPropertyName("firstBannerId")] public string FirstBannerId { get; set; } = "";
}

public sealed class SummonSaveState
{
    [JsonPropertyName("totalPulls")] public int TotalPulls { get; set; }
    [JsonPropertyName("starterClaimed")] public bool StarterClaimed { get; set; }
    [JsonPropertyName("pityByGroup")] public Dictionary<string, BannerPityState> PityByGroup { get; set; } = new();
    [JsonPropertyName("history")] public List<SummonHistoryEntry> History { get; set; } = new();
    [JsonPropertyName("codex")] public Dictionary<string, CodexEntry> Codex { get; set; } = new();
}

public sealed record SummonPullOutcome(
    int PullIndex,
    string BannerId,
    string ItemId,
    string PoolType,
    SummonRarity Rarity,
    bool WasFeatured,
    bool WasDuplicate,
    int EchoGranted,
    int EpicPityAfter,
    int LegendaryPityAfter,
    bool FeaturedGuaranteedAfter);

public sealed record GachaSimReport(
    int TotalPulls,
    int RawRollsCount,
    IReadOnlyDictionary<SummonRarity, double> RawObservedPct,
    IReadOnlyDictionary<SummonRarity, double> ExpectedBasePct,
    int MaxPullsBetweenEpicPlus,
    int MaxPullsBetweenLegendaries,
    int ConsecutiveOffBannerLegendaries,
    double FeaturedOfLegendaryPct,
    int LegendaryCount)
{
    public bool VerifyAll(double rateTolPct = 0.15)
    {
        foreach (SummonRarity r in Enum.GetValues<SummonRarity>())
        {
            if (Math.Abs(RawObservedPct[r] - ExpectedBasePct[r]) > rateTolPct)
                return false;
        }
        return MaxPullsBetweenEpicPlus <= 10
            && MaxPullsBetweenLegendaries <= 80
            && ConsecutiveOffBannerLegendaries == 0;
    }
}

/// <summary>
/// Pure deterministic C# summoning engine with dedicated RngStream,
/// data-driven rates/pity from summon.json, 50/50 featured guarantee,
/// Echo duplicate conversion, Codex tracking, and 1M-pull sim:gacha.
/// </summary>
public static class SummonEngine
{
    private static readonly SummonRarity[] RarityDesc =
    {
        SummonRarity.Legendary,
        SummonRarity.Epic,
        SummonRarity.Rare,
        SummonRarity.Uncommon,
        SummonRarity.Common,
    };

    public static SummonCatalog LoadCatalog(string summonJsonPath)
    {
        string raw = File.ReadAllText(summonJsonPath);
        SummonCatalog? cat = JsonSerializer.Deserialize<SummonCatalog>(raw);
        if (cat == null)
            throw new InvalidDataException($"Failed to parse {summonJsonPath}");
        ValidateCatalog(cat);
        return cat;
    }

    public static void ValidateCatalog(SummonCatalog cat)
    {
        if (cat.CostSingle <= 0 || cat.CostTen <= 0)
            throw new InvalidDataException("Summon costs must be positive.");
        if (cat.Pity.EpicGuaranteedAt != 10 || cat.Pity.LegendarySoftStart != 60 || cat.Pity.LegendaryHardAt != 80)
            throw new InvalidDataException("Pity thresholds must match 10 / 60 / 80.");
        double sum = 0.0;
        foreach (SummonRarity r in Enum.GetValues<SummonRarity>())
            sum += cat.GetBaseRate(r);
        if (Math.Abs(sum - 1.0) > 1e-6)
            throw new InvalidDataException($"BaseRates must sum to 1.0, got {sum:F6}");
        if (cat.Banners.Count < 4)
            throw new InvalidDataException("Expected 4 canon banners.");
        foreach (BannerDef b in cat.Banners)
        {
            if (b.PoolIds.Count == 0 || b.FeaturedIds.Count == 0)
                throw new InvalidDataException($"Banner {b.Id} has empty pool/featured list.");
        }
    }

    public static BannerPityState GetOrCreatePity(SaveFile save, BannerDef banner)
    {
        string key = string.IsNullOrEmpty(banner.PityGroup) ? banner.Id : banner.PityGroup;
        if (!save.Summon.PityByGroup.TryGetValue(key, out BannerPityState? st))
        {
            st = new BannerPityState();
            save.Summon.PityByGroup[key] = st;
        }
        return st;
    }

    public static int GetCost(SummonCatalog catalog, int count) =>
        count == 10 ? catalog.CostTen : catalog.CostSingle * count;

    public static List<SummonPullOutcome> ExecutePulls(
        SaveFile save,
        SummonCatalog catalog,
        ContentRegistry? registry,
        string bannerId,
        int count,
        string? starterClassId = null)
    {
        if (count != 1 && count != 10)
            throw new ArgumentException("Pull count must be 1 or 10.");

        BannerDef banner = catalog.GetBanner(bannerId);
        if (banner.IsOneTime && save.Summon.StarterClaimed)
            throw new InvalidOperationException("Starter Shrine has already been claimed.");

        int cost = GetCost(catalog, count);
        if (save.Currencies.Sigils < cost)
            throw new InvalidOperationException($"Not enough Sigils ({save.Currencies.Sigils} < {cost}).");

        save.Currencies.Sigils -= cost;
        if (banner.IsOneTime)
            save.Summon.StarterClaimed = true;

        RngStream rng = RngStream.Deserialize(save.Rng.Gacha);
        BannerPityState pity = GetOrCreatePity(save, banner);
        var outcomes = new List<SummonPullOutcome>(count);

        for (int i = 0; i < count; i++)
        {
            SummonPullOutcome outcome = RollSingle(save, catalog, registry, banner, pity, rng, starterClassId, out _);
            outcomes.Add(outcome);
        }

        save.Rng.Gacha = rng.Serialize();
        return outcomes;
    }

    private static SummonPullOutcome RollSingle(
        SaveFile save,
        SummonCatalog catalog,
        ContentRegistry? registry,
        BannerDef banner,
        BannerPityState pity,
        RngStream rng,
        string? starterClassId,
        out bool wasRawBaseRoll)
    {
        double baseLeg = catalog.GetBaseRate(SummonRarity.Legendary);
        double legChance = baseLeg;
        bool legPityActive = pity.LegendaryPity >= catalog.Pity.LegendarySoftStart - 1;
        if (pity.LegendaryPity >= catalog.Pity.LegendaryHardAt - 1)
        {
            legChance = 1.0;
        }
        else if (legPityActive)
        {
            int stepsIntoSoft = pity.LegendaryPity - (catalog.Pity.LegendarySoftStart - 2);
            legChance = Math.Min(1.0, baseLeg + stepsIntoSoft * catalog.Pity.LegendarySoftStep);
        }

        bool epicPityDue = pity.EpicPity >= catalog.Pity.EpicGuaranteedAt - 1;
        wasRawBaseRoll = !legPityActive && !epicPityDue && banner.MinRarityEnum == SummonRarity.Common;

        SummonRarity rarity;
        if (legChance >= 1.0)
        {
            rarity = SummonRarity.Legendary;
        }
        else if (legPityActive)
        {
            rarity = rng.Chance(legChance)
                ? SummonRarity.Legendary
                : RollNonLegendary(catalog, rng, epicPityDue);
        }
        else
        {
            rarity = RollBaseRarity(catalog, rng);
            if (epicPityDue && rarity < SummonRarity.Epic)
                rarity = SummonRarity.Epic;
        }

        if (rarity < banner.MinRarityEnum)
            rarity = banner.MinRarityEnum;

        bool wasFeatured = false;
        string itemId;
        if (rarity == SummonRarity.Legendary)
        {
            if (pity.FeaturedGuaranteed || rng.Chance(banner.FeaturedRate))
            {
                wasFeatured = true;
                pity.FeaturedGuaranteed = false;
                itemId = PickStarterOrPool(banner.FeaturedIds, starterClassId, rng);
            }
            else
            {
                pity.FeaturedGuaranteed = true;
                var offBanner = banner.PoolIds.Where(id => !banner.FeaturedIds.Contains(id)).ToList();
                itemId = offBanner.Count > 0
                    ? rng.Pick(offBanner)
                    : PickStarterOrPool(banner.PoolIds, starterClassId, rng);
            }
            pity.LegendaryPity = 0;
            pity.EpicPity = 0;
        }
        else
        {
            pity.LegendaryPity++;
            pity.EpicPity = rarity >= SummonRarity.Epic ? 0 : pity.EpicPity + 1;
            itemId = PickStarterOrPool(banner.PoolIds, starterClassId, rng);
        }

        save.Summon.TotalPulls++;
        int pullIndex = save.Summon.TotalPulls;

        bool isNew = !save.Summon.Codex.TryGetValue(itemId, out CodexEntry? codex);
        int echoGranted = isNew ? 0 : catalog.GetDuplicateEcho(rarity);
        if (isNew)
        {
            codex = new CodexEntry
            {
                ItemId = itemId,
                PoolType = banner.PoolType,
                HighestRarity = rarity.ToString(),
                Stars = 1,
                OwnedCount = 1,
                FirstBannerId = banner.Id,
            };
            save.Summon.Codex[itemId] = codex;
        }
        else
        {
            codex!.OwnedCount++;
            if (Enum.TryParse<SummonRarity>(codex.HighestRarity, true, out var prevR) && rarity > prevR)
                codex.HighestRarity = rarity.ToString();
            save.Currencies.Echo += echoGranted;
        }

        if (banner.PoolType == "part")
        {
            save.PartInventory[itemId] = save.PartInventory.GetValueOrDefault(itemId, 0) + 1;
        }
        else if (isNew && registry != null && registry.FramesById.ContainsKey(itemId))
        {
            CreatureInstance inst = GenomeModel.CreateCreatureFromFrame($"sum_{pullIndex}_{itemId}", itemId, registry);
            save.Box.Add(inst);
        }

        save.Summon.History.Insert(0, new SummonHistoryEntry
        {
            PullIndex = pullIndex,
            BannerId = banner.Id,
            ItemId = itemId,
            PoolType = banner.PoolType,
            Rarity = rarity.ToString(),
            WasFeatured = wasFeatured,
            WasDuplicate = !isNew,
            EchoGranted = echoGranted,
        });
        if (save.Summon.History.Count > catalog.MaxHistory)
            save.Summon.History.RemoveRange(catalog.MaxHistory, save.Summon.History.Count - catalog.MaxHistory);

        return new SummonPullOutcome(
            pullIndex,
            banner.Id,
            itemId,
            banner.PoolType,
            rarity,
            wasFeatured,
            !isNew,
            echoGranted,
            pity.EpicPity,
            pity.LegendaryPity,
            pity.FeaturedGuaranteed);
    }

    private static string PickStarterOrPool(IReadOnlyList<string> pool, string? starterClassId, RngStream rng)
    {
        if (!string.IsNullOrEmpty(starterClassId))
        {
            string? match = pool.FirstOrDefault(id => id.EndsWith($"_{starterClassId}", StringComparison.Ordinal));
            if (match != null) return match;
        }
        return rng.Pick(pool);
    }

    private static SummonRarity RollBaseRarity(SummonCatalog catalog, RngStream rng)
    {
        double roll = rng.Next();
        double acc = 0.0;
        foreach (SummonRarity r in RarityDesc)
        {
            acc += catalog.GetBaseRate(r);
            if (roll < acc) return r;
        }
        return SummonRarity.Common;
    }

    private static SummonRarity RollNonLegendary(SummonCatalog catalog, RngStream rng, bool epicMin)
    {
        if (epicMin) return SummonRarity.Epic;
        double nonLegTotal = 1.0 - catalog.GetBaseRate(SummonRarity.Legendary);
        double roll = rng.Next() * nonLegTotal;
        double acc = 0.0;
        foreach (SummonRarity r in new[] { SummonRarity.Epic, SummonRarity.Rare, SummonRarity.Uncommon, SummonRarity.Common })
        {
            acc += catalog.GetBaseRate(r);
            if (roll < acc) return r;
        }
        return SummonRarity.Common;
    }

    public static bool PromoteStar(SaveFile save, SummonCatalog catalog, string itemId, out int newStars, out int costSpent)
    {
        newStars = 0;
        costSpent = 0;
        if (!save.Summon.Codex.TryGetValue(itemId, out CodexEntry? entry) || entry.Stars >= 5)
            return false;
        if (entry.Stars < 1 || entry.Stars >= catalog.StarPromoteCosts.Count)
            return false;

        int cost = catalog.StarPromoteCosts[entry.Stars];
        if (save.Currencies.Echo < cost)
            return false;

        save.Currencies.Echo -= cost;
        entry.Stars++;
        foreach (CreatureInstance c in save.Box.Concat(save.Party))
        {
            if (c.Genome.FrameId == itemId && c.Stars < entry.Stars)
                c.Stars = entry.Stars;
        }
        newStars = entry.Stars;
        costSpent = cost;
        return true;
    }

    public static GachaSimReport RunMonteCarlo(
        SummonCatalog catalog,
        string bannerId = "featured",
        int totalPulls = 1_000_000,
        string seed = "sim:gacha:1m")
    {
        BannerDef banner = catalog.GetBanner(bannerId);
        var save = SaveSystem.CreateEmptySave(0, "sim");
        save.Currencies.Sigils = totalPulls * catalog.CostSingle;
        RngStream rng = RngStream.Create(seed);
        BannerPityState pity = GetOrCreatePity(save, banner);

        var rawCounts = Enum.GetValues<SummonRarity>().ToDictionary(r => r, _ => 0);
        int rawTotal = 0;
        int pullsSinceEpic = 0, maxSinceEpic = 0;
        int pullsSinceLeg = 0, maxSinceLeg = 0;
        int legCount = 0, featCount = 0;
        int consecOffBanner = 0, maxConsecOffBanner = 0;

        for (int i = 0; i < totalPulls; i++)
        {
            // Keep history bounded in-place without O(N) List.Insert(0) overhead during 1M loop
            if (save.Summon.History.Count >= catalog.MaxHistory)
                save.Summon.History.Clear();

            SummonPullOutcome res = RollSingle(save, catalog, null, banner, pity, rng, null, out bool wasRaw);
            if (wasRaw)
            {
                rawTotal++;
                rawCounts[res.Rarity]++;
            }

            pullsSinceEpic++;
            pullsSinceLeg++;
            if (res.Rarity >= SummonRarity.Epic)
            {
                if (pullsSinceEpic > maxSinceEpic) maxSinceEpic = pullsSinceEpic;
                pullsSinceEpic = 0;
            }
            if (res.Rarity == SummonRarity.Legendary)
            {
                if (pullsSinceLeg > maxSinceLeg) maxSinceLeg = pullsSinceLeg;
                pullsSinceLeg = 0;
                legCount++;
                if (res.WasFeatured)
                {
                    featCount++;
                    consecOffBanner = 0;
                }
                else
                {
                    consecOffBanner++;
                    if (consecOffBanner > maxConsecOffBanner) maxConsecOffBanner = consecOffBanner;
                }
            }
        }

        var rawObs = new Dictionary<SummonRarity, double>();
        var expPct = new Dictionary<SummonRarity, double>();
        foreach (SummonRarity r in Enum.GetValues<SummonRarity>())
        {
            rawObs[r] = rawTotal > 0 ? rawCounts[r] * 100.0 / rawTotal : 0.0;
            expPct[r] = catalog.GetBaseRate(r) * 100.0;
        }

        double featPct = legCount > 0 ? featCount * 100.0 / legCount : 0.0;
        return new GachaSimReport(
            totalPulls,
            rawTotal,
            rawObs,
            expPct,
            maxSinceEpic,
            maxSinceLeg,
            Math.Max(0, maxConsecOffBanner - 1),
            featPct,
            legCount);
    }
}
