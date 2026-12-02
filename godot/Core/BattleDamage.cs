#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public readonly record struct DamageRollResult(int Amount, bool Crit, double ClassMult);

public readonly record struct DamageApplyResult(int ShieldBlocked, int HpDamage, bool Defeated);

public static class BattleDamage
{
    public static double GetClassMultiplier(string cardClass, string defenderClass, ContentRegistry registry)
    {
        if (!registry.ClassesById.TryGetValue(cardClass, out ClassDef? def)) return 1.0;
        if (def.Beats == defenderClass) return registry.ClassTable.AdvantageMult;
        if (def.WeakTo == defenderClass) return registry.ClassTable.DisadvantageMult;
        return 1.0;
    }

    public static int GetEffectiveSpeed(BattleCombatant unit)
    {
        bool haste = unit.Statuses.Exists(s => s.Id == "haste");
        bool slow = unit.Statuses.Exists(s => s.Id == "slow");
        double mult = 1.0 + (haste ? 0.25 : 0.0) - (slow ? 0.25 : 0.0);
        return Math.Max(1, (int)Math.Round(unit.Stats.Speed * mult, MidpointRounding.AwayFromZero));
    }

    public static int GetEffectivePower(BattleCombatant unit, TeamState team)
    {
        double mult = 1.0 + (team.LastStandRounds > 0 ? BattleConstants.LastStandPowerBonus : 0.0);
        if (unit.Statuses.Exists(s => s.Id == "fear")) mult -= 0.2;
        return Math.Max(0, (int)Math.Round(unit.Stats.Power * mult, MidpointRounding.AwayFromZero));
    }

    public static double ComputeComboMultiplier(IReadOnlyList<CardDef> cardsForOwner)
    {
        if (cardsForOwner.Count < 2) return 1.0;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        bool hasPair = false;
        foreach (CardDef c in cardsForOwner)
        {
            int next = counts.GetValueOrDefault(c.ClassId, 0) + 1;
            counts[c.ClassId] = next;
            if (next >= 2) hasPair = true;
        }
        if (!hasPair) return 1.0;
        double bonus = Math.Min(BattleConstants.ComboCap, (cardsForOwner.Count - 1) * BattleConstants.ComboStep);
        return 1.0 + bonus;
    }

    public static (int FinalDamage, double ClassMult) ComputeDamagePreview(
        BattleCombatant attacker,
        BattleCombatant defender,
        double cardPower,
        string cardClass,
        TeamState attackerTeam,
        double comboMult,
        ContentRegistry registry,
        bool isCrit = false)
    {
        int effPower = GetEffectivePower(attacker, attackerTeam);
        double raw = cardPower * (1.0 + effPower / 100.0);
        double mitigated = raw * (100.0 / (100.0 + defender.Stats.Guard));
        double classMult = GetClassMultiplier(cardClass, defender.ClassId, registry);
        double sameClassMult = cardClass == attacker.ClassId ? registry.ClassTable.SameClassMult : 1.0;
        double critMult = isCrit ? BattleConstants.CritMult : 1.0;
        int finalDamage = Math.Max(1, (int)Math.Floor(mitigated * classMult * sameClassMult * comboMult * critMult));
        return (finalDamage, classMult);
    }

    public static DamageRollResult RollDamage(
        BattleCombatant attacker,
        BattleCombatant defender,
        double cardPower,
        string cardClass,
        TeamState attackerTeam,
        double comboMult,
        ContentRegistry registry,
        RngStream rng)
    {
        double critChance = Math.Min(BattleConstants.CritCap, attacker.Stats.Focus / BattleConstants.CritDivisor);
        bool crit = rng.Chance(critChance);
        var (dmg, classMult) = ComputeDamagePreview(
            attacker, defender, cardPower, cardClass, attackerTeam, comboMult, registry, crit);
        return new DamageRollResult(dmg, crit, classMult);
    }

    public static DamageApplyResult ApplyDamageToUnit(BattleCombatant target, int amount)
    {
        int blocked = Math.Min(target.Shield, amount);
        target.Shield -= blocked;
        int remaining = amount - blocked;
        int hpBefore = target.Hp;
        target.Hp = Math.Max(0, target.Hp - remaining);
        return new DamageApplyResult(blocked, hpBefore - target.Hp, hpBefore > 0 && target.Hp == 0);
    }
}
