#nullable enable
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Core;

public static class BattleConstants
{
    public const int StartingEnergy = 3;
    public const int EnergyPerRound = 2;
    public const int MaxEnergy = 10;
    public const int MaxHandSize = 6;
    public const double ComboStep = 0.1;
    public const double ComboCap = 0.3;
    public const double CritMult = 1.5;
    public const double CritCap = 0.4;
    public const double CritDivisor = 200.0;
    public const int ResolvePerDefeat = 50;
    public const int ResolveMax = 100;
    public const double LastStandPowerBonus = 0.25;
    public const int LastStandEnergyBonus = 1;
    public const int LastStandDuration = 2;
    public const double LowHpThreshold = 0.35;
    public const int MaxRounds = 30;
}

public sealed class StatusInstance
{
    public string Id { get; set; } = "";
    public int Duration { get; set; }
    public double Potency { get; set; }
    public StatusInstance Clone() => new() { Id = Id, Duration = Duration, Potency = Potency };
}

public sealed class BattleCombatant
{
    public string Uid { get; set; } = "";
    public string FrameId { get; set; } = "";
    public string Name { get; set; } = "";
    public string ClassId { get; set; } = "";
    public string Side { get; set; } = "player";
    public int Position { get; set; }
    public int MaxHp { get; set; }
    public int Hp { get; set; }
    public int Shield { get; set; }
    public Stats Stats { get; set; } = new();
    public List<string> CardIds { get; set; } = new();
    public List<string> PassiveIds { get; set; } = new();
    public List<StatusInstance> Statuses { get; set; } = new();
    public bool LowHpTriggered { get; set; }

    public BattleCombatant Clone() => new()
    {
        Uid = Uid,
        FrameId = FrameId,
        Name = Name,
        ClassId = ClassId,
        Side = Side,
        Position = Position,
        MaxHp = MaxHp,
        Hp = Hp,
        Shield = Shield,
        Stats = Stats.Clone(),
        CardIds = new List<string>(CardIds),
        PassiveIds = new List<string>(PassiveIds),
        Statuses = Statuses.ConvertAll(s => s.Clone()),
        LowHpTriggered = LowHpTriggered,
    };
}

public sealed record CardInstance(string InstanceId, string CardId, string OwnerUid);

public sealed record QueuedAction(string Side, CardInstance CardInstance, string TargetUid);

public sealed class TeamState
{
    public string Side { get; set; } = "player";
    public int Energy { get; set; }
    public int ResolveGauge { get; set; }
    public bool LastStandUsed { get; set; }
    public int LastStandRounds { get; set; }
    public List<BattleCombatant> Combatants { get; set; } = new();
    public List<CardInstance> DrawPile { get; set; } = new();
    public List<CardInstance> Hand { get; set; } = new();
    public List<CardInstance> DiscardPile { get; set; } = new();
    public List<QueuedAction> Queued { get; set; } = new();

    public TeamState Clone() => new()
    {
        Side = Side,
        Energy = Energy,
        ResolveGauge = ResolveGauge,
        LastStandUsed = LastStandUsed,
        LastStandRounds = LastStandRounds,
        Combatants = Combatants.ConvertAll(u => u.Clone()),
        DrawPile = new List<CardInstance>(DrawPile),
        Hand = new List<CardInstance>(Hand),
        DiscardPile = new List<CardInstance>(DiscardPile),
        Queued = new List<QueuedAction>(Queued),
    };
}

public sealed record BattleLogEntry(
    int Round,
    string Kind,
    string? Side = null,
    string? ActorUid = null,
    string? TargetUid = null,
    string? CardId = null,
    string? StatusId = null,
    string? PassiveId = null,
    int Amount = 0,
    int Blocked = 0,
    int Duration = 0,
    bool Crit = false,
    string? Winner = null);

public sealed class BattleState
{
    public int Round { get; set; } = 1;
    public string Phase { get; set; } = "planning";
    public string? Winner { get; set; }
    public string RngState { get; set; } = "";
    public TeamState Player { get; set; } = new();
    public TeamState Enemy { get; set; } = new();
    public List<BattleLogEntry> Log { get; set; } = new();

    public BattleState Clone() => new()
    {
        Round = Round,
        Phase = Phase,
        Winner = Winner,
        RngState = RngState,
        Player = Player.Clone(),
        Enemy = Enemy.Clone(),
        Log = new List<BattleLogEntry>(Log),
    };
}

public static class BattleQueries
{
    public static string GetOpponentSide(string side) => side == "player" ? "enemy" : "player";
    public static TeamState GetTeam(BattleState state, string side) => side == "player" ? state.Player : state.Enemy;

    public static List<BattleCombatant> GetLivingCombatants(TeamState team)
    {
        var list = new List<BattleCombatant>(team.Combatants.Count);
        foreach (BattleCombatant u in team.Combatants)
            if (u.Hp > 0) list.Add(u);
        return list;
    }

    public static BattleCombatant? GetFrontCombatant(TeamState team)
    {
        foreach (BattleCombatant u in team.Combatants)
            if (u.Hp > 0) return u;
        return null;
    }

    public static BattleCombatant? FindCombatant(BattleState state, string uid)
    {
        foreach (BattleCombatant u in state.Player.Combatants)
            if (u.Uid == uid) return u;
        foreach (BattleCombatant u in state.Enemy.Combatants)
            if (u.Uid == uid) return u;
        return null;
    }

    public static List<BattleCombatant> GetValidTargets(
        BattleState state, string side, CardInstance cardInst, ContentRegistry registry)
    {
        if (!registry.CardsById.TryGetValue(cardInst.CardId, out CardDef? card))
            return new List<BattleCombatant>();

        TeamState ownTeam = GetTeam(state, side);
        TeamState foeTeam = GetTeam(state, GetOpponentSide(side));
        List<BattleCombatant> allies = GetLivingCombatants(ownTeam);
        List<BattleCombatant> foes = GetLivingCombatants(foeTeam);

        if (card.Target == "self")
        {
            BattleCombatant? owner = allies.Find(u => u.Uid == cardInst.OwnerUid);
            return owner != null ? new List<BattleCombatant> { owner } : new List<BattleCombatant>();
        }
        if (card.Target == "ally" || card.Target == "all-allies") return allies;
        if (card.Target == "lowest-hp-ally")
        {
            if (allies.Count == 0) return allies;
            allies.Sort((a, b) => ((double)a.Hp / a.MaxHp).CompareTo((double)b.Hp / b.MaxHp));
            return new List<BattleCombatant> { allies[0] };
        }
        if (card.Target == "all-enemies") return foes;
        if (card.Reach == "melee")
        {
            BattleCombatant? front = GetFrontCombatant(foeTeam);
            return front != null ? new List<BattleCombatant> { front } : new List<BattleCombatant>();
        }
        return foes;
    }

    public static int DrawCards(TeamState team, int count, RngStream rng)
    {
        int drawn = 0;
        while (drawn < count && team.Hand.Count < BattleConstants.MaxHandSize)
        {
            if (team.DrawPile.Count == 0)
            {
                if (team.DiscardPile.Count == 0) break;
                team.DrawPile = rng.Shuffle(team.DiscardPile);
                team.DiscardPile.Clear();
            }
            CardInstance nextCard = team.DrawPile[0];
            team.DrawPile.RemoveAt(0);
            team.Hand.Add(nextCard);
            drawn++;
        }
        return drawn;
    }
}
