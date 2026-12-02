#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public enum AiTier
{
    Easy,
    Normal,
    Hard,
}

public static class BattleAi
{
    private readonly record struct LegalMove(CardInstance CardInst, CardDef Card, BattleCombatant Target);

    private static List<LegalMove> CollectLegalMoves(BattleState state, string side, ContentRegistry registry)
    {
        TeamState team = BattleQueries.GetTeam(state, side);
        var moves = new List<LegalMove>();
        foreach (CardInstance inst in team.Hand)
        {
            if (!registry.CardsById.TryGetValue(inst.CardId, out CardDef? card)) continue;
            BattleCombatant? owner = BattleQueries.FindCombatant(state, inst.OwnerUid);
            if (owner == null || owner.Hp <= 0 || team.Energy < card.Cost) continue;
            foreach (BattleCombatant target in BattleQueries.GetValidTargets(state, side, inst, registry))
                moves.Add(new LegalMove(inst, card, target));
        }
        return moves;
    }

    private static BattleState ChooseEasy(BattleState state, string side, ContentRegistry registry, RngStream rng)
    {
        BattleState current = state;
        for (int step = 0; step < 12; step++)
        {
            List<LegalMove> moves = CollectLegalMoves(current, side, registry);
            if (moves.Count == 0) break;
            LegalMove pick = rng.Pick(moves);
            current = BattleEngine.QueueCard(current, side, pick.CardInst.InstanceId, pick.Target.Uid, registry);
        }
        return current;
    }

    private static double ScoreDamageTargets(
        BattleCombatant actor, IReadOnlyList<BattleCombatant> targets, double val, CardDef card,
        TeamState team, double comboMult, ContentRegistry registry)
    {
        double spread = targets.Count > 1 ? 0.8 : 1.0;
        double total = 0;
        foreach (BattleCombatant foe in targets)
        {
            int dmg = BattleDamage.ComputeDamagePreview(
                actor, foe, val, card.ClassId, team, comboMult, registry).FinalDamage;
            double focusBonus = (1.0 - (double)foe.Hp / foe.MaxHp) * 32.0;
            double killBonus = dmg >= foe.Hp + foe.Shield ? 95.0 : 0.0;
            total += dmg * spread + focusBonus + killBonus;
        }
        return total;
    }

    private static double ScoreMove(BattleState state, string side, LegalMove move, ContentRegistry registry)
    {
        TeamState team = BattleQueries.GetTeam(state, side);
        BattleCombatant? actor = BattleQueries.FindCombatant(state, move.CardInst.OwnerUid);
        if (actor == null) return -1;

        var ownerCards = new List<CardDef>();
        foreach (QueuedAction q in team.Queued)
        {
            if (q.CardInstance.OwnerUid == actor.Uid && registry.CardsById.TryGetValue(q.CardInstance.CardId, out CardDef? qc))
                ownerCards.Add(qc);
        }
        ownerCards.Add(move.Card);
        double comboMult = BattleDamage.ComputeComboMultiplier(ownerCards);
        List<BattleCombatant> allTargets = BattleQueries.GetValidTargets(state, side, move.CardInst, registry);
        List<BattleCombatant> living = BattleQueries.GetLivingCombatants(team);
        BattleCombatant? frontAlly = living.Count > 0 ? living[0] : null;
        bool isAoe = move.Card.Target == "all-enemies" || move.Card.Target == "all-allies";
        IReadOnlyList<BattleCombatant> applied = isAoe ? allTargets : new[] { move.Target };

        double score = 0;
        foreach (EffectDef eff in move.Card.Effects)
        {
            if (eff.Kind == "damage") score += ScoreDamageTargets(actor, applied, eff.Value, move.Card, team, comboMult, registry);
            else if (eff.Kind == "shield")
            {
                foreach (BattleCombatant a in applied)
                {
                    bool front = frontAlly?.Uid == a.Uid;
                    double urg = ((double)a.Hp / a.MaxHp < 0.55 || front) ? 1.15 : 0.45;
                    score += eff.Value * urg;
                }
            }
            else if (eff.Kind == "heal")
            {
                foreach (BattleCombatant a in applied) score += Math.Min(a.MaxHp - a.Hp, eff.Value) * 1.2;
            }
            else if (eff.Kind == "status") score += 18.0 * (eff.Chance ?? 1.0);
            else if (eff.Kind == "draw") score += 14.0 * eff.Value;
            else if (eff.Kind == "cleanse")
            {
                int debuffs = move.Target.Statuses.FindAll(s =>
                    registry.StatusesById.TryGetValue(s.Id, out StatusDef? d) && d.Kind == "debuff").Count;
                score += debuffs * 16.0;
            }
        }
        return score / Math.Max(0.5, move.Card.Cost);
    }

