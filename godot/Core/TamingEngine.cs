#nullable enable
using System;

namespace ProjectMenagerie.Core;

public sealed record BondOutcome(
    bool Allowed,
    bool Success,
    double Chance,
    string? TamedCreatureUid,
    string Message);

/// <summary>
/// Pure deterministic C# taming (Bond) engine.
/// Only Common and Uncommon wild creatures can be tamed (per economy-and-gacha.md).
/// Uses dedicated World RngStream persisted in SaveFile.
/// </summary>
public static class TamingEngine
{
    public static bool CanTame(string rarity) =>
        string.Equals(rarity, "common", StringComparison.OrdinalIgnoreCase)
        || string.Equals(rarity, "uncommon", StringComparison.OrdinalIgnoreCase);

    public static double ComputeBondChance(
        double remainingHpRatio,
        int baitTier,
        string rarity,
        int playerAvgLevel,
        int wildLevel)
    {
        if (!CanTame(rarity)) return 0.0;
        double hpBonus = (1.0 - Math.Clamp(remainingHpRatio, 0.0, 1.0)) * 0.45;
        double baitBonus = Math.Clamp(baitTier, 0, 2) * 0.15;
        double rarityPenalty = string.Equals(rarity, "uncommon", StringComparison.OrdinalIgnoreCase) ? -0.10 : 0.0;
        double levelBonus = Math.Clamp((playerAvgLevel - wildLevel) * 0.03, -0.15, 0.15);
        return Math.Clamp(0.35 + hpBonus + baitBonus + rarityPenalty + levelBonus, 0.10, 0.95);
    }

    public static BondOutcome AttemptBond(
        SaveFile save,
        WildEntityState wild,
        double remainingHpRatio,
        int baitTier,
        ContentRegistry registry)
    {
        if (!CanTame(wild.Rarity))
            return new BondOutcome(false, false, 0.0, null, "Rare+ creatures cannot be wild-tamed.");

        int baitCost = baitTier > 0 ? baitTier * 10 : 0;
        if (baitCost > 0)
        {
            if (save.Currencies.Coins < baitCost)
                return new BondOutcome(false, false, 0.0, null, $"Need {baitCost} Coins for bait.");
            save.Currencies.Coins -= baitCost;
        }

        int avgLvl = save.Party.Count > 0 ? (int)Math.Round(save.Party[0].Level * 1.0) : 3;
        double chance = ComputeBondChance(remainingHpRatio, baitTier, wild.Rarity, avgLvl, wild.Level);

        RngStream rng = RngStream.Deserialize(save.Rng.World);
        bool ok = rng.Chance(chance);
        save.Rng.World = rng.Serialize();

        if (!ok)
            return new BondOutcome(true, false, chance, null, $"Bond failed ({chance * 100:F0}% chance).");

        wild.Defeated = true;
        save.Counters["tamed"] = (save.Counters.TryGetValue("tamed", out int prevTamed) ? prevTamed : 0) + 1;
        string uid = $"tamed_{save.Counters["tamed"]}_{wild.FrameId}";
        CreatureInstance inst = GenomeModel.CreateCreatureFromFrame(uid, wild.FrameId, registry);
        inst.Level = wild.Level;
        save.Box.Add(inst);
        if (save.Party.Count < 3)
            save.Party.Add(inst);

        if (!save.Summon.Codex.TryGetValue(wild.FrameId, out CodexEntry? codex))
        {
            save.Summon.Codex[wild.FrameId] = new CodexEntry
            {
                ItemId = wild.FrameId,
                PoolType = "creature",
                HighestRarity = char.ToUpperInvariant(wild.Rarity[0]) + wild.Rarity[1..].ToLowerInvariant(),
                Stars = 1,
                OwnedCount = 1,
                FirstBannerId = "wild_tame",
            };
        }
        else
        {
            codex.OwnedCount++;
        }

        return new BondOutcome(true, true, chance, uid, $"Bonded {wild.FrameId} (Lv.{wild.Level})!");
    }
}
