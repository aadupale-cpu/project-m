#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public static class BattleStatus
{
    public static void ApplyStatus(
        BattleCombatant unit, string statusId, int duration, double? potency, ContentRegistry registry)
    {
        if (unit.Hp <= 0 || duration <= 0) return;
        if (!registry.StatusesById.TryGetValue(statusId, out StatusDef? def)) return;
        double effPotency = potency ?? def.DefaultPotency;
        StatusInstance? existing = unit.Statuses.Find(s => s.Id == statusId);

        if (statusId == "guard")
        {
            unit.Shield += (int)Math.Round(effPotency, MidpointRounding.AwayFromZero);
        }

        if (existing == null)
        {
            unit.Statuses.Add(new StatusInstance { Id = statusId, Duration = duration, Potency = effPotency });
            return;
        }

        if (def.Stacking == "add")
        {
            existing.Duration = Math.Max(existing.Duration, duration);
            existing.Potency += effPotency;
        }
        else if (def.Stacking == "max")
        {
            existing.Duration = Math.Max(existing.Duration, duration);
            existing.Potency = Math.Max(existing.Potency, effPotency);
        }
        else
        {
            existing.Duration = Math.Max(existing.Duration, duration);
            existing.Potency = effPotency;
        }
    }

    public static bool ConsumeStun(BattleCombatant unit)
    {
        int idx = unit.Statuses.FindIndex(s => s.Id == "stun");
        if (idx == -1) return false;
        unit.Statuses.RemoveAt(idx);
        return true;
    }

    public static int CleanseDebuffs(BattleCombatant unit, ContentRegistry registry)
    {
        int before = unit.Statuses.Count;
        unit.Statuses.RemoveAll(s => registry.StatusesById.TryGetValue(s.Id, out StatusDef? d) && d.Kind == "debuff");
        return before - unit.Statuses.Count;
    }

    public static List<BattleCombatant> TickRoundStatuses(BattleState state, string side)
    {
        TeamState team = BattleQueries.GetTeam(state, side);
        var defeated = new List<BattleCombatant>();

        foreach (BattleCombatant unit in team.Combatants)
        {
            if (unit.Hp <= 0) continue;
            unit.Shield = 0;

            foreach (StatusInstance st in unit.Statuses)
            {
                if (st.Id == "wound")
                {
                    DamageApplyResult res = BattleDamage.ApplyDamageToUnit(unit, (int)Math.Round(st.Potency));
                    state.Log.Add(new BattleLogEntry(
                        state.Round, "damage", ActorUid: unit.Uid, TargetUid: unit.Uid,
                        Amount: res.HpDamage, Blocked: res.ShieldBlocked, Crit: false));
                    if (res.Defeated)
                    {
                        defeated.Add(unit);
                        break;
                    }
                }
                else if (st.Id == "regen")
                {
                    int healed = Math.Min(unit.MaxHp - unit.Hp, (int)Math.Round(st.Potency));
                    if (healed > 0)
                    {
                        unit.Hp += healed;
                        state.Log.Add(new BattleLogEntry(
                            state.Round, "heal", ActorUid: unit.Uid, TargetUid: unit.Uid, Amount: healed));
                    }
                }
            }

            for (int i = unit.Statuses.Count - 1; i >= 0; i--)
            {
                unit.Statuses[i].Duration -= 1;
                if (unit.Statuses[i].Duration <= 0) unit.Statuses.RemoveAt(i);
            }
        }
        return defeated;
    }

    public static void TriggerPassives(
        BattleState state, string trigger, string side, BattleCombatant actor,
        BattleCombatant? opponent, ContentRegistry registry, RngStream rng)
    {
        if (actor.Hp <= 0 && trigger != "onKill") return;
        foreach (string passiveId in actor.PassiveIds)
        {
            if (!registry.PassivesById.TryGetValue(passiveId, out PassiveDef? passive) || passive.Trigger != trigger)
                continue;
            state.Log.Add(new BattleLogEntry(state.Round, "passive", ActorUid: actor.Uid, PassiveId: passiveId));
            foreach (EffectDef eff in passive.Effects)
                ApplyPassiveEffect(state, side, actor, opponent, eff, registry, rng);
        }
    }

    private static void ApplyPassiveEffect(
        BattleState state, string side, BattleCombatant actor, BattleCombatant? opponent,
        EffectDef eff, ContentRegistry registry, RngStream rng)
    {
        TeamState team = BattleQueries.GetTeam(state, side);
        if (eff.Kind == "shield")
        {
            int val = (int)Math.Round(eff.Value);
            actor.Shield += val;
            state.Log.Add(new BattleLogEntry(state.Round, "shield", ActorUid: actor.Uid, TargetUid: actor.Uid, Amount: val));
        }
        else if (eff.Kind == "heal")
        {
            int healed = Math.Min(actor.MaxHp - actor.Hp, (int)Math.Round(eff.Value));
            if (healed > 0)
            {
                actor.Hp += healed;
                state.Log.Add(new BattleLogEntry(state.Round, "heal", ActorUid: actor.Uid, TargetUid: actor.Uid, Amount: healed));
            }
        }
        else if (eff.Kind == "energy")
        {
            team.Energy = Math.Min(BattleConstants.MaxEnergy, team.Energy + (int)Math.Round(eff.Value));
        }
        else if (eff.Kind == "draw")
        {
            BattleQueries.DrawCards(team, (int)Math.Round(eff.Value), rng);
        }
        else if (eff.Kind == "cleanse")
        {
            CleanseDebuffs(actor, registry);
        }
        else if (eff.Kind == "status" && eff.Status != null)
        {
            if (eff.Chance.HasValue && !rng.Chance(eff.Chance.Value)) return;
            bool isDebuff = registry.StatusesById.TryGetValue(eff.Status, out StatusDef? sd) && sd.Kind == "debuff";
            BattleCombatant? recipient = isDebuff ? opponent : actor;
            if (recipient == null || recipient.Hp <= 0) return;
            ApplyStatus(recipient, eff.Status, eff.Duration, eff.Potency, registry);
            state.Log.Add(new BattleLogEntry(
                state.Round, "status", TargetUid: recipient.Uid, StatusId: eff.Status, Duration: eff.Duration));
        }
    }
}
