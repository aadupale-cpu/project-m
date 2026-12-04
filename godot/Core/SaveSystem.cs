#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class PlayerSaveState
{
    [JsonPropertyName("name")] public string Name { get; set; } = "Traveler";
    [JsonPropertyName("mapId")] public string MapId { get; set; } = "region1_caravan";
    [JsonPropertyName("x")] public int X { get; set; } = 4;
    [JsonPropertyName("y")] public int Y { get; set; } = 6;
    [JsonPropertyName("facing")] public string Facing { get; set; } = "down";
}

public sealed class CurrencyBalances
{
    [JsonPropertyName("coins")] public int Coins { get; set; }
    [JsonPropertyName("sigils")] public int Sigils { get; set; }
    [JsonPropertyName("echo")] public int Echo { get; set; }
    [JsonPropertyName("essence")] public int Essence { get; set; }
}

public sealed class RngSaveState
{
    [JsonPropertyName("world")] public string World { get; set; } = "seed:world:1";
    [JsonPropertyName("battle")] public string Battle { get; set; } = "seed:battle:1";
    [JsonPropertyName("gacha")] public string Gacha { get; set; } = "seed:gacha:1";
    [JsonPropertyName("loot")] public string Loot { get; set; } = "seed:loot:1";
}

public sealed class ClockSaveState
{
    [JsonPropertyName("day")] public int Day { get; set; } = 1;
    [JsonPropertyName("minute")] public int Minute { get; set; } = 480;
}

public sealed class SettingsSaveState
{
    [JsonPropertyName("reducedMotion")] public bool ReducedMotion { get; set; }
    [JsonPropertyName("largeText")] public bool LargeText { get; set; }
    [JsonPropertyName("masterVolume")] public double MasterVolume { get; set; } = 0.7;
    [JsonPropertyName("colorblindPalette")] public bool ColorblindPalette { get; set; }
    [JsonPropertyName("battleSpeed")] public int BattleSpeed { get; set; } = 1;
    [JsonPropertyName("autoBattle")] public bool AutoBattle { get; set; }
    [JsonPropertyName("skipAnimations")] public bool SkipAnimations { get; set; }
    [JsonPropertyName("language")] public string Language { get; set; } = "en";
}

public sealed class EggInstance
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("genome")] public Genome Genome { get; set; } = new();
    [JsonPropertyName("stepsRemaining")] public int StepsRemaining { get; set; } = 20;
    [JsonPropertyName("totalSteps")] public int TotalSteps { get; set; } = 20;
    [JsonPropertyName("parentAUid")] public string ParentAUid { get; set; } = "";
    [JsonPropertyName("parentBUid")] public string ParentBUid { get; set; } = "";
}

public sealed class SaveFile
{
    [JsonPropertyName("schemaVersion")] public int SchemaVersion { get; set; } = 1;
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; } = 4;
    [JsonPropertyName("savedAt")] public long SavedAt { get; set; }
    [JsonPropertyName("playtimeSec")] public double PlaytimeSec { get; set; }
    [JsonPropertyName("player")] public PlayerSaveState Player { get; set; } = new();
    [JsonPropertyName("party")] public List<CreatureInstance> Party { get; set; } = new();
    [JsonPropertyName("box")] public List<CreatureInstance> Box { get; set; } = new();
    [JsonPropertyName("partInventory")] public Dictionary<string, int> PartInventory { get; set; } = new();
    [JsonPropertyName("items")] public Dictionary<string, int> Items { get; set; } = new();
    [JsonPropertyName("currencies")] public CurrencyBalances Currencies { get; set; } = new();
    [JsonPropertyName("rng")] public RngSaveState Rng { get; set; } = new();
    [JsonPropertyName("flags")] public Dictionary<string, bool> Flags { get; set; } = new();
    [JsonPropertyName("counters")] public Dictionary<string, int> Counters { get; set; } = new();
    [JsonPropertyName("clock")] public ClockSaveState Clock { get; set; } = new();
    [JsonPropertyName("settings")] public SettingsSaveState Settings { get; set; } = new();
    [JsonPropertyName("summon")] public SummonSaveState Summon { get; set; } = new();
    [JsonPropertyName("eggs")] public List<EggInstance> Eggs { get; set; } = new();
    [JsonPropertyName("lastCampRestDay")] public int LastCampRestDay { get; set; }
    [JsonPropertyName("sigilFragments")] public int SigilFragments { get; set; }
    [JsonPropertyName("harvestedNodeDay")] public Dictionary<string, int> HarvestedNodeDay { get; set; } = new();
}

