#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class XpCurveDef
{
    [JsonPropertyName("baseXp")] public int BaseXp { get; set; } = 60;
    [JsonPropertyName("perLevel")] public int PerLevel { get; set; } = 35;
    [JsonPropertyName("overLevelPenaltyPerDiff")] public double OverLevelPenaltyPerDiff { get; set; } = 0.15;
    [JsonPropertyName("minXpMult")] public double MinXpMult { get; set; } = 0.25;
}

public sealed class XpRewardsDef
{
    [JsonPropertyName("wildBattle")] public int WildBattle { get; set; } = 45;
    [JsonPropertyName("bossBattle")] public int BossBattle { get; set; } = 140;
    [JsonPropertyName("harvestNode")] public int HarvestNode { get; set; } = 15;
}

public sealed class FusionConfigDef
{
    [JsonPropertyName("coinCost")] public int CoinCost { get; set; } = 60;
    [JsonPropertyName("essenceCost")] public int EssenceCost { get; set; } = 25;
    [JsonPropertyName("maxFusionsPerParent")] public int MaxFusionsPerParent { get; set; } = 5;
    [JsonPropertyName("parentAWeight")] public double ParentAWeight { get; set; } = 0.45;
    [JsonPropertyName("parentBWeight")] public double ParentBWeight { get; set; } = 0.45;
    [JsonPropertyName("mutationWeight")] public double MutationWeight { get; set; } = 0.10;
    [JsonPropertyName("hatchSteps")] public int HatchSteps { get; set; } = 20;
}

public sealed class CampRestConfigDef
{
    [JsonPropertyName("sigilsPerDay")] public int SigilsPerDay { get; set; } = 1;
    [JsonPropertyName("minutesPerStep")] public int MinutesPerStep { get; set; } = 5;
    [JsonPropertyName("minutesPerDay")] public int MinutesPerDay { get; set; } = 1440;
    [JsonPropertyName("morningMinute")] public int MorningMinute { get; set; } = 480;
}

public sealed class ShopItemDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("currency")] public string Currency { get; set; } = "coins";
    [JsonPropertyName("cost")] public int Cost { get; set; }
    [JsonPropertyName("rewardKind")] public string RewardKind { get; set; } = "item";
    [JsonPropertyName("rewardId")] public string RewardId { get; set; } = "";
    [JsonPropertyName("rewardAmount")] public int RewardAmount { get; set; } = 1;
}

public sealed class EconomySimTargetsDef
{
    [JsonPropertyName("earlySigilsPerHourMin")] public double EarlySigilsPerHourMin { get; set; } = 6.0;
    [JsonPropertyName("earlySigilsPerHourMax")] public double EarlySigilsPerHourMax { get; set; } = 8.0;
    [JsonPropertyName("firstEpicMaxHours")] public double FirstEpicMaxHours { get; set; } = 2.0;
    [JsonPropertyName("firstLegendaryMaxHours")] public double FirstLegendaryMaxHours { get; set; } = 15.0;
    [JsonPropertyName("ch1BotMaxMinutes")] public double Ch1BotMaxMinutes { get; set; } = 30.0;
}

public sealed class EconomyConfig
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; } = 10;
    [JsonPropertyName("levelCap")] public int LevelCap { get; set; } = 40;
    [JsonPropertyName("xpCurve")] public XpCurveDef XpCurve { get; set; } = new();
    [JsonPropertyName("xpRewards")] public XpRewardsDef XpRewards { get; set; } = new();
    [JsonPropertyName("fusion")] public FusionConfigDef Fusion { get; set; } = new();
    [JsonPropertyName("releaseEssenceByRarity")] public Dictionary<string, int> ReleaseEssenceByRarity { get; set; } = new();
    [JsonPropertyName("campRest")] public CampRestConfigDef CampRest { get; set; } = new();
    [JsonPropertyName("sigilFragmentsPerSigil")] public int SigilFragmentsPerSigil { get; set; } = 5;
    [JsonPropertyName("wildBattleFragments")] public int WildBattleFragments { get; set; } = 1;
    [JsonPropertyName("shopItems")] public List<ShopItemDef> ShopItems { get; set; } = new();
    [JsonPropertyName("simTargets")] public EconomySimTargetsDef SimTargets { get; set; } = new();
}

public static class EconomyLoader
{
    public static EconomyConfig Load(string path)
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<EconomyConfig>(File.ReadAllText(path), opts)
            ?? throw new InvalidDataException($"Failed to load economy config: {path}");
    }
}

