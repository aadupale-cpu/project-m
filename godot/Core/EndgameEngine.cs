#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class RegionCardDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("nameKey")] public string NameKey { get; set; } = "";
    [JsonPropertyName("biome")] public string Biome { get; set; } = "";
    [JsonPropertyName("mapId")] public string MapId { get; set; } = "";
    [JsonPropertyName("shrineBannerId")] public string ShrineBannerId { get; set; } = "standard";
    [JsonPropertyName("levelBand")] public string LevelBand { get; set; } = "1-5";
    [JsonPropertyName("ambientCue")] public string AmbientCue { get; set; } = "";
    [JsonPropertyName("isHidden")] public bool IsHidden { get; set; }
    [JsonPropertyName("wildRoster")] public List<string> WildRoster { get; set; } = new();
    [JsonPropertyName("hubNpcs")] public List<string> HubNpcs { get; set; } = new();
    [JsonPropertyName("sideQuestIds")] public List<string> SideQuestIds { get; set; } = new();
    [JsonPropertyName("trialBossId")] public string TrialBossId { get; set; } = "";
    [JsonPropertyName("secrets")] public List<string> Secrets { get; set; } = new();
}

public sealed class RegionCatalog
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; } = 10;
    [JsonPropertyName("regions")] public List<RegionCardDef> Regions { get; set; } = new();
}

public sealed record CodexProgress(int OwnedFrames, int TotalFrames, double Pct);

public sealed record GauntletResult(bool Won, int Wave, int CoinsAwarded, int EssenceAwarded, int SigilsAwarded);

public static class EndgameLoader
{
    public static RegionCatalog LoadRegions(string path)
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<RegionCatalog>(File.ReadAllText(path), opts)
            ?? throw new InvalidDataException($"Failed to parse regions: {path}");
    }
}

public static class RegionChecklistValidator
{
    public static void ValidateAll(
        RegionCatalog catalog,
        Dictionary<string, WorldMapDef> maps,
        StoryBundle story,
        ContentRegistry reg)
    {
        if (catalog.Regions.Count < 9)
            throw new InvalidDataException($"Expected >= 9 regions, found {catalog.Regions.Count}");

        var questIds = new HashSet<string>(story.Quests.Select(q => q.Id), StringComparer.Ordinal);
        foreach (RegionCardDef r in catalog.Regions)
        {
            if (string.IsNullOrEmpty(r.NameKey) || !reg.Strings.ContainsKey(r.NameKey))
                throw new InvalidDataException($"Region '{r.Id}' missing nameKey '{r.NameKey}'");
            if (string.IsNullOrEmpty(r.ShrineBannerId))
                throw new InvalidDataException($"Region '{r.Id}' missing shrineBannerId");
            if (string.IsNullOrEmpty(r.LevelBand))
                throw new InvalidDataException($"Region '{r.Id}' missing levelBand");
            if (string.IsNullOrEmpty(r.AmbientCue))
                throw new InvalidDataException($"Region '{r.Id}' missing ambientCue");
            if (r.WildRoster.Count < 8 || r.WildRoster.Any(fid => !reg.FramesById.ContainsKey(fid)))
                throw new InvalidDataException($"Region '{r.Id}' requires >= 8 valid wildRoster frames");
            if (r.HubNpcs.Count < 3)
                throw new InvalidDataException($"Region '{r.Id}' requires >= 3 hubNpcs");
            if (r.SideQuestIds.Count < 3 || r.SideQuestIds.Any(qid => !questIds.Contains(qid)))
                throw new InvalidDataException($"Region '{r.Id}' requires >= 3 valid sideQuestIds");
            if (r.Secrets.Count < 2)
                throw new InvalidDataException($"Region '{r.Id}' requires >= 2 secrets");
            if (!maps.ContainsKey(r.MapId))
                throw new InvalidDataException($"Region '{r.Id}' references missing map '{r.MapId}'");
            if (string.IsNullOrEmpty(r.TrialBossId))
                throw new InvalidDataException($"Region '{r.Id}' missing trialBossId");
        }
    }
}

public static class EndgameEngine
{
    public static CodexProgress GetCodexProgress(SaveFile save, ContentRegistry reg)
    {
        int total = reg.FramesById.Count;
        int owned = reg.FramesById.Keys.Count(fid => save.Summon.Codex.ContainsKey(fid));
        double pct = total > 0 ? (owned * 100.0 / total) : 0.0;
        return new CodexProgress(owned, total, pct);
    }

    public static int ClaimCodexMilestone(SaveFile save, ContentRegistry reg)
    {
        CodexProgress prog = GetCodexProgress(save, reg);
        int sigils = 0;
        if (prog.Pct >= 50.0 && !QuestEngine.HasFlag(save, "codex_milestone_50"))
        {
            save.Flags["codex_milestone_50"] = true;
            save.Currencies.Sigils += 5;
            sigils += 5;
        }
        if (prog.Pct >= 100.0 && !QuestEngine.HasFlag(save, "codex_milestone_100"))
        {
            save.Flags["codex_milestone_100"] = true;
            save.Currencies.Sigils += 15;
            sigils += 15;
        }
        return sigils;
    }

    public static bool FastTravel(SaveFile save, string targetMapId, Dictionary<string, WorldMapDef> maps)
    {
        if (!maps.TryGetValue(targetMapId, out WorldMapDef? map)) return false;
        save.Player.MapId = map.Id;
        save.Player.X = map.SpawnX;
        save.Player.Y = map.SpawnY;
        return true;
    }

    public static GauntletResult RunGauntletWave(
        SaveFile save, int wave, ContentRegistry reg, EconomyConfig econ)
    {
        string[] pool = reg.FramesById.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var enemies = new CreatureInstance[3];
        for (int i = 0; i < 3; i++)
        {
            string fid = pool[(wave * 3 + i) % pool.Length];
            var e = GenomeModel.CreateCreatureFromFrame($"gauntlet_{wave}_{i}", fid, reg, Math.Min(econ.LevelCap, 32 + wave * 2));
            enemies[i] = e;
        }

        BattleState res = BattleAi.RunAutoBattle(
            save.Party.Take(3).ToArray(),
            enemies,
            reg,
            $"gauntlet:{wave}:{save.Rng.Battle}",
            AiTier.Normal,
            AiTier.Hard);

        if (res.Winner != "player")
            return new GauntletResult(false, wave, 0, 0, 0);

        int coins = 120 + wave * 25;
        int ess = 25 + wave * 5;
        int sigils = 2;
        save.Currencies.Coins += coins;
        save.Currencies.Essence += ess;
        save.Currencies.Sigils += sigils;
        save.Counters["gauntlet_wins"] = QuestEngine.GetCounter(save, "gauntlet_wins") + 1;
        return new GauntletResult(true, wave, coins, ess, sigils);
    }
}