    private static BattleState ChooseNormal(BattleState state, string side, ContentRegistry registry)
    {
        BattleState current = state;
        for (int step = 0; step < 12; step++)
        {
            List<LegalMove> moves = CollectLegalMoves(current, side, registry);
            if (moves.Count == 0) break;
            LegalMove? best = null;
            double bestScore = double.NegativeInfinity;
            foreach (LegalMove m in moves)
            {
                double s = ScoreMove(current, side, m, registry);
                if (s > bestScore) { bestScore = s; best = m; }
            }
            if (best == null || bestScore <= 0) break;
            current = BattleEngine.QueueCard(current, side, best.Value.CardInst.InstanceId, best.Value.Target.Uid, registry);
        }
        return current;
    }

    private static double EvaluateBoard(BattleState state, string side)
    {
        TeamState own = BattleQueries.GetTeam(state, side);
        TeamState foe = BattleQueries.GetTeam(state, BattleQueries.GetOpponentSide(side));
        if (state.Winner == side) return 10000;
        if (state.Winner != null) return -10000;

        var ownLiving = BattleQueries.GetLivingCombatants(own);
        var foeLiving = BattleQueries.GetLivingCombatants(foe);
        double ownHp = 0; foreach (var u in ownLiving) ownHp += (double)u.Hp / u.MaxHp;
        double foeHp = 0; foreach (var u in foeLiving) foeHp += (double)u.Hp / u.MaxHp;
        double ownPow = 0; foreach (var u in ownLiving) ownPow += BattleDamage.GetEffectivePower(u, own);
        return (ownLiving.Count - foeLiving.Count) * 120.0 + (ownHp - foeHp) * 100.0 + ownPow * 0.1;
    }

    private static BattleState ChooseHard(BattleState state, string side, ContentRegistry registry, RngStream rng)
    {
        BattleState greedy = ChooseNormal(state, side, registry);
        List<LegalMove> moves = CollectLegalMoves(state, side, registry);
        if (moves.Count == 0) return greedy;

        var scored = new List<(LegalMove Move, double Score)>(moves.Count);
        foreach (var m in moves) scored.Add((m, ScoreMove(state, side, m, registry)));
        scored.Sort((a, b) => b.Score.CompareTo(a.Score));

        var candidates = new List<BattleState> { greedy };
        for (int i = 0; i < Math.Min(3, scored.Count); i++)
        {
            var entry = scored[i].Move;
            BattleState seeded = BattleEngine.QueueCard(state, side, entry.CardInst.InstanceId, entry.Target.Uid, registry);
            candidates.Add(ChooseNormal(seeded, side, registry));
        }

        BattleState bestPlan = greedy;
        double bestVal = double.NegativeInfinity;
        string foeSide = BattleQueries.GetOpponentSide(side);
        foreach (BattleState cand in candidates)
        {
            BattleState withFoe = ChooseNormal(cand, foeSide, registry);
            BattleState resolved = BattleEngine.ResolveRound(withFoe, registry);
            double val = EvaluateBoard(resolved, side) + rng.Next() * 0.001;
            if (val > bestVal) { bestVal = val; bestPlan = cand; }
        }
        return bestPlan;
    }

    public static BattleState ApplyAiTurn(
        BattleState state, string side, AiTier tier, ContentRegistry registry, RngStream rng) =>
        tier switch
        {
            AiTier.Easy => ChooseEasy(state, side, registry, rng),
            AiTier.Hard => ChooseHard(state, side, registry, rng),
            _ => ChooseNormal(state, side, registry),
        };

    public static BattleState RunAutoBattle(
        IReadOnlyList<CreatureInstance> playerCreatures,
        IReadOnlyList<CreatureInstance> enemyCreatures,
        ContentRegistry registry,
        string seed,
        AiTier playerAi = AiTier.Normal,
        AiTier enemyAi = AiTier.Normal)
    {
        BattleState state = BattleEngine.CreateBattleState(playerCreatures, enemyCreatures, registry, seed);
        while (state.Phase == "planning")
        {
            RngStream rng = RngStream.Deserialize(state.RngState);
            state = ApplyAiTurn(state, "player", playerAi, registry, rng);
            state = ApplyAiTurn(state, "enemy", enemyAi, registry, rng);
            state.RngState = rng.Serialize();
            state = BattleEngine.ResolveRound(state, registry);
        }
        return state;
    }
}