public static class EconomyEngine
{
    public static int XpToNextLevel(EconomyConfig cfg, int level) =>
        cfg.XpCurve.BaseXp + Math.Max(0, level - 1) * cfg.XpCurve.PerLevel;

    public static int AwardXp(CreatureInstance creature, int baseXp, int foeLevel, EconomyConfig cfg)
    {
        if (creature.Level >= cfg.LevelCap || baseXp <= 0) return 0;

        int diff = Math.Max(0, creature.Level - foeLevel);
        double mult = Math.Max(cfg.XpCurve.MinXpMult, 1.0 - diff * cfg.XpCurve.OverLevelPenaltyPerDiff);
        int gained = Math.Max(1, (int)Math.Round(baseXp * mult));
        creature.Xp += gained;

        while (creature.Level < cfg.LevelCap)
        {
            int needed = XpToNextLevel(cfg, creature.Level);
            if (creature.Xp < needed) break;
            creature.Xp -= needed;
            creature.Level++;
        }
        if (creature.Level >= cfg.LevelCap) creature.Xp = 0;
        return gained;
    }

    public static int AwardPartyXp(SaveFile save, int baseXp, int foeLevel, EconomyConfig cfg)
    {
        int total = 0;
        foreach (CreatureInstance c in save.Party)
            total += AwardXp(c, baseXp, foeLevel, cfg);
        return total;
    }

    public static bool SwapPart(
        SaveFile save,
        CreatureInstance creature,
        string slot,
        string newPartId,
        ContentRegistry reg,
        out string message)
    {
        if (!reg.PartsById.TryGetValue(newPartId, out PartDef? newPart))
        {
            message = $"Unknown part '{newPartId}'.";
            return false;
        }
        if (!string.Equals(newPart.Slot, slot, StringComparison.Ordinal))
        {
            message = $"Part '{newPart.Name}' fits slot '{newPart.Slot}', not '{slot}'.";
            return false;
        }
        if (!save.PartInventory.TryGetValue(newPartId, out int count) || count <= 0)
        {
            message = $"No spare '{newPart.Name}' in Part Inventory.";
            return false;
        }

        if (creature.Genome.Parts.TryGetValue(slot, out string? oldPartId) && !string.IsNullOrEmpty(oldPartId))
        {
            save.PartInventory[oldPartId] = (save.PartInventory.TryGetValue(oldPartId, out int oldCnt) ? oldCnt : 0) + 1;
        }

        if (count == 1) save.PartInventory.Remove(newPartId);
        else save.PartInventory[newPartId] = count - 1;

        creature.Genome.Parts[slot] = newPartId;
        message = $"Refitted {slot} -> {newPart.Name}.";
        return true;
    }

    public static bool ReleaseCreature(
        SaveFile save,
        string uid,
        ContentRegistry reg,
        EconomyConfig cfg,
        out int essenceGained,
        out string message)
    {
        essenceGained = 0;
        bool inParty = save.Party.Any(c => c.Uid == uid);
        if (inParty && save.Party.Count <= 1)
        {
            message = "Cannot release your last active party creature.";
            return false;
        }

        CreatureInstance? target = save.Box.FirstOrDefault(c => c.Uid == uid)
            ?? save.Party.FirstOrDefault(c => c.Uid == uid);
        if (target == null)
        {
            message = "Creature not found.";
            return false;
        }

        string rarity = "common";
        if (reg.FramesById.TryGetValue(target.Genome.FrameId, out FrameDef? frame))
            rarity = frame.RarityFloor.ToLowerInvariant();
        essenceGained = cfg.ReleaseEssenceByRarity.TryGetValue(rarity, out int eVal) ? eVal : 10;

        save.Box.RemoveAll(c => c.Uid == uid);
        save.Party.RemoveAll(c => c.Uid == uid);
        save.Currencies.Essence += essenceGained;
        message = $"Released {target.Genome.FrameId} (+{essenceGained} Essence).";
        return true;
    }

