#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ProjectMenagerie.Core;

namespace ProjectMenagerie.Tests;

internal static class Program
{
    private static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException($"ASSERTION FAILED: {msg}");
    }

    private static void TestRngDeterminism()
    {
        RngStream a = RngStream.Create("godot-seed-1");
        RngStream b = RngStream.Create("godot-seed-1");
        for (int i = 0; i < 20; i++)
        {
            Assert(Math.Abs(a.Next() - b.Next()) < 1e-12, "PRNG sequence mismatch");
        }
        string snap = a.Serialize();
        RngStream restored = RngStream.Deserialize(snap);
        Assert(Math.Abs(a.Next() - restored.Next()) < 1e-12, "PRNG deserialize mismatch");
        Console.WriteLine("[OK] PRNG determinism & serialization");
    }

    private static void TestDataAndGenomes(ContentRegistry reg)
    {
        Assert(reg.Meta.CanonVersion == 4, $"Expected canonVersion 4, got {reg.Meta.CanonVersion}");
        Assert(reg.FramesById.Count == 6, "Expected 6 frames");
        Assert(reg.PartsById.Count == 36, "Expected 36 parts");
        Assert(reg.CardsById.Count == 24, "Expected 24 cards");
        Assert(reg.PassivesById.Count == 12, "Expected 12 passives");

        CreatureInstance tide = GenomeModel.CreateCreatureFromFrame("u1", "frame_tide", reg);
        Assert(GenomeModel.ValidateGenome(tide.Genome, reg).Count == 0, "Invalid starter genome");
        Stats stats = GenomeModel.ComputeCreatureStats(tide, reg);
        Assert(Math.Abs(stats.Hp - 165) < 0.01, $"Expected Tide HP 165, got {stats.Hp}");
        Assert(Math.Abs(stats.Speed - 37) < 0.01, $"Expected Tide SPD 37, got {stats.Speed}");
        Console.WriteLine("[OK] ContentRegistry & GenomeModel");
    }

    private static void TestBattleDeterminismAndSave(ContentRegistry reg)
    {
        var p = new[]
        {
            GenomeModel.CreateCreatureFromFrame("p1", "frame_tide", reg),
            GenomeModel.CreateCreatureFromFrame("p2", "frame_ember", reg),
            GenomeModel.CreateCreatureFromFrame("p3", "frame_stone", reg),
        };
        var e = new[]
        {
            GenomeModel.CreateCreatureFromFrame("e1", "frame_bloom", reg),
            GenomeModel.CreateCreatureFromFrame("e2", "frame_gale", reg),
            GenomeModel.CreateCreatureFromFrame("e3", "frame_umbra", reg),
        };
        BattleState a = BattleAi.RunAutoBattle(p, e, reg, "det-seed-77", AiTier.Normal, AiTier.Normal);
        BattleState b = BattleAi.RunAutoBattle(p, e, reg, "det-seed-77", AiTier.Normal, AiTier.Normal);
        Assert(a.Winner == b.Winner && a.Round == b.Round && a.Log.Count == b.Log.Count, "Battle replay diverged");

        SaveFile save = SaveSystem.CreateEmptySave(1796195000);
        save.Counters["wins"] = 3;
        string json = SaveSystem.SerializeEnvelope(save);
        SaveFile? parsed = SaveSystem.ParseEnvelope(json);
        Assert(parsed != null && parsed.Counters["wins"] == 3, "Save roundtrip failed");
        Assert(SaveSystem.ParseEnvelope(json.Replace("\"wins\": 3", "\"wins\": 99")) == null, "Tampered save accepted");
        Console.WriteLine($"[OK] Battle determinism ({a.Round} rounds, winner={a.Winner}) & Save checksum");
    }

    private static CreatureInstance[] BuildRandomTeam(
        string prefix, FrameDef[] frames, Dictionary<string, List<PartDef>> partsBySlot, RngStream rng)
    {
        var team = new CreatureInstance[3];
        for (int i = 0; i < 3; i++)
        {
            FrameDef frame = rng.Pick(frames);
            var parts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string slot in GenomeModel.AllSlots)
                parts[slot] = rng.Pick(partsBySlot[slot]).Id;
            team[i] = new CreatureInstance
            {
                Uid = $"{prefix}_{i}",
                Genome = new Genome { FrameId = frame.Id, Parts = parts, Palette = "#7dcfa6" },
                Level = 1,
                Stars = 1,
                AcquiredFrom = "sim",
            };
        }
        return team;
    }

    private static void TestBalanceSim(ContentRegistry reg)
    {
        const int battles = 10000;
        FrameDef[] frames = reg.FramesById.Values.ToArray();
        var partsBySlot = GenomeModel.AllSlots.ToDictionary(
            s => s,
            s => reg.PartsById.Values.Where(p => p.Slot == s).ToList());
        var classWins = reg.ClassesById.Keys.ToDictionary(k => k, _ => 0);
        var classGames = reg.ClassesById.Keys.ToDictionary(k => k, _ => 0);
        var rounds = new List<int>(battles);
        RngStream simRng = RngStream.Create("sim-battle-master-v1");

        Stopwatch sw = Stopwatch.StartNew();
        for (int b = 0; b < battles; b++)
        {
            var p = BuildRandomTeam("p", frames, partsBySlot, simRng);
            var e = BuildRandomTeam("e", frames, partsBySlot, simRng);

            BattleState res = BattleAi.RunAutoBattle(p, e, reg, $"battle:{b}", AiTier.Normal, AiTier.Normal);
            rounds.Add(res.Round);

            var pCnt = new Dictionary<string, int>();
            var eCnt = new Dictionary<string, int>();
            foreach (var u in res.Player.Combatants) pCnt[u.ClassId] = pCnt.GetValueOrDefault(u.ClassId, 0) + 1;
            foreach (var u in res.Enemy.Combatants) eCnt[u.ClassId] = eCnt.GetValueOrDefault(u.ClassId, 0) + 1;

            foreach (string cid in reg.ClassesById.Keys)
            {
                int pn = pCnt.GetValueOrDefault(cid, 0);
                int en = eCnt.GetValueOrDefault(cid, 0);
                if (pn == en) continue;
                classGames[cid]++;
                if ((pn > en && res.Winner == "player") || (en > pn && res.Winner == "enemy"))
                    classWins[cid]++;
            }
        }
        sw.Stop();
        rounds.Sort();
        int median = rounds[rounds.Count / 2];
        Console.WriteLine($"[OK] C# sim:battle ({battles} battles in {sw.Elapsed.TotalSeconds:F2}s, median={median} rounds):");
        foreach (string cid in reg.ClassesById.Keys)
        {
            double pct = 100.0 * classWins[cid] / Math.Max(1, classGames[cid]);
            Console.WriteLine($"  class {cid,-6} {pct:F2}% ({classWins[cid]}/{classGames[cid]})");
            Assert(pct >= 45.0 && pct <= 55.0, $"Class {cid} win rate {pct:F2}% out of 45..55% bounds");
        }
    }

    public static int Main(string[] args)
    {
        string dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Data"));
        if (!Directory.Exists(dataDir))
        {
            dataDir = Path.GetFullPath(Path.Combine("godot", "Data"));
        }
        ContentRegistry reg = ContentRegistry.LoadFromDirectory(dataDir);
        TestRngDeterminism();
        TestDataAndGenomes(reg);
        TestBattleDeterminismAndSave(reg);
        TestBalanceSim(reg);
        return 0;
    }
}
