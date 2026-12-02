#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class Stats
{
    [JsonPropertyName("hp")] public double Hp { get; set; }
    [JsonPropertyName("speed")] public double Speed { get; set; }
    [JsonPropertyName("power")] public double Power { get; set; }
    [JsonPropertyName("guard")] public double Guard { get; set; }
    [JsonPropertyName("focus")] public double Focus { get; set; }

    public Stats Clone() => new() { Hp = Hp, Speed = Speed, Power = Power, Guard = Guard, Focus = Focus };
}

public sealed class EffectDef
{
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("value")] public double Value { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("duration")] public int Duration { get; set; }
    [JsonPropertyName("potency")] public double? Potency { get; set; }
    [JsonPropertyName("chance")] public double? Chance { get; set; }
}

public sealed class CardDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("class")] public string ClassId { get; set; } = "";
    [JsonPropertyName("cost")] public int Cost { get; set; }
    [JsonPropertyName("target")] public string Target { get; set; } = "";
    [JsonPropertyName("reach")] public string Reach { get; set; } = "";
    [JsonPropertyName("effects")] public List<EffectDef> Effects { get; set; } = new();
    [JsonPropertyName("retain")] public bool Retain { get; set; }
    [JsonPropertyName("tags")] public List<string>? Tags { get; set; }
    [JsonPropertyName("loreKey")] public string? LoreKey { get; set; }
}

public sealed class PassiveDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("trigger")] public string Trigger { get; set; } = "";
    [JsonPropertyName("effects")] public List<EffectDef> Effects { get; set; } = new();
    [JsonPropertyName("loreKey")] public string? LoreKey { get; set; }
}

public sealed class PartArtDef
{
    [JsonPropertyName("shape")] public string Shape { get; set; } = "";
    [JsonPropertyName("palette")] public List<string>? Palette { get; set; }
    [JsonPropertyName("accent")] public string? Accent { get; set; }
}

public sealed class PartDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("slot")] public string Slot { get; set; } = "";
    [JsonPropertyName("class")] public string ClassId { get; set; } = "";
    [JsonPropertyName("rarity")] public string Rarity { get; set; } = "common";
    [JsonPropertyName("statMods")] public Dictionary<string, double> StatMods { get; set; } = new();
    [JsonPropertyName("cardId")] public string? CardId { get; set; }
    [JsonPropertyName("passiveId")] public string? PassiveId { get; set; }
    [JsonPropertyName("art")] public PartArtDef Art { get; set; } = new();
    [JsonPropertyName("loreKey")] public string? LoreKey { get; set; }
    [JsonPropertyName("placeholder")] public bool? Placeholder { get; set; }
}

public sealed class FrameDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("class")] public string ClassId { get; set; } = "";
    [JsonPropertyName("rarityFloor")] public string RarityFloor { get; set; } = "common";
    [JsonPropertyName("baseStats")] public Stats BaseStats { get; set; } = new();
    [JsonPropertyName("growth")] public Stats Growth { get; set; } = new();
    [JsonPropertyName("rig")] public string Rig { get; set; } = "";
    [JsonPropertyName("partPools")] public Dictionary<string, List<string>> PartPools { get; set; } = new();
    [JsonPropertyName("habitats")] public List<string> Habitats { get; set; } = new();
    [JsonPropertyName("loreKey")] public string? LoreKey { get; set; }
    [JsonPropertyName("placeholder")] public bool? Placeholder { get; set; }
}

public sealed class ClassDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("beats")] public string Beats { get; set; } = "";
    [JsonPropertyName("weakTo")] public string WeakTo { get; set; } = "";
    [JsonPropertyName("colorHex")] public string ColorHex { get; set; } = "#7dcfa6";
    [JsonPropertyName("iconShape")] public string IconShape { get; set; } = "";
    [JsonPropertyName("placeholder")] public bool? Placeholder { get; set; }
}

public sealed class ClassTable
{
    [JsonPropertyName("advantageMult")] public double AdvantageMult { get; set; } = 1.25;
    [JsonPropertyName("disadvantageMult")] public double DisadvantageMult { get; set; } = 0.8;
    [JsonPropertyName("sameClassMult")] public double SameClassMult { get; set; } = 1.1;
    [JsonPropertyName("classes")] public List<ClassDef> Classes { get; set; } = new();
}

public sealed class StatusDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("kind")] public string Kind { get; set; } = "buff";
    [JsonPropertyName("stacking")] public string Stacking { get; set; } = "refresh";
    [JsonPropertyName("defaultPotency")] public double DefaultPotency { get; set; }
    [JsonPropertyName("placeholder")] public bool? Placeholder { get; set; }
}

public sealed class Genome
{
    [JsonPropertyName("frameId")] public string FrameId { get; set; } = "";
    [JsonPropertyName("parts")] public Dictionary<string, string> Parts { get; set; } = new();
    [JsonPropertyName("palette")] public string Palette { get; set; } = "#7dcfa6";
    [JsonPropertyName("traitSeed")] public int? TraitSeed { get; set; }
}

public sealed class CreatureInstance
{
    [JsonPropertyName("uid")] public string Uid { get; set; } = "";
    [JsonPropertyName("genome")] public Genome Genome { get; set; } = new();
    [JsonPropertyName("nickname")] public string? Nickname { get; set; }
    [JsonPropertyName("level")] public int Level { get; set; } = 1;
    [JsonPropertyName("xp")] public int Xp { get; set; }
    [JsonPropertyName("stars")] public int Stars { get; set; } = 1;
    [JsonPropertyName("bond")] public int Bond { get; set; }
    [JsonPropertyName("fusedCount")] public int FusedCount { get; set; }
    [JsonPropertyName("acquiredFrom")] public string AcquiredFrom { get; set; } = "starter";
}

public sealed class MetaDoc
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; }
    [JsonPropertyName("placeholder")] public bool Placeholder { get; set; }
    [JsonPropertyName("placeholderKeys")] public List<string> PlaceholderKeys { get; set; } = new();
}

public sealed class WorldDoc
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; }
    [JsonPropertyName("year")] public int Year { get; set; }
    [JsonPropertyName("techParadigm")] public string TechParadigm { get; set; } = "";
    [JsonPropertyName("settingKind")] public string SettingKind { get; set; } = "";
    [JsonPropertyName("creatureOrigin")] public string CreatureOrigin { get; set; } = "";
    [JsonPropertyName("conscription")] public bool Conscription { get; set; }
    [JsonPropertyName("catastrophe")] public string Catastrophe { get; set; } = "";
    [JsonPropertyName("openingHook")] public string OpeningHook { get; set; } = "";
}

public sealed class ClassLoreEntry
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("theme")] public string Theme { get; set; } = "";
    [JsonPropertyName("loreKey")] public string LoreKey { get; set; } = "";
}

public sealed class CreaturesLoreDoc
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; }
    [JsonPropertyName("tag")] public string Tag { get; set; } = "";
    [JsonPropertyName("classes")] public Dictionary<string, ClassLoreEntry> Classes { get; set; } = new();
}