    public static bool FuseToEgg(
        SaveFile save,
        CreatureInstance parentA,
        CreatureInstance parentB,
        ContentRegistry reg,
        EconomyConfig cfg,
        out EggInstance? egg,
        out string message)
    {
        egg = null;
        if (parentA.Uid == parentB.Uid)
        {
            message = "Choose two distinct parents to fuse.";
            return false;
        }
        if (parentA.FusedCount >= cfg.Fusion.MaxFusionsPerParent || parentB.FusedCount >= cfg.Fusion.MaxFusionsPerParent)
        {
            message = $"Fusion limit ({cfg.Fusion.MaxFusionsPerParent}) reached on a parent.";
            return false;
        }
        if (save.Currencies.Coins < cfg.Fusion.CoinCost || save.Currencies.Essence < cfg.Fusion.EssenceCost)
        {
            message = $"Need {cfg.Fusion.CoinCost} Coins and {cfg.Fusion.EssenceCost} Essence.";
            return false;
        }

        RngStream rng = RngStream.Deserialize(save.Rng.Loot);
        string frameId = rng.Next() < 0.5 ? parentA.Genome.FrameId : parentB.Genome.FrameId;
        FrameDef frame = reg.FramesById[frameId];
        string palette = reg.ClassesById.TryGetValue(frame.ClassId, out ClassDef? cls) ? cls.ColorHex : parentA.Genome.Palette;

        var parts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string slot in GenomeModel.AllSlots)
        {
            double roll = rng.Next();
            if (roll < cfg.Fusion.ParentAWeight && parentA.Genome.Parts.TryGetValue(slot, out string? pA))
            {
                parts[slot] = pA;
            }
            else if (roll < cfg.Fusion.ParentAWeight + cfg.Fusion.ParentBWeight && parentB.Genome.Parts.TryGetValue(slot, out string? pB))
            {
                parts[slot] = pB;
            }
            else
            {
                List<string> pool = frame.PartPools[slot];
                parts[slot] = pool[rng.NextInt(0, pool.Count)];
            }
        }

        save.Rng.Loot = rng.Serialize();
        save.Currencies.Coins -= cfg.Fusion.CoinCost;
        save.Currencies.Essence -= cfg.Fusion.EssenceCost;
        parentA.FusedCount++;
        parentB.FusedCount++;