public sealed class SaveEnvelope
{
    [JsonPropertyName("save")] public SaveFile Save { get; set; } = new();
    [JsonPropertyName("checksum")] public string Checksum { get; set; } = "";
}

public sealed record SaveSlotSummary(
    string SlotId,
    bool Exists,
    string PlayerName,
    string MapId,
    int PartyCount,
    int BoxCount,
    int Coins,
    int Sigils,
    long SavedAt);

public static class SaveSystem
{
    public const int SaveSchemaVersion = 1;
    public const int DefaultCanonVersion = 10;
    public static readonly string[] SaveSlotIds = { "slot_0", "slot_1", "slot_2", "autosave" };

    public static SaveFile CreateEmptySave(long savedAt, string playerName = "Traveler") => new()
    {
        SchemaVersion = SaveSchemaVersion,
        CanonVersion = DefaultCanonVersion,
        SavedAt = savedAt,
        Player = new PlayerSaveState { Name = playerName },
        Currencies = new CurrencyBalances { Coins = 100, Sigils = 20 },
    };

    public static string ComputeChecksum(SaveFile save)
    {
        string json = JsonSerializer.Serialize(save);
        uint hash = 0x811c9dc5u;
        foreach (char c in json)
        {
            hash ^= c;
            hash *= 0x01000193u;
        }
        return hash.ToString("x8");
    }

    public static string SerializeEnvelope(SaveFile save)
    {
        var env = new SaveEnvelope { Save = save, Checksum = ComputeChecksum(save) };
        return JsonSerializer.Serialize(env, new JsonSerializerOptions { WriteIndented = true });
    }

    public static SaveFile? ParseEnvelope(string rawJson)
    {
        SaveEnvelope? env;
        try
        {
            env = JsonSerializer.Deserialize<SaveEnvelope>(rawJson);
        }
        catch
        {
            return null;
        }
        if (env == null || string.IsNullOrEmpty(env.Checksum) || env.Save.SchemaVersion < 1 || env.Save.SchemaVersion > SaveSchemaVersion)
            return null;
        if (ComputeChecksum(env.Save) != env.Checksum) return null;
        MigrateIfNeeded(env.Save);
        return env.Save;
    }

    public static void MigrateIfNeeded(SaveFile save)
    {
        save.Settings ??= new SettingsSaveState();
        save.Settings.MasterVolume = Math.Clamp(save.Settings.MasterVolume, 0.0, 1.0);
        save.Settings.BattleSpeed = Math.Clamp(save.Settings.BattleSpeed, 1, 3);
        if (string.IsNullOrEmpty(save.Settings.Language)) save.Settings.Language = "en";
        save.Flags ??= new Dictionary<string, bool>();
        save.Counters ??= new Dictionary<string, int>();
        save.Eggs ??= new List<EggInstance>();
        save.HarvestedNodeDay ??= new Dictionary<string, int>();
        save.SchemaVersion = SaveSchemaVersion;
    }

    public static string ExportJson(SaveFile save)
    {
        MigrateIfNeeded(save);
        return SerializeEnvelope(save);
    }

    public static bool ImportJson(string rawJson, out SaveFile? save, out string error)
    {
        save = ParseEnvelope(rawJson);
        if (save == null)
        {
            error = "Invalid or corrupted save file (checksum/schema mismatch).";
            return false;
        }
        error = "";
        return true;
    }
}
