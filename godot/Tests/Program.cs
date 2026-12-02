#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
        Assert(reg.PartsById.Count == 36, "Expected 36 combat parts");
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

    private static void TestModularRigSpecs()
    {
        Assert(ClassCatalog.All.Count == 9, $"Expected 9 classes, got {ClassCatalog.All.Count}");
        foreach (ClassSpec cls in ClassCatalog.All)
        {
            Assert(cls.AdvantageMults.Count == 9, $"Expected 9 directional multipliers for {cls.ClassId}");
            Assert(Math.Abs(cls.AdvantageMults[cls.ClassId] - 1.10f) < 1e-5f, $"Same-class mult mismatch for {cls.ClassId}");
        }

        Assert(BodySocketCatalog.All.Count == 23, $"Expected 23 body socket configs, got {BodySocketCatalog.All.Count}");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (BodySocketSpec body in BodySocketCatalog.All)
        {
            Assert(ids.Add(body.BodyId), $"Duplicate body id {body.BodyId}");
            Assert(body.Sockets.Count == 6, $"Expected 6 sockets on {body.BodyId}");
            SocketPose3D back = body.Sockets[PartSlotKind.Back];
            SocketPose3D tail = body.Sockets[PartSlotKind.Tail];
            SocketPose3D eyes = body.Sockets[PartSlotKind.Eyes];
            SocketPose3D mouth = body.Sockets[PartSlotKind.Mouth];
            SocketPose3D horn = body.Sockets[PartSlotKind.Horn];
            SocketPose3D ears = body.Sockets[PartSlotKind.Ears];

            Assert(back.Pz < 0f && tail.Pz < 0f, $"Rear sockets must have negative Z depth on {body.BodyId}");
            Assert(eyes.Pz > 0f && mouth.Pz > eyes.Pz, $"Face sockets must separate forward on {body.BodyId}");
            Assert(horn.BasePriority > ears.BasePriority && eyes.BasePriority > horn.BasePriority, $"Invalid priority on {body.BodyId}");
        }
        Console.WriteLine("[OK] ClassCatalog (9 classes) & BodySocketCatalog (23 calibrated 3D socket configs)");
    }

    private static (int Width, int Height) ReadPngSize(byte[] bytes)
    {
        Assert(bytes.Length >= 24 && bytes[0] == 0x89 && bytes[1] == 0x50, "Invalid PNG header");
        int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        return (w, h);
    }

    private static void VerifyAssetPackDir(string assetRoot, string dataRoot, int scaleMult, string label)
    {
        string bodiesAssetDir = Path.Combine(assetRoot, "bodies");
        string bodiesDataDir = Path.Combine(dataRoot, "bodies");
        var bodyHashes = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 1; i <= 23; i++)
        {
            string id = $"body_{i:D2}";
            string pngPath = Path.Combine(bodiesAssetDir, $"{id}.png");
            string tresPath = Path.Combine(bodiesDataDir, $"{id}.tres");
            Assert(File.Exists(pngPath), $"Missing {label} body PNG: {pngPath}");
            Assert(File.Exists(tresPath), $"Missing {label} body .tres: {tresPath}");
            byte[] raw = File.ReadAllBytes(pngPath);
            var (pw, ph) = ReadPngSize(raw);
            Assert(pw == 64 * scaleMult && ph == 48 * scaleMult, $"Unexpected {label} body size {pw}x{ph} for {id}");
            string hash = Convert.ToHexString(SHA256.HashData(raw));
            Assert(bodyHashes.Add(hash), $"Duplicate {label} body PNG hash for {id}");
        }

        var slotBaseSizes = new (string Slot, int W, int H)[]
        {
            ("eyes", 44, 24),
            ("ears", 48, 32),
            ("mouth", 28, 18),
            ("horn", 40, 36),
            ("back", 48, 38),
            ("tail", 40, 40),
        };
        int totalParts = 0;
        foreach (var (slot, bw, bh) in slotBaseSizes)
        {
            var slotHashes = new HashSet<string>(StringComparer.Ordinal);
            for (int c = 1; c <= 6; c++)
            {
                for (int v = 1; v <= 6; v++)
                {
                    string id = $"{slot}_c0{c}_v0{v}";
                    string pngPath = Path.Combine(assetRoot, "parts", slot, $"{id}.png");
                    string tresPath = Path.Combine(dataRoot, "parts", slot, $"{id}.tres");
                    Assert(File.Exists(pngPath), $"Missing {label} part PNG: {pngPath}");
                    Assert(File.Exists(tresPath), $"Missing {label} part .tres: {tresPath}");
                    byte[] raw = File.ReadAllBytes(pngPath);
                    var (pw, ph) = ReadPngSize(raw);
                    Assert(pw == bw * scaleMult && ph == bh * scaleMult, $"Unexpected {label} {slot} size {pw}x{ph} for {id}");
                    string hash = Convert.ToHexString(SHA256.HashData(raw));
                    Assert(slotHashes.Add(hash), $"Duplicate {label} part PNG hash in slot {slot}: {id}");
                    totalParts++;
                }
            }
        }
        Assert(totalParts == 216, $"Expected 216 {label} parts, got {totalParts}");
    }

    private static void TestModularAssetsUniqueness(string godotDir)
    {
        VerifyAssetPackDir(
            Path.Combine(godotDir, "Assets"),
            Path.Combine(godotDir, "Data"),
            1,
            "legacy-1x");
        VerifyAssetPackDir(
            Path.Combine(godotDir, "Assets", "pixel_style"),
            Path.Combine(godotDir, "Data", "pixel_style"),
            4,
            "pixel-style-4x");
        string manifestPath = Path.Combine(godotDir, "Data", "pixel_style", "mapping_manifest.json");
        Assert(File.Exists(manifestPath), $"Missing pixel_style mapping manifest: {manifestPath}");
        Console.WriteLine("[OK] Modular libraries verified (legacy 1x + pixel-style 4x: 23 unique bodies + 216 unique parts each)");
    }

    private static void TestPureArchetypesAndRandomizer(string godotDir)
    {
        IReadOnlyList<ModularGenomeData> pures = ModularCreatureGenerator.CreateAllPureArchetypes();
        Assert(pures.Count == 54, $"Expected 54 pure archetypes, got {pures.Count}");
        var coveredBodies = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < pures.Count; i++)
        {
            ModularGenomeData g = pures[i];
            Assert(g.IsPureHomozygous, $"{g.GenomeId} must be homozygous");
            Assert(g.CountMatchingClassParts() == 6, $"{g.GenomeId} must have 6 matching class parts");
            coveredBodies.Add(g.Body.Dominant);

            string presetPath = Path.Combine(godotDir, "Data", "presets", $"{g.GenomeId}.tres");
            Assert(File.Exists(presetPath), $"Missing pure preset .tres: {presetPath}");

            IReadOnlyList<CompiledDeckCard> deck = ModularCreatureGenerator.CompileBattleDeck(
                g,
                partId => new PartCardStats(partId, PartSlotKind.Eyes, g.CreatureClass.Dominant, 20, 10, 1, "on_play", g.CreatureClass.Dominant));
            Assert(deck.Count == 6, $"{g.GenomeId} deck must have 6 cards");
            Assert(deck.All(c => Math.Abs(c.ClassSynergyMult - 1.10f) < 1e-5f && c.EffectiveDamage == 22), "Pure deck synergy failed");
        }
        Assert(coveredBodies.Count == 23, $"Expected all 23 bodies covered across 36 pures, got {coveredBodies.Count}");

        // Determinism & roll modes
        var r1 = ModularCreatureGenerator.GenerateRandomGenome(
            RngStream.Create("rand-det-42"),
            new RandomizerOptions(GenomeRollMode.PureClass, ForcedClassId: "Class_03"));
        var r2 = ModularCreatureGenerator.GenerateRandomGenome(
            RngStream.Create("rand-det-42"),
            new RandomizerOptions(GenomeRollMode.PureClass, ForcedClassId: "Class_03"));
        Assert(r1.Body.Dominant == r2.Body.Dominant && r1.Horn.Dominant == r2.Horn.Dominant, "Randomizer not deterministic");
        Assert(r1.CountMatchingClassParts() == 6, "PureClass roll must match class on all 6 slots");

        var hybridRng = RngStream.Create("rand-hybrid-99");
        int offClassParts = 0;
        for (int i = 0; i < 30; i++)
        {
            var h = ModularCreatureGenerator.GenerateRandomGenome(
                hybridRng,
                new RandomizerOptions(GenomeRollMode.FullHybrid));
            offClassParts += 6 - h.CountMatchingClassParts();
        }
        Assert(offClassParts > 40, $"FullHybrid should produce cross-class parts, got {offClassParts}");
        Console.WriteLine("[OK] 54 Pure Archetypes (.tres + 23/23 bodies) & Deterministic ModularCreatureGenerator");
    }

    private static void TestMendelianBreeding()
    {
        ModularGenomeData pure01 = ModularCreatureGenerator.CreatePureArchetype(1); // Class_01
        ModularGenomeData pure07 = ModularCreatureGenerator.CreatePureArchetype(7); // Class_02

        // 1. Analytical pre-breed probability check: pure_01 x pure_07 must be exact 50% / 50% on all 8 loci.
        BreedingProbabilityReport report = BreedingEngineCore.CalculateBreedingProbabilities(pure01, pure07);
        Assert(report.ByLocus.Count == 8, $"Expected 8 loci in breeding report, got {report.ByLocus.Count}");
        foreach (var kv in report.ByLocus)
        {
            double sum = kv.Value.Sum(x => x.DominantPercent);
            Assert(Math.Abs(sum - 100.0) < 1e-6, $"Probability sum != 100% on {kv.Key}: {sum}");
            Assert(kv.Value.Count == 2, $"Expected 2 alleles on {kv.Key} for pure_01 x pure_07");
            Assert(Math.Abs(kv.Value[0].DominantPercent - 50.0) < 1e-6, $"Expected 50% on {kv.Key}");
        }

        // 2. 1,000-cross test (pure_01 x pure_07): D splits ~50/50 and unexpressed parent allele is retained in R1/R2.
        const int crosses = 1000;
        RngStream rng = RngStream.Create("mendel-pure01-pure07-v1");
        int classACount = 0;
        int hornACount = 0;
        for (int i = 0; i < crosses; i++)
        {
            ModularGenomeData child = BreedingEngineCore.BreedCreatures(pure01, pure07, rng);
            if (child.CreatureClass.Dominant == pure01.CreatureClass.Dominant) classACount++;
            if (child.Horn.Dominant == pure01.Horn.Dominant) hornACount++;

            string unexpressedClass = child.CreatureClass.Dominant == pure01.CreatureClass.Dominant
                ? pure07.CreatureClass.Dominant
                : pure01.CreatureClass.Dominant;
            Assert(
                child.CreatureClass.Recessive1 == unexpressedClass || child.CreatureClass.Recessive2 == unexpressedClass,
                "Unexpressed parent class allele lost from R1/R2");

            string unexpressedHorn = child.Horn.Dominant == pure01.Horn.Dominant
                ? pure07.Horn.Dominant
                : pure01.Horn.Dominant;
            Assert(
                child.Horn.Recessive1 == unexpressedHorn || child.Horn.Recessive2 == unexpressedHorn,
                "Unexpressed parent horn allele lost from R1/R2");
        }
        double classAPct = 100.0 * classACount / crosses;
        double hornAPct = 100.0 * hornACount / crosses;
        Assert(classAPct >= 44.0 && classAPct <= 56.0, $"pure_01 x pure_07 class D split out of bounds: {classAPct:F2}%");
        Assert(hornAPct >= 44.0 && hornAPct <= 56.0, $"pure_01 x pure_07 horn D split out of bounds: {hornAPct:F2}%");

        // 3. Heterozygous weight test: Parent A has (A_D, A_R1, A_R2) x Parent B pure (B, B, B).
        //    Expected D%: B=50%, A_D=37.5%, A_R1=9.375%, A_R2=3.125%.
        var hetA = pure01 with
        {
            Horn = new GeneLocus("horn_c01_v01", "horn_c03_v02", "horn_c05_v03"),
        };
        BreedingProbabilityReport hetReport = BreedingEngineCore.CalculateBreedingProbabilities(hetA, pure07);
        var hornProbs = hetReport.ByLocus["horn"].ToDictionary(x => x.AlleleId, x => x.DominantPercent);
        Assert(Math.Abs(hornProbs[pure07.Horn.Dominant] - 50.0) < 1e-6, "Expected 50% for pure parent B");
        Assert(Math.Abs(hornProbs["horn_c01_v01"] - 37.5) < 1e-6, "Expected 37.5% for A.D");
        Assert(Math.Abs(hornProbs["horn_c03_v02"] - 9.375) < 1e-6, "Expected 9.375% for A.R1");
        Assert(Math.Abs(hornProbs["horn_c05_v03"] - 3.125) < 1e-6, "Expected 3.125% for A.R2");

        Console.WriteLine($"[OK] Mendelian BreedingEngineCore (1000 crosses pure_01 x pure_07: class={classAPct:F1}%, horn={hornAPct:F1}%; exact 37.5/9.375/3.125 weights verified)");
    }

    public static int Main(string[] args)
    {
        string dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Data"));
        if (!Directory.Exists(dataDir))
        {
            dataDir = Path.GetFullPath(Path.Combine("godot", "Data"));
        }
        string godotDir = Path.GetFullPath(Path.Combine(dataDir, ".."));
        ContentRegistry reg = ContentRegistry.LoadFromDirectory(dataDir);
        TestRngDeterminism();
        TestDataAndGenomes(reg);
        TestModularRigSpecs();
        TestModularAssetsUniqueness(godotDir);
        TestPureArchetypesAndRandomizer(godotDir);
        TestMendelianBreeding();
        TestBattleDeterminismAndSave(reg);
        TestBalanceSim(reg);
        return 0;
    }
}