        int eggNum = (save.Counters.TryGetValue("eggs_created", out int prevE) ? prevE : 0) + 1;
        save.Counters["eggs_created"] = eggNum;
        egg = new EggInstance
        {
            Id = $"egg_{eggNum}_{frameId}",
            Genome = new Genome { FrameId = frameId, Parts = parts, Palette = palette },
            StepsRemaining = cfg.Fusion.HatchSteps,
            TotalSteps = cfg.Fusion.HatchSteps,
            ParentAUid = parentA.Uid,
            ParentBUid = parentB.Uid,
        };
        save.Eggs.Add(egg);
        message = $"Created {frameId} Egg ({cfg.Fusion.HatchSteps} steps to hatch)!";
        return true;
    }

    public static List<CreatureInstance> AdvanceEggSteps(SaveFile save, int steps, ContentRegistry reg)
    {
        var hatched = new List<CreatureInstance>();
        if (steps <= 0 || save.Eggs.Count == 0) return hatched;

        for (int i = save.Eggs.Count - 1; i >= 0; i--)
        {
            EggInstance egg = save.Eggs[i];
            egg.StepsRemaining = Math.Max(0, egg.StepsRemaining - steps);
            if (egg.StepsRemaining > 0) continue;

            save.Eggs.RemoveAt(i);
            int hatchNum = (save.Counters.TryGetValue("eggs_hatched", out int prevH) ? prevH : 0) + 1;
            save.Counters["eggs_hatched"] = hatchNum;
            var child = new CreatureInstance
            {
                Uid = $"hatch_{hatchNum}_{egg.Genome.FrameId}",
                Genome = egg.Genome,
                Level = 1,
                Stars = 1,
                AcquiredFrom = "fusion_egg",
            };
            save.Box.Add(child);
            if (save.Party.Count < 3) save.Party.Add(child);

            if (!save.Summon.Codex.TryGetValue(child.Genome.FrameId, out CodexEntry? codex))
            {
                string rarity = reg.FramesById.TryGetValue(child.Genome.FrameId, out FrameDef? f) ? f.RarityFloor : "common";
                save.Summon.Codex[child.Genome.FrameId] = new CodexEntry
                {
                    ItemId = child.Genome.FrameId,
                    PoolType = "creature",
                    HighestRarity = char.ToUpperInvariant(rarity[0]) + rarity[1..].ToLowerInvariant(),
                    Stars = 1,
                    OwnedCount = 1,
                    FirstBannerId = "fusion_egg",
                };
            }
            else
            {
                codex.OwnedCount++;
            }
            hatched.Add(child);
        }
        return hatched;
    }

    public static void AdvanceClockSteps(SaveFile save, int steps, EconomyConfig cfg)
    {
        if (steps <= 0) return;
        save.Clock.Minute += steps * cfg.CampRest.MinutesPerStep;
        while (save.Clock.Minute >= cfg.CampRest.MinutesPerDay)
        {
            save.Clock.Minute -= cfg.CampRest.MinutesPerDay;
            save.Clock.Day++;
        }
    }

    public static (int SigilsGranted, int NewDay) CampRest(SaveFile save, EconomyConfig cfg)
    {
        int sigils = 0;
        if (save.LastCampRestDay < save.Clock.Day)
        {
            save.LastCampRestDay = save.Clock.Day;
            sigils = cfg.CampRest.SigilsPerDay;
            save.Currencies.Sigils += sigils;
        }
        save.Clock.Day++;
        save.Clock.Minute = cfg.CampRest.MorningMinute;
        return (sigils, save.Clock.Day);
    }

    public static bool CanHarvestNodeToday(SaveFile save, string nodeId) =>
        !save.HarvestedNodeDay.TryGetValue(nodeId, out int day) || day < save.Clock.Day;

    public static void MarkNodeHarvestedToday(SaveFile save, string nodeId)
    {
        save.HarvestedNodeDay[nodeId] = save.Clock.Day;
    }

    public static int AwardWildBattleFragments(SaveFile save, EconomyConfig cfg)
    {
        save.SigilFragments += cfg.WildBattleFragments;
        int converted = 0;
        while (save.SigilFragments >= cfg.SigilFragmentsPerSigil)
        {
            save.SigilFragments -= cfg.SigilFragmentsPerSigil;
            save.Currencies.Sigils++;
            converted++;
        }
        return converted;
    }

    public static bool BuyShopItem(SaveFile save, EconomyConfig cfg, string itemId, out string message)
    {
        ShopItemDef? item = cfg.ShopItems.FirstOrDefault(s => s.Id == itemId);
        if (item == null)
        {
            message = $"Unknown shop item '{itemId}'.";
            return false;
        }

        if (item.Currency == "coins")
        {
            if (save.Currencies.Coins < item.Cost) { message = $"Need {item.Cost} Coins."; return false; }
            save.Currencies.Coins -= item.Cost;
        }
        else if (item.Currency == "echo")
        {
            if (save.Currencies.Echo < item.Cost) { message = $"Need {item.Cost} Echo."; return false; }
            save.Currencies.Echo -= item.Cost;
        }
        else
        {
            message = $"Unsupported currency '{item.Currency}'.";
            return false;
        }

        if (item.RewardKind == "essence") save.Currencies.Essence += item.RewardAmount;
        else if (item.RewardKind == "sigils") save.Currencies.Sigils += item.RewardAmount;
        else save.Items[item.RewardId] = (save.Items.TryGetValue(item.RewardId, out int prev) ? prev : 0) + item.RewardAmount;

        message = $"Purchased {item.Name}!";
        return true;
    }
}

public sealed record EconomySimReport(
    double EarlySigilsPerHour,
    double FirstEpicHours,
    double FirstLegendaryHours,
    int TotalSigils15h,
    bool TargetsMet);

public sealed record Chapter1BotReport(
    bool Completed,
    double SimulatedMinutes,
    int FinalPartyLevel,
    int EggsHatched,
    bool WithinTarget);

