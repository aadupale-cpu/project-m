#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ProjectMenagerie.Core;

public sealed class ContentRegistry
{
    public ClassTable ClassTable { get; }
    public IReadOnlyDictionary<string, ClassDef> ClassesById { get; }
    public IReadOnlyDictionary<string, StatusDef> StatusesById { get; }
    public IReadOnlyDictionary<string, CardDef> CardsById { get; }
    public IReadOnlyDictionary<string, PassiveDef> PassivesById { get; }
    public IReadOnlyDictionary<string, PartDef> PartsById { get; }
    public IReadOnlyDictionary<string, FrameDef> FramesById { get; }
    public IReadOnlyDictionary<string, string> Strings { get; }
    public MetaDoc Meta { get; }
    public WorldDoc World { get; }
    public CreaturesLoreDoc CreaturesLore { get; }

    private static readonly string[] Slots = { "crest", "eyes", "maw", "mantle", "limbs", "tail" };

    private ContentRegistry(
        ClassTable classTable,
        Dictionary<string, ClassDef> classesById,
        Dictionary<string, StatusDef> statusesById,
        Dictionary<string, CardDef> cardsById,
        Dictionary<string, PassiveDef> passivesById,
        Dictionary<string, PartDef> partsById,
        Dictionary<string, FrameDef> framesById,
        Dictionary<string, string> strings,
        MetaDoc meta,
        WorldDoc world,
        CreaturesLoreDoc creaturesLore)
    {
        ClassTable = classTable;
        ClassesById = classesById;
        StatusesById = statusesById;
        CardsById = cardsById;
        PassivesById = passivesById;
        PartsById = partsById;
        FramesById = framesById;
        Strings = strings;
        Meta = meta;
        World = world;
        CreaturesLore = creaturesLore;
    }

    public static ContentRegistry LoadFromDirectory(string dataDir)
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        T ReadJson<T>(string rel) =>
            JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dataDir, rel)), opts)
            ?? throw new InvalidDataException($"Failed to deserialize {rel}");

        var strings = ReadJson<Dictionary<string, string>>(Path.Combine("strings", "en.json"));
        var meta = ReadJson<MetaDoc>("meta.json");
        var world = ReadJson<WorldDoc>(Path.Combine("story", "world.json"));
        var creaturesLore = ReadJson<CreaturesLoreDoc>(Path.Combine("story", "creatures.json"));
        var classTable = ReadJson<ClassTable>(Path.Combine("combat", "classes.json"));
        var statuses = ReadJson<List<StatusDef>>(Path.Combine("combat", "statuses.json"));
        var cards = ReadJson<List<CardDef>>(Path.Combine("combat", "cards.json"));
        var passives = ReadJson<List<PassiveDef>>(Path.Combine("combat", "passives.json"));
        var parts = ReadJson<List<PartDef>>(Path.Combine("combat", "parts.json"));
        var frames = ReadJson<List<FrameDef>>(Path.Combine("combat", "frames.json"));

        var classesById = Index(classTable.Classes, c => c.Id, "classes");
        var statusesById = Index(statuses, s => s.Id, "statuses");
        var cardsById = Index(cards, c => c.Id, "cards");
        var passivesById = Index(passives, p => p.Id, "passives");
        var partsById = Index(parts, p => p.Id, "parts");
        var framesById = Index(frames, f => f.Id, "frames");

        ValidateParts(parts, cardsById, passivesById);
        ValidateFrames(frames, partsById, classesById, strings);

        if (world.CanonVersion != meta.CanonVersion || creaturesLore.CanonVersion != meta.CanonVersion)
        {
            throw new InvalidDataException("Story canonVersion mismatch with meta.json.");
        }

        return new ContentRegistry(
            classTable, classesById, statusesById, cardsById,
            passivesById, partsById, framesById, strings, meta, world, creaturesLore);
    }

    public string GetString(string key) =>
        Strings.TryGetValue(key, out string? v) ? v : $"[missing:{key}]";

    private static Dictionary<string, T> Index<T>(IEnumerable<T> items, Func<T, string> getId, string label)
    {
        var map = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (T item in items)
        {
            string id = getId(item);
            if (string.IsNullOrWhiteSpace(id)) throw new InvalidDataException($"Missing id in {label}");
            if (!map.TryAdd(id, item)) throw new InvalidDataException($"Duplicate id in {label}: {id}");
        }
        return map;
    }

    private static void ValidateParts(
        List<PartDef> parts,
        Dictionary<string, CardDef> cards,
        Dictionary<string, PassiveDef> passives)
    {
        foreach (PartDef p in parts)
        {
            if (p.CardId != null && !cards.ContainsKey(p.CardId))
                throw new InvalidDataException($"Part {p.Id} unknown card {p.CardId}");
            if (p.PassiveId != null && !passives.ContainsKey(p.PassiveId))
                throw new InvalidDataException($"Part {p.Id} unknown passive {p.PassiveId}");
            if ((p.Slot == "crest" || p.Slot == "eyes") && string.IsNullOrEmpty(p.PassiveId))
                throw new InvalidDataException($"Passive slot {p.Id} missing passiveId");
            if (p.Slot != "crest" && p.Slot != "eyes" && string.IsNullOrEmpty(p.CardId))
                throw new InvalidDataException($"Card slot {p.Id} missing cardId");
        }
    }

    private static void ValidateFrames(
        List<FrameDef> frames,
        Dictionary<string, PartDef> parts,
        Dictionary<string, ClassDef> classes,
        Dictionary<string, string> strings)
    {
        foreach (FrameDef f in frames)
        {
            if (!classes.ContainsKey(f.ClassId))
                throw new InvalidDataException($"Frame {f.Id} unknown class {f.ClassId}");
            if (!string.IsNullOrEmpty(f.LoreKey) && !strings.ContainsKey(f.LoreKey))
                throw new InvalidDataException($"Missing loreKey {f.LoreKey}");
            foreach (string slot in Slots)
            {
                if (!f.PartPools.TryGetValue(slot, out List<string>? pool) || pool.Count == 0)
                    throw new InvalidDataException($"Frame {f.Id} missing pool {slot}");
                foreach (string pid in pool)
                {
                    if (!parts.TryGetValue(pid, out PartDef? part) || part.Slot != slot)
                        throw new InvalidDataException($"Frame {f.Id} invalid part {pid} for {slot}");
                }
            }
        }
    }
}
