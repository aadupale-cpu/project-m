#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class PlayerSaveState
{
    [JsonPropertyName("name")] public string Name { get; set; } = "Traveler";
    [JsonPropertyName("mapId")] public string MapId { get; set; } = "placeholder_hub";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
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
}

public sealed class SaveEnvelope
{
    [JsonPropertyName("save")] public SaveFile Save { get; set; } = new();
    [JsonPropertyName("checksum")] public string Checksum { get; set; } = "";
}

public static class SaveSystem
{
    public const int SaveSchemaVersion = 1;
    public const int DefaultCanonVersion = 4;

    public static SaveFile CreateEmptySave(long savedAt, string playerName = "Traveler") => new()
    {
        SchemaVersion = SaveSchemaVersion,
        CanonVersion = DefaultCanonVersion,
        SavedAt = savedAt,
        Player = new PlayerSaveState { Name = playerName },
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
        return ComputeChecksum(env.Save) == env.Checksum ? env.Save : null;
    }
}