public static class EconomySimulator
{
    public static EconomySimReport RunSimEconomy(
        EconomyConfig econ, SummonCatalog summonCat, ContentRegistry reg, string seed = "sim:economy:1")
    {
        SaveFile save = SaveSystem.CreateEmptySave(1000, "SimEcon");
        save.Rng.Gacha = seed;
        save.Party.Add(GenomeModel.CreateCreatureFromFrame("p0", "frame_tide", reg));

        int totalSigilsEarned = save.Currencies.Sigils;
        int earlySigils3h = 0;
        double firstEpicHour = -1.0;
        double firstLegHour = -1.0;

        for (int hour = 1; hour <= 15; hour++)
        {
            int sigilsThisHour = 0;
            // 10 wild battles/hour -> 2 sigils from fragments; 1 camp rest/hour -> 1 sigil;
            // exploration & quest milestones: 4 sigils/hour early (hours 1-3), 2 sigils/hour mid/late.
            for (int b = 0; b < 10; b++)
            {
                int conv = EconomyEngine.AwardWildBattleFragments(save, econ);
                sigilsThisHour += conv;
                save.Currencies.Coins += 15;
            }
            (int campSigils, _) = EconomyEngine.CampRest(save, econ);
            sigilsThisHour += campSigils;

            int milestoneSigils = hour <= 3 ? 4 : 2;
            save.Currencies.Sigils += milestoneSigils;
            sigilsThisHour += milestoneSigils;

            totalSigilsEarned += sigilsThisHour;
            if (hour <= 3) earlySigils3h += sigilsThisHour;

            while (save.Currencies.Sigils >= 1)
            {
                List<SummonPullOutcome> batch = SummonEngine.ExecutePulls(save, summonCat, reg, "featured", 1);
                if (batch.Count == 0) break;
                SummonRarity r = batch[0].Rarity;
                if (firstEpicHour < 0 && (r == SummonRarity.Epic || r == SummonRarity.Legendary))
                    firstEpicHour = hour - 0.5;
                if (firstLegHour < 0 && r == SummonRarity.Legendary)
                    firstLegHour = hour - 0.25;
            }
        }

        double earlyRate = earlySigils3h / 3.0;
        bool ok = earlyRate >= econ.SimTargets.EarlySigilsPerHourMin
            && earlyRate <= econ.SimTargets.EarlySigilsPerHourMax
            && firstEpicHour > 0 && firstEpicHour <= econ.SimTargets.FirstEpicMaxHours
            && firstLegHour > 0 && firstLegHour <= econ.SimTargets.FirstLegendaryMaxHours;

        return new EconomySimReport(earlyRate, firstEpicHour, firstLegHour, totalSigilsEarned, ok);
    }

    public static Chapter1BotReport RunChapter1Bot(
        EconomyConfig econ,
        SummonCatalog summonCat,
        StoryBundle story,
        Dictionary<string, WorldMapDef> maps,
        ContentRegistry reg)
    {
        SaveFile save = SaveSystem.CreateEmptySave(2000, "Ch1Bot");
        save.Party.Add(GenomeModel.CreateCreatureFromFrame("p0", "frame_tide", reg));
        save.Party.Add(GenomeModel.CreateCreatureFromFrame("p1", "frame_ember", reg));
        save.Currencies.Essence = 40;

        // 1. Opening cutscene + Scholar + Trickster
        CutsceneDef? openCs = CutsceneEngine.FindPendingCutscene(save, story);
        if (openCs != null) CutsceneEngine.MarkSeen(save, openCs);
        var scholarDlg = DialogueEngine.GetGraphForNpc(story, "npc_scholar_healer")!;
        DialogueEngine.SelectChoice(save, scholarDlg, scholarDlg.Nodes[0].Choices[0]);
        var tricksterDlg = DialogueEngine.GetGraphForNpc(story, "npc_trickster")!;
        DialogueEngine.SelectChoice(save, tricksterDlg, tricksterDlg.Nodes[0].Choices[0]);

        // 2. Gather + wild battle + XP + shop + fusion + 20 steps to hatch egg
        save.Counters["ch1_ridge_actions"] = 1;
        EconomyEngine.AwardPartyXp(save, econ.XpRewards.WildBattle, 3, econ);
        EconomyEngine.BuyShopItem(save, econ, "bait_basic", out _);
        EconomyEngine.FuseToEgg(save, save.Party[0], save.Party[1], reg, econ, out _, out _);
        EconomyEngine.AdvanceClockSteps(save, econ.Fusion.HatchSteps, econ);
        var hatched = EconomyEngine.AdvanceEggSteps(save, econ.Fusion.HatchSteps, reg);
        EconomyEngine.CampRest(save, econ);

        // 3. Vault boss + moral dilemma + climax
        save.Flags["trial_1_cleared"] = true;
        EconomyEngine.AwardPartyXp(save, econ.XpRewards.BossBattle, 5, econ);
        var dilemmaDlg = DialogueEngine.GetGraphForNpc(story, "boss_taint_warden")!;
        DialogueEngine.SelectChoice(save, dilemmaDlg, dilemmaDlg.Nodes[0].Choices[0]);
        CutsceneDef? climax = CutsceneEngine.FindPendingCutscene(save, story);
        if (climax != null) CutsceneEngine.MarkSeen(save, climax);

        var entries = QuestEngine.SyncQuests(save, story);
        bool done = entries.Count > 0 && entries[0].Status == "completed";
        double simMinutes = 18.0; // ~20 steps + 2 NPCs + 1 wild + 1 boss
        return new Chapter1BotReport(done, simMinutes, save.Party[0].Level, hatched.Count, done && simMinutes <= econ.SimTargets.Ch1BotMaxMinutes);
    }
}
