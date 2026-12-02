#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public static class BattleEngine
{
    private static TeamState BuildTeamState(
        IReadOnlyList<CreatureInstance> creatures, string side, ContentRegistry registry, RngStream rng)
    {
        var combatants = new List<BattleCombatant>(creatures.Count);
        var deck = new List<CardInstance>();

        for (int i = 0; i < creatures.Count; i++)
        {
            CreatureInstance c = creatures[i];
            FrameDef? frame = registry.FramesById.GetValueOrDefault(c.Genome.FrameId);
            Stats stats = GenomeModel.ComputeCreatureStats(c, registry);
            List<CardDef> cards = GenomeModel.GetCreatureCards(c, registry);
            List<PassiveDef> passives = GenomeModel.GetCreaturePassives(c, registry);

            combatants.Add(new BattleCombatant
            {
                Uid = c.Uid,
                FrameId = c.Genome.FrameId,
                Name = c.Nickname ?? frame?.Name ?? c.Genome.FrameId,
                ClassId = frame?.ClassId ?? "tide",
                Side = side,
                Position = i,
                MaxHp = (int)stats.Hp,
                Hp = (int)stats.Hp,
                Shield = 0,
                Stats = stats,
                CardIds = cards.ConvertAll(card => card.Id),
                PassiveIds = passives.ConvertAll(p => p.Id),
            });

            for (int slotIdx = 0; slotIdx < cards.Count; slotIdx++)
            {
                deck.Add(new CardInstance($"{side}:{c.Uid}:{slotIdx}:{cards[slotIdx].Id}", cards[slotIdx].Id, c.Uid));
            }
        }

        return new TeamState
        {
            Side = side,
            Energy = BattleConstants.StartingEnergy,
            Combatants = combatants,
            DrawPile = rng.Shuffle(deck),
        };
    }

    public static BattleState CreateBattleState(
        IReadOnlyList<CreatureInstance> playerCreatures,
        IReadOnlyList<CreatureInstance> enemyCreatures,
        ContentRegistry registry,
        string seed)
    {
        if (playerCreatures.Count == 0 || enemyCreatures.Count == 0)
            throw new ArgumentException("Both teams require at least one creature.");

        RngStream rng = RngStream.Create(seed);
        var state = new BattleState
        {
            Round = 1,
            Phase = "planning",
            Player = BuildTeamState(playerCreatures, "player", registry, rng),
            Enemy = BuildTeamState(enemyCreatures, "enemy", registry, rng),
        };

        BattleQueries.DrawCards(state.Player, BattleConstants.MaxHandSize, rng);
        BattleQueries.DrawCards(state.Enemy, BattleConstants.MaxHandSize, rng);

        BattleCombatant? eFront = BattleQueries.GetFrontCombatant(state.Enemy);
        BattleCombatant? pFront = BattleQueries.GetFrontCombatant(state.Player);
        foreach (BattleCombatant u in state.Player.Combatants)
        {
            BattleStatus.TriggerPassives(state, "battleStart", "player", u, eFront, registry, rng);
            BattleStatus.TriggerPassives(state, "roundStart", "player", u, eFront, registry, rng);
        }
        foreach (BattleCombatant u in state.Enemy.Combatants)
        {
            BattleStatus.TriggerPassives(state, "battleStart", "enemy", u, pFront, registry, rng);
            BattleStatus.TriggerPassives(state, "roundStart", "enemy", u, pFront, registry, rng);
        }

        state.Log.Add(new BattleLogEntry(1, "roundStart", Side: "player", Amount: state.Player.Energy));
        state.Log.Add(new BattleLogEntry(1, "roundStart", Side: "enemy", Amount: state.Enemy.Energy));
        state.RngState = rng.Serialize();
        return state;
    }

    public static BattleState QueueCard(
        BattleState state, string side, string cardInstanceId, string targetUid, ContentRegistry registry)
    {
        if (state.Phase != "planning") return state;
        BattleState next = state.Clone();
        TeamState team = BattleQueries.GetTeam(next, side);
        int handIdx = team.Hand.FindIndex(c => c.InstanceId == cardInstanceId);
        if (handIdx == -1) return state;

        CardInstance cardInst = team.Hand[handIdx];
        if (!registry.CardsById.TryGetValue(cardInst.CardId, out CardDef? card)) return state;
        BattleCombatant? owner = BattleQueries.FindCombatant(next, cardInst.OwnerUid);
        if (owner == null || owner.Hp <= 0 || team.Energy < card.Cost) return state;

        List<BattleCombatant> validTargets = BattleQueries.GetValidTargets(next, side, cardInst, registry);
        if (!validTargets.Exists(t => t.Uid == targetUid)) return state;

        team.Energy -= card.Cost;
        team.Hand.RemoveAt(handIdx);
        team.Queued.Add(new QueuedAction(side, cardInst, targetUid));
        return next;
    }

    public static BattleState UndoLastQueued(BattleState state, string side, ContentRegistry registry)
    {
        if (state.Phase != "planning") return state;
        TeamState team = BattleQueries.GetTeam(state, side);
        if (team.Queued.Count == 0) return state;

        BattleState next = state.Clone();
        TeamState nextTeam = BattleQueries.GetTeam(next, side);
        int lastIdx = nextTeam.Queued.Count - 1;
        QueuedAction popped = nextTeam.Queued[lastIdx];
        nextTeam.Queued.RemoveAt(lastIdx);

        if (registry.CardsById.TryGetValue(popped.CardInstance.CardId, out CardDef? card))
            nextTeam.Energy = Math.Min(BattleConstants.MaxEnergy, nextTeam.Energy + card.Cost);
        nextTeam.Hand.Add(popped.CardInstance);
        return next;
    }

    public static BattleState ResolveRound(BattleState state, ContentRegistry registry)
    {
        if (state.Phase != "planning") return state;
        BattleState next = state.Clone();
        RngStream rng = RngStream.Deserialize(next.RngState);

        var allActions = new List<QueuedAction>(next.Player.Queued.Count + next.Enemy.Queued.Count);
        allActions.AddRange(next.Player.Queued);
        allActions.AddRange(next.Enemy.Queued);

        Dictionary<string, double> comboMap = BuildComboMap(allActions, registry);
        var sortable = new List<(QueuedAction Action, int Speed, double Focus, double Tie)>(allActions.Count);
        foreach (QueuedAction act in allActions)
        {
            BattleCombatant? actor = BattleQueries.FindCombatant(next, act.CardInstance.OwnerUid);
            sortable.Add((
                act,
                actor != null ? BattleDamage.GetEffectiveSpeed(actor) : 0,
                actor != null ? actor.Stats.Focus : 0,
                rng.Next()));
        }
        sortable.Sort((a, b) =>
        {
            int c = b.Speed.CompareTo(a.Speed);
            if (c != 0) return c;
            c = b.Focus.CompareTo(a.Focus);
            return c != 0 ? c : b.Tie.CompareTo(a.Tie);
        });

        foreach (var item in sortable)
        {
            ExecuteAction(next, item.Action, comboMap, registry, rng);
            if (CheckWinner(next) != null) break;
        }

        foreach (string side in new[] { "player", "enemy" })
        {
            foreach (BattleCombatant unit in BattleStatus.TickRoundStatuses(next, side))
                HandleDefeat(next, unit, null, registry, rng);
        }

        string? winner = CheckWinner(next);
        if (winner != null)
        {
            next.Phase = "ended";
            next.Winner = winner;
            next.Log.Add(new BattleLogEntry(next.Round, "victory", Winner: winner));
            next.RngState = rng.Serialize();
            return next;
        }

        next.Round += 1;
        DiscardAndAdvanceTeam(next, next.Player, registry, rng);
        DiscardAndAdvanceTeam(next, next.Enemy, registry, rng);
        next.RngState = rng.Serialize();
        return next;
    }

    private static Dictionary<string, double> BuildComboMap(IReadOnlyList<QueuedAction> actions, ContentRegistry registry)
    {
        var byOwner = new Dictionary<string, List<CardDef>>(StringComparer.Ordinal);
        foreach (QueuedAction a in actions)
        {
            if (!registry.CardsById.TryGetValue(a.CardInstance.CardId, out CardDef? card)) continue;
            if (!byOwner.TryGetValue(a.CardInstance.OwnerUid, out List<CardDef>? list))
            {
                list = new List<CardDef>();
                byOwner[a.CardInstance.OwnerUid] = list;
            }
            list.Add(card);
        }
        var res = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var kv in byOwner) res[kv.Key] = BattleDamage.ComputeComboMultiplier(kv.Value);
        return res;
    }

    private static string? CheckWinner(BattleState state)
    {
        int pAlive = BattleQueries.GetLivingCombatants(state.Player).Count;
        int eAlive = BattleQueries.GetLivingCombatants(state.Enemy).Count;
        if (eAlive == 0 && pAlive > 0) return "player";
        if (pAlive == 0 && eAlive > 0) return "enemy";
        if (pAlive == 0 && eAlive == 0) return "enemy";
        if (state.Round >= BattleConstants.MaxRounds)
        {
            int pHp = 0; foreach (var u in state.Player.Combatants) pHp += u.Hp;
            int eHp = 0; foreach (var u in state.Enemy.Combatants) eHp += u.Hp;
            return pHp >= eHp ? "player" : "enemy";
        }
        return null;
    }

    private static void HandleDefeat(
        BattleState state, BattleCombatant defeatedUnit, BattleCombatant? killer,
        ContentRegistry registry, RngStream rng)
    {
        state.Log.Add(new BattleLogEntry(state.Round, "defeated", TargetUid: defeatedUnit.Uid));
        TeamState defeatedTeam = BattleQueries.GetTeam(state, defeatedUnit.Side);
        defeatedTeam.ResolveGauge = Math.Min(BattleConstants.ResolveMax, defeatedTeam.ResolveGauge + BattleConstants.ResolvePerDefeat);
        if (!defeatedTeam.LastStandUsed &&
            defeatedTeam.ResolveGauge >= BattleConstants.ResolveMax &&
            BattleQueries.GetLivingCombatants(defeatedTeam).Count > 0)
        {
            defeatedTeam.LastStandUsed = true;
            defeatedTeam.LastStandRounds = BattleConstants.LastStandDuration;
            state.Log.Add(new BattleLogEntry(state.Round, "lastStand", Side: defeatedUnit.Side));
        }
        if (killer != null)
            BattleStatus.TriggerPassives(state, "onKill", killer.Side, killer, defeatedUnit, registry, rng);
    }

    private static void ExecuteAction(
        BattleState state, QueuedAction action, Dictionary<string, double> comboByOwner,
        ContentRegistry registry, RngStream rng)
    {
        BattleCombatant? actor = BattleQueries.FindCombatant(state, action.CardInstance.OwnerUid);
        if (actor == null || actor.Hp <= 0 || !registry.CardsById.TryGetValue(action.CardInstance.CardId, out CardDef? card))
            return;

        if (BattleStatus.ConsumeStun(actor))
        {
            state.Log.Add(new BattleLogEntry(state.Round, "stunned", ActorUid: actor.Uid, CardId: card.Id));
            return;
        }

        List<BattleCombatant> valid = BattleQueries.GetValidTargets(state, action.Side, action.CardInstance, registry);
        if (valid.Count == 0) return;

        List<BattleCombatant> targets;
        if (card.Target == "all-enemies" || card.Target == "all-allies") targets = valid;
        else
        {
            BattleCombatant chosen = valid.Find(u => u.Uid == action.TargetUid) ?? valid[0];
            targets = new List<BattleCombatant> { chosen };
        }

        state.Log.Add(new BattleLogEntry(
            state.Round, "cardPlayed", Side: action.Side, ActorUid: actor.Uid,
            TargetUid: targets[0].Uid, CardId: card.Id));

        double comboMult = comboByOwner.GetValueOrDefault(actor.Uid, 1.0);
        TeamState actorTeam = BattleQueries.GetTeam(state, action.Side);

        foreach (EffectDef eff in card.Effects)
        {
            if (eff.Kind == "energy")
            {
                actorTeam.Energy = Math.Min(BattleConstants.MaxEnergy, actorTeam.Energy + (int)Math.Round(eff.Value));
                continue;
            }
            if (eff.Kind == "draw")
            {
                BattleQueries.DrawCards(actorTeam, (int)Math.Round(eff.Value), rng);
                continue;
            }
            foreach (BattleCombatant t in targets)
                if (t.Hp > 0) ApplyEffect(state, actor, t, card, eff, comboMult, registry, rng);
        }
    }

    private static void ApplyEffect(
        BattleState state, BattleCombatant actor, BattleCombatant target, CardDef card,
        EffectDef eff, double comboMult, ContentRegistry registry, RngStream rng)
    {
        if (eff.Kind == "damage")
        {
            TeamState actorTeam = BattleQueries.GetTeam(state, actor.Side);
            DamageRollResult dmg = BattleDamage.RollDamage(
                actor, target, eff.Value, card.ClassId, actorTeam, comboMult, registry, rng);
            DamageApplyResult hit = BattleDamage.ApplyDamageToUnit(target, dmg.Amount);
            state.Log.Add(new BattleLogEntry(
                state.Round, "damage", ActorUid: actor.Uid, TargetUid: target.Uid,
                Amount: hit.HpDamage, Blocked: hit.ShieldBlocked, Crit: dmg.Crit));
            BattleStatus.TriggerPassives(state, "onHit", actor.Side, actor, target, registry, rng);
            if (hit.Defeated)
            {
                HandleDefeat(state, target, actor, registry, rng);
                return;
            }
            BattleStatus.TriggerPassives(state, "onDamaged", target.Side, target, actor, registry, rng);
            if (!target.LowHpTriggered && (double)target.Hp / target.MaxHp <= BattleConstants.LowHpThreshold)
            {
                target.LowHpTriggered = true;
                BattleStatus.TriggerPassives(state, "lowHp", target.Side, target, actor, registry, rng);
            }
        }
        else if (eff.Kind == "shield")
        {
            int val = (int)Math.Round(eff.Value);
            target.Shield += val;
            state.Log.Add(new BattleLogEntry(state.Round, "shield", ActorUid: actor.Uid, TargetUid: target.Uid, Amount: val));
        }
        else if (eff.Kind == "heal")
        {
            int healed = Math.Min(target.MaxHp - target.Hp, (int)Math.Round(eff.Value));
            if (healed > 0)
            {
                target.Hp += healed;
                state.Log.Add(new BattleLogEntry(state.Round, "heal", ActorUid: actor.Uid, TargetUid: target.Uid, Amount: healed));
            }
        }
        else if (eff.Kind == "status" && eff.Status != null)
        {
            if (eff.Chance.HasValue && !rng.Chance(eff.Chance.Value)) return;
            BattleStatus.ApplyStatus(target, eff.Status, eff.Duration, eff.Potency, registry);
            state.Log.Add(new BattleLogEntry(
                state.Round, "status", TargetUid: target.Uid, StatusId: eff.Status, Duration: eff.Duration));
        }
        else if (eff.Kind == "cleanse")
        {
            BattleStatus.CleanseDebuffs(target, registry);
        }
    }

    private static void DiscardAndAdvanceTeam(BattleState state, TeamState team, ContentRegistry registry, RngStream rng)
    {
        foreach (QueuedAction q in team.Queued) team.DiscardPile.Add(q.CardInstance);
        team.Queued.Clear();

        var retained = new List<CardInstance>();
        foreach (CardInstance inst in team.Hand)
        {
            if (registry.CardsById.TryGetValue(inst.CardId, out CardDef? def) && def.Retain) retained.Add(inst);
            else team.DiscardPile.Add(inst);
        }
        team.Hand = retained;

        int bonusEnergy = team.LastStandRounds > 0 ? BattleConstants.LastStandEnergyBonus : 0;
        if (team.LastStandRounds > 0) team.LastStandRounds -= 1;
        team.Energy = Math.Min(BattleConstants.MaxEnergy, team.Energy + BattleConstants.EnergyPerRound + bonusEnergy);
        BattleQueries.DrawCards(team, BattleConstants.MaxHandSize - team.Hand.Count, rng);
        state.Log.Add(new BattleLogEntry(state.Round, "roundStart", Side: team.Side, Amount: team.Energy));

        BattleCombatant? foeFront = BattleQueries.GetFrontCombatant(BattleQueries.GetTeam(state, BattleQueries.GetOpponentSide(team.Side)));
        foreach (BattleCombatant unit in team.Combatants)
            BattleStatus.TriggerPassives(state, "roundStart", team.Side, unit, foeFront, registry, rng);
    }
}
