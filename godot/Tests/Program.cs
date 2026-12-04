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
        Assert(reg.FramesById.Count >= 12, "Expected >= 12 frames");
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

    private static void TestModularAssetsUniqueness(string godotDir)
    {
        string dataRoot = Path.Combine(godotDir, "Data");
        string bodiesDataDir = Path.Combine(dataRoot, "bodies");
        var bodyIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 1; i <= 23; i++)
        {
            string id = $"body_{i:D2}";
            string tresPath = Path.Combine(bodiesDataDir, $"{id}.tres");
            Assert(File.Exists(tresPath), $"Missing body .tres: {tresPath}");
            string text = File.ReadAllText(tresPath);
            Assert(text.Contains($"BodyId = \"{id}\"", StringComparison.Ordinal), $"Missing BodyId in {tresPath}");
            Assert(bodyIds.Add(id), $"Duplicate BodyId {id}");
        }

        string[] slots = { "eyes", "ears", "mouth", "horn", "back", "tail" };
        int totalParts = 0;
        foreach (string slot in slots)
        {
            var slotIds = new HashSet<string>(StringComparer.Ordinal);
            for (int c = 1; c <= 6; c++)
            {
                for (int v = 1; v <= 6; v++)
                {
                    string id = $"{slot}_c0{c}_v0{v}";
                    string tresPath = Path.Combine(dataRoot, "parts", slot, $"{id}.tres");
                    Assert(File.Exists(tresPath), $"Missing part .tres: {tresPath}");
                    string text = File.ReadAllText(tresPath);
                    Assert(text.Contains($"PartId = \"{id}\"", StringComparison.Ordinal), $"Missing PartId in {tresPath}");
                    Assert(slotIds.Add(id), $"Duplicate PartId in slot {slot}: {id}");
                    totalParts++;
                }
            }
        }
        Assert(totalParts == 216, $"Expected 216 parts, got {totalParts}");
        Console.WriteLine("[OK] Modular .tres definitions verified (23 unique bodies + 216 unique parts; graphics decoupled)");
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

    private static void TestSummonEngineAndSimGacha(ContentRegistry reg, string godotDir)
    {
        string summonPath = Path.Combine(godotDir, "Data", "summon.json");
        SummonCatalog cat = SummonEngine.LoadCatalog(summonPath);

        // 1. Determinism check (same seed -> identical 50 pulls)
        var sA = SaveSystem.CreateEmptySave(1000, "a");
        var sB = SaveSystem.CreateEmptySave(1000, "b");
        sA.Currencies.Sigils = 50;
        sB.Currencies.Sigils = 50;
        var pA = SummonEngine.ExecutePulls(sA, cat, reg, "standard", 10);
        var pB = SummonEngine.ExecutePulls(sB, cat, reg, "standard", 10);
        for (int i = 0; i < 10; i++)
            Assert(pA[i].ItemId == pB[i].ItemId && pA[i].Rarity == pB[i].Rarity, "Summon determinism mismatch");

        // 2. Save/reload mid-sequence == continuous sequence
        var sCont = SaveSystem.CreateEmptySave(1000, "cont");
        var sSplit = SaveSystem.CreateEmptySave(1000, "split");
        sCont.Currencies.Sigils = 20;
        sSplit.Currencies.Sigils = 20;
        for (int i = 0; i < 10; i++) SummonEngine.ExecutePulls(sCont, cat, reg, "featured", 1);
        for (int i = 0; i < 5; i++) SummonEngine.ExecutePulls(sSplit, cat, reg, "featured", 1);
        SaveFile? reloaded = SaveSystem.ParseEnvelope(SaveSystem.SerializeEnvelope(sSplit));
        Assert(reloaded != null, "Summon save envelope failed checksum");
        for (int i = 0; i < 5; i++) SummonEngine.ExecutePulls(reloaded!, cat, reg, "featured", 1);
        Assert(reloaded!.Summon.History.Count == 10 && reloaded.Summon.History[0].ItemId == sCont.Summon.History[0].ItemId,
            "Summon save/reload diverged from continuous sequence");

        // 3. Duplicate -> Echo conversion & Star promotion
        reloaded.Currencies.Echo = 100;
        string anyId = reloaded.Summon.Codex.Keys.First();
        Assert(SummonEngine.PromoteStar(reloaded, cat, anyId, out int newStars, out _) && newStars == 2,
            "Star promotion 1 -> 2 failed");

        // 4. 1,000,000-pull sim:gacha Monte Carlo verification
        GachaSimReport sim = SummonEngine.RunMonteCarlo(cat, "featured", 1_000_000, "sim:gacha:1m");
        Assert(sim.VerifyAll(0.15), $"sim:gacha failed tolerance/pity checks (maxLeg={sim.MaxPullsBetweenLegendaries}, maxEpic={sim.MaxPullsBetweenEpicPlus}, offBanner={sim.ConsecutiveOffBannerLegendaries})");
        Console.WriteLine($"[OK] SummonEngine & sim:gacha 1M pulls (maxEpic={sim.MaxPullsBetweenEpicPlus}, maxLeg={sim.MaxPullsBetweenLegendaries}, featOfLeg={sim.FeaturedOfLegendaryPct:F2}%)");
    }

    private static void TestPhase4WorldAndTaming(ContentRegistry reg, string godotDir)
    {
        string worldDir = Path.Combine(godotDir, "Data", "world");
        Dictionary<string, WorldMapDef> maps = WorldValidator.LoadAndValidateAll(worldDir);
        Assert(maps.Count >= 3 && maps.ContainsKey("region1_caravan") && maps.ContainsKey("region1_route") && maps.ContainsKey("region1_trial"),
            "Expected Region 1 caravan, route, and trial maps");

        // Playtest Script B headless: move -> NPC dialogue -> portal -> wild tame -> shrine summon -> save/load
        SaveFile save = SaveSystem.CreateEmptySave(1000, "ScriptB");
        save.Party.Add(GenomeModel.CreateCreatureFromFrame("p0", "frame_tide", reg));
        WorldMapDef caravan = maps["region1_caravan"];
        var wilds = WorldEngine.CreateWildStates(caravan);

        // Talk to Scholar-Healer NPC at (5,3)
        save.Player.X = 5; save.Player.Y = 4;
        WorldInteraction? npcHit = WorldEngine.FindInteraction(caravan, save);
        Assert(npcHit?.Kind == "npc" && npcHit.Npc != null, "Expected NPC interaction");
        save.Flags[npcHit!.Npc!.Choices[0].FlagKey] = true;

        // Portal east to region1_route
        save.Player.X = 13; save.Player.Y = 6;
        MoveResult port = WorldEngine.TryMove(caravan, save, wilds, 1, 0);
        Assert(port.Moved && port.PortalTriggered != null && save.Player.MapId == "region1_route", "Portal transition failed");

        // Taming check: Rare disallowed, Common allowed
        Assert(!TamingEngine.CanTame("rare") && TamingEngine.CanTame("common"), "Taming rarity guard failed");
        var routeWilds = WorldEngine.CreateWildStates(maps["region1_route"]);
        BondOutcome bond = TamingEngine.AttemptBond(save, routeWilds[0], 0.05, 2, reg);
        Assert(bond.Allowed && bond.Success && save.Box.Count >= 1, "Wild Bond tame failed");

        // In-world Shrine summon + Save/Reload check
        SummonCatalog cat = SummonEngine.LoadCatalog(Path.Combine(godotDir, "Data", "summon.json"));
        SummonEngine.ExecutePulls(save, cat, reg, "standard", 1);
        SaveFile? reloaded = SaveSystem.ParseEnvelope(SaveSystem.SerializeEnvelope(save));
        Assert(reloaded != null && reloaded.Flags[npcHit.Npc.Choices[0].FlagKey] && reloaded.Summon.TotalPulls == 1 && reloaded.Player.MapId == "region1_route",
            "Phase 4 Playtest Script B save/reload failed");
        Console.WriteLine($"[OK] Phase 4 WorldValidator ({maps.Count} maps) & Playtest Script B (NPC, portal, tame, summon, save/reload)");
    }

    private static void TestPhase5StorySlice(ContentRegistry reg, string godotDir)
    {
        string dataDir = Path.Combine(godotDir, "Data");
        StoryBundle story = StoryLoader.LoadAll(dataDir);
        Dictionary<string, WorldMapDef> maps = WorldValidator.LoadAndValidateAll(Path.Combine(dataDir, "world"));
        StoryValidator.ValidateAll(story, reg.Strings, maps);

        // Playtest Script C: Chapter 1 start-to-boss with journal & save/reload persistence
        SaveFile save = SaveSystem.CreateEmptySave(2000, "ScriptC");

        // 1. Opening cutscene
        CutsceneDef? openCs = CutsceneEngine.FindPendingCutscene(save, story);
        Assert(openCs != null && openCs.Id == "cs_ch1_opening", "Expected cs_ch1_opening on new game");
        CutsceneEngine.MarkSeen(save, openCs!);

        // 2. Step 1: Scholar-Healer briefing
        var j1 = QuestEngine.SyncQuests(save, story);
        QuestJournalEntry ch1_1 = j1.First(q => q.QuestId == "ch1_erased_sector");
        Assert(ch1_1.CurrentStepIndex == 1 && ch1_1.Status == "active", "Expected Ch1 step 1 active");
        DialogueGraphDef? scholarDlg = DialogueEngine.GetGraphForNpc(story, "npc_scholar_healer");
        Assert(scholarDlg != null, "Missing scholar dialogue graph");
        DialogueNodeDef? sNode = DialogueEngine.GetNode(scholarDlg!, scholarDlg!.EntryNodeId);
        DialogueEngine.SelectChoice(save, scholarDlg, DialogueEngine.GetAvailableChoices(save, sNode!)[0]);

        // 3. Step 2: Trickster patrol intel
        var j2 = QuestEngine.SyncQuests(save, story);
        Assert(j2.First(q => q.QuestId == "ch1_erased_sector").CurrentStepIndex == 2, "Expected Ch1 step 2 after scholar briefing");
        DialogueGraphDef? tricksterDlg = DialogueEngine.GetGraphForNpc(story, "npc_trickster");
        DialogueNodeDef? tNode = DialogueEngine.GetNode(tricksterDlg!, tricksterDlg!.EntryNodeId);
        DialogueEngine.SelectChoice(save, tricksterDlg, DialogueEngine.GetAvailableChoices(save, tNode!)[0]);

        // 4. Step 3: Ridge action counter
        var j3 = QuestEngine.SyncQuests(save, story);
        Assert(j3.First(q => q.QuestId == "ch1_erased_sector").CurrentStepIndex == 3, "Expected Ch1 step 3 after trickster intel");
        save.Counters["ch1_ridge_actions"] = 1;

        // 5. Step 4: Vault Boss + moral dilemma + climax cutscene
        var j4 = QuestEngine.SyncQuests(save, story);
        Assert(j4.First(q => q.QuestId == "ch1_erased_sector").CurrentStepIndex == 4, "Expected Ch1 step 4 after ridge action");
        save.Flags["trial_1_cleared"] = true;
        DialogueGraphDef? dilemmaDlg = DialogueEngine.GetGraphForNpc(story, "boss_taint_warden");
        DialogueNodeDef? dNode = DialogueEngine.GetNode(dilemmaDlg!, dilemmaDlg!.EntryNodeId);
        (_, string? csId) = DialogueEngine.SelectChoice(save, dilemmaDlg, DialogueEngine.GetAvailableChoices(save, dNode!)[0]);
        Assert(csId == null || csId == "cs_ch1_climax", "Unexpected dilemma cutscene");

        CutsceneDef? climaxCs = CutsceneEngine.FindPendingCutscene(save, story);
        Assert(climaxCs != null && climaxCs.Id == "cs_ch1_climax", "Expected cs_ch1_climax after dilemma");
        CutsceneEngine.MarkSeen(save, climaxCs!);

        var jDone = QuestEngine.SyncQuests(save, story);
        Assert(jDone.First(q => q.QuestId == "ch1_erased_sector").Status == "completed" && QuestEngine.HasFlag(save, "ch1_complete"), "Expected Ch1 completed");

        // 6. Save/Reload persistence
        SaveFile? reloaded = SaveSystem.ParseEnvelope(SaveSystem.SerializeEnvelope(save));
        Assert(reloaded != null && QuestEngine.HasFlag(reloaded, "ch1_complete") && reloaded.Counters["ch1_ridge_actions"] == 1,
            "Phase 5 Playtest Script C save/reload persistence failed");
        Console.WriteLine("[OK] Phase 5 StoryValidator & Playtest Script C (Ch1 start-to-boss, journal, dilemma, save/reload)");
    }

    private static void TestPhase6ProgressionAndEconomy(ContentRegistry reg, string godotDir)
    {
        string dataDir = Path.Combine(godotDir, "Data");
        EconomyConfig econ = EconomyLoader.Load(Path.Combine(dataDir, "economy", "economy.json"));
        SummonCatalog summonCat = SummonEngine.LoadCatalog(Path.Combine(dataDir, "summon.json"));
        StoryBundle story = StoryLoader.LoadAll(dataDir);
        Dictionary<string, WorldMapDef> maps = WorldValidator.LoadAndValidateAll(Path.Combine(dataDir, "world"));

        SaveFile save = SaveSystem.CreateEmptySave(3000, "Phase6Test");
        var p0 = GenomeModel.CreateCreatureFromFrame("p0", "frame_tide", reg, 1);
        var p1 = GenomeModel.CreateCreatureFromFrame("p1", "frame_ember", reg, 1);
        var spare = GenomeModel.CreateCreatureFromFrame("p2", "frame_bloom", reg, 1);
        save.Party.Add(p0);
        save.Party.Add(p1);
        save.Box.Add(p0);
        save.Box.Add(p1);
        save.Box.Add(spare);

        // 1. XP & leveling + diminishing XP
        int xpSame = EconomyEngine.AwardXp(p0, 120, 1, econ);
        Assert(p0.Level >= 2 && xpSame == 120, $"Expected p0 to level up (lvl={p0.Level})");
        int xpOver = EconomyEngine.AwardXp(p0, 100, 1, econ);
        Assert(xpOver < 100, "Expected diminishing XP vs lower-level foe");

        // 2. Refit Bench swap
        string altCrest = reg.FramesById["frame_ember"].PartPools["crest"][0];
        save.PartInventory[altCrest] = 1;
        string oldCrest = p0.Genome.Parts["crest"];
        Assert(EconomyEngine.SwapPart(save, p0, "crest", altCrest, reg, out _), "Refit swap failed");
        Assert(p0.Genome.Parts["crest"] == altCrest && save.PartInventory[oldCrest] == 1, "Refit inventory swap mismatch");

        // 3. Release for Essence + Shop
        Assert(EconomyEngine.ReleaseCreature(save, spare.Uid, reg, econ, out int ess, out _) && ess >= 10, "Release failed");
        Assert(EconomyEngine.BuyShopItem(save, econ, "essence_bundle", out _) && save.Currencies.Essence >= 30, "Shop buy failed");

        // 4. Fusion + 20-step Egg hatch
        Assert(EconomyEngine.FuseToEgg(save, p0, p1, reg, econ, out EggInstance? egg, out _) && egg != null, "Fusion failed");
        Assert(EconomyEngine.AdvanceEggSteps(save, 10, reg).Count == 0 && save.Eggs[0].StepsRemaining == 10, "Egg hatched too early");
        var hatched = EconomyEngine.AdvanceEggSteps(save, 10, reg);
        Assert(hatched.Count == 1 && save.Eggs.Count == 0 && save.Party.Count == 3, "Egg hatch failed at 20 steps");

        // 5. Camp Rest day rollover + daily Sigil cap + Save/Reload
        int sigBefore = save.Currencies.Sigils;
        (int granted1, int day2) = EconomyEngine.CampRest(save, econ);
        Assert(granted1 == 1 && day2 == 2 && save.Currencies.Sigils == sigBefore + 1, "Camp rest failed");
        SaveFile? reloaded = SaveSystem.ParseEnvelope(SaveSystem.SerializeEnvelope(save));
        Assert(reloaded != null && reloaded.Clock.Day == 2 && reloaded.Party.Count == 3, "Phase 6 save/reload failed");

        // 6. sim:economy + Chapter 1 Scripted Bot
        EconomySimReport sim = EconomySimulator.RunSimEconomy(econ, summonCat, reg);
        Assert(sim.TargetsMet, $"sim:economy missed targets (early={sim.EarlySigilsPerHour:F2}/h, epic={sim.FirstEpicHours}h, leg={sim.FirstLegendaryHours}h)");
        Chapter1BotReport bot = EconomySimulator.RunChapter1Bot(econ, summonCat, story, maps, reg);
        Assert(bot.WithinTarget && bot.Completed && bot.EggsHatched == 1, $"Ch1 bot failed (done={bot.Completed}, min={bot.SimulatedMinutes}, eggs={bot.EggsHatched})");

        Console.WriteLine($"[OK] Phase 6 Progression & Economy (sim:economy early={sim.EarlySigilsPerHour:F1}/h, epic={sim.FirstEpicHours:F1}h, leg={sim.FirstLegendaryHours:F1}h; Ch1 bot {bot.SimulatedMinutes:F0}m)");
    }

    private static void TestPhase7ContentExpansion(ContentRegistry reg, string godotDir)
    {
        string dataDir = Path.Combine(godotDir, "Data");
        Assert(reg.FramesById.Count >= 12, $"Expected >= 12 frames, got {reg.FramesById.Count}");

        Dictionary<string, WorldMapDef> maps = WorldValidator.LoadAndValidateAll(Path.Combine(dataDir, "world"));
        Assert(maps.Count >= 12, $"Expected >= 12 validated maps, got {maps.Count}");

        StoryBundle story = StoryLoader.LoadAll(dataDir);
        StoryValidator.ValidateAll(story, reg.Strings, maps);
        Assert(story.Quests.Count >= 42, $"Expected >= 42 quests (Ch1-12 + 30 side quests), got {story.Quests.Count}");

        RegionCatalog regions = EndgameLoader.LoadRegions(Path.Combine(dataDir, "story", "regions.json"));
        RegionChecklistValidator.ValidateAll(regions, maps, story, reg);

        SaveFile save = SaveSystem.CreateEmptySave(4000, "Phase7Test");
        foreach (string fid in reg.FramesById.Keys)
            save.Summon.Codex[fid] = new CodexEntry { ItemId = fid, OwnedCount = 1 };

        int bonus = EndgameEngine.ClaimCodexMilestone(save, reg);
        Assert(bonus == 20, $"Expected 50% + 100% Codex bonus = 20 Sigils, got {bonus}");
        Assert(EndgameEngine.FastTravel(save, "region9_spire", maps) && save.Player.MapId == "region9_spire", "FastTravel failed");

        EconomyConfig econ = EconomyLoader.Load(Path.Combine(dataDir, "economy", "economy.json"));
        for (int i = 0; i < 3; i++)
            save.Party.Add(GenomeModel.CreateCreatureFromFrame($"g{i}", reg.FramesById.Keys.ElementAt(i), reg, 40));
        GauntletResult gRes = EndgameEngine.RunGauntletWave(save, 1, reg, econ);
        Assert(gRes.Wave == 1, "Gauntlet wave execution failed");

        Console.WriteLine($"[OK] Phase 7 Content Expansion ({reg.FramesById.Count} frames, {maps.Count} maps, {regions.Regions.Count} regions, {story.Quests.Count} quests, Codex+Gauntlet OK)");
    }

    private static void TestPhase8PolishAndShip(ContentRegistry reg, string godotDir)
    {
        string repoRoot = Path.GetFullPath(Path.Combine(godotDir, ".."));
        Assert(File.Exists(Path.Combine(repoRoot, "CREDITS.md")), "Missing CREDITS.md");
        Assert(File.Exists(Path.Combine(repoRoot, "README.md")), "Missing README.md");

        // 1. Save migration, clamping & Export/Import roundtrip
        SaveFile save = SaveSystem.CreateEmptySave(5000, "Phase8Ship");
        save.Settings.MasterVolume = 1.5;
        save.Settings.BattleSpeed = 9;
        save.Settings.ColorblindPalette = true;
        save.Settings.LargeText = true;
        save.Settings.Language = "en";
        save.Flags["tutorial_completed"] = true;

        string exported = SaveSystem.ExportJson(save);
        Assert(SaveSystem.ImportJson(exported, out SaveFile? imported, out _) && imported != null, "Save Export/Import failed");
        Assert(Math.Abs(imported!.Settings.MasterVolume - 1.0) < 1e-6 && imported.Settings.BattleSpeed == 3, "Migration clamping failed");
        Assert(imported.Settings.ColorblindPalette && imported.Settings.LargeText && QuestEngine.HasFlag(imported, "tutorial_completed"), "Settings/tutorial persistence failed");
        Assert(!SaveSystem.ImportJson(exported.Replace("\"Phase8Ship\"", "\"Tampered\""), out _, out _), "Tampered save accepted");

        // 2. Offline static audit on godot/Core and godot/Game
        string[] forbidden = { "HttpClient", "HTTPRequest", "WebSocket", "https://", "http://" };
        foreach (string dir in new[] { Path.Combine(godotDir, "Core"), Path.Combine(godotDir, "Game") })
        {
            foreach (string cs in Directory.GetFiles(dir, "*.cs"))
            {
                string src = File.ReadAllText(cs);
                foreach (string tok in forbidden)
                    Assert(!src.Contains(tok, StringComparison.OrdinalIgnoreCase), $"Offline audit failed: '{tok}' in {Path.GetFileName(cs)}");
            }
        }
        Console.WriteLine("[OK] Phase 8 Polish & Ship (Save Export/Import, Migration, Settings, CREDITS/README, Offline Audit)");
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
        TestSummonEngineAndSimGacha(reg, godotDir);
        TestPhase4WorldAndTaming(reg, godotDir);
        TestPhase5StorySlice(reg, godotDir);
        TestPhase6ProgressionAndEconomy(reg, godotDir);
        TestPhase7ContentExpansion(reg, godotDir);
        TestPhase8PolishAndShip(reg, godotDir);
        TestBattleDeterminismAndSave(reg);
        TestBalanceSim(reg);
        return 0;
    }
}
