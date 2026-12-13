#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Autoload singleton indexing all 9 CreatureClassData (6 Basic + 3 Rare), 23 BodyData, 216 PartData,
/// and 54 Pure CreatureGenomeResource archetypes from res://Data/.
/// </summary>
public partial class CreatureRegistry : Node
{
    public static CreatureRegistry? Instance { get; private set; }

    [Export] public bool PreferPixelStyle { get; set; } = false;

    private static readonly (PartData.PartSlot Slot, string Folder)[] SlotFolders =
    {
        (PartData.PartSlot.Eyes, "eyes"),
        (PartData.PartSlot.Ears, "ears"),
        (PartData.PartSlot.Mouth, "mouth"),
        (PartData.PartSlot.Horn, "horn"),
        (PartData.PartSlot.Back, "back"),
        (PartData.PartSlot.Tail, "tail"),
    };

    private readonly Dictionary<string, CreatureClassData> _classesById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BodyData> _bodiesById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PartData> _partsById = new(StringComparer.Ordinal);
    private readonly Dictionary<PartData.PartSlot, List<PartData>> _partsBySlot = new();
    private readonly Dictionary<string, CreatureGenomeResource> _purePresetsById = new(StringComparer.Ordinal);
    private bool _loaded;

    public IReadOnlyDictionary<string, CreatureClassData> ClassesById => _classesById;
    public IReadOnlyDictionary<string, BodyData> BodiesById => _bodiesById;
    public IReadOnlyDictionary<string, PartData> PartsById => _partsById;
    public IReadOnlyDictionary<string, CreatureGenomeResource> PurePresetsById => _purePresetsById;

    public override void _EnterTree()
    {
        Instance = this;
        EnsureLoaded();
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public void SetStylePack(bool preferPixelStyle)
    {
        if (PreferPixelStyle == preferPixelStyle && _loaded) return;
        PreferPixelStyle = preferPixelStyle;
        _loaded = false;
        _bodiesById.Clear();
        _partsById.Clear();
        _partsBySlot.Clear();
        _purePresetsById.Clear();
        EnsureLoaded();
    }

    public void EnsureLoaded()
    {
        if (_loaded) return;

        string dataRoot = PreferPixelStyle ? "res://Data/pixel_style" : "res://Data";

        foreach (ClassSpec spec in ClassCatalog.All)
        {
            _classesById[spec.ClassId] = CreatureClassData.FromSpec(spec);
        }

        for (int b = 1; b <= 23; b++)
        {
            string bodyId = $"body_{b:D2}";
            string path = $"{dataRoot}/bodies/{bodyId}.tres";
            if (!ResourceLoader.Exists(path))
                path = $"res://Data/bodies/{bodyId}.tres";
            BodyData? body = ResourceLoader.Load<BodyData>(path);
            if (body == null)
                throw new InvalidOperationException($"CreatureRegistry failed to load {path}");
            body.BodyTexture ??= BeanLoadoutMapper.LoadBodyTexture(body.BodyId);
            _bodiesById[body.BodyId] = body;
        }

        foreach (var (slot, folder) in SlotFolders)
        {
            var list = new List<PartData>(36);
            for (int c = 1; c <= 6; c++)
            {
                for (int v = 1; v <= 6; v++)
                {
                    string partId = $"{folder}_c{c:D2}_v{v:D2}";
                    string path = $"{dataRoot}/parts/{folder}/{partId}.tres";
                    if (!ResourceLoader.Exists(path))
                        path = $"res://Data/parts/{folder}/{partId}.tres";
                    PartData? part = ResourceLoader.Load<PartData>(path);
                    if (part == null)
                        throw new InvalidOperationException($"CreatureRegistry failed to load {path}");
                    part.PartTexture ??= BeanLoadoutMapper.LoadPartTexture(part.PartId);
                    _partsById[part.PartId] = part;
                    list.Add(part);
                }
            }
            _partsBySlot[slot] = list;
        }

        for (int p = 1; p <= 54; p++)
        {
            string pureId = $"pure_{p:D2}";
            string path = $"res://Data/presets/{pureId}.tres";
            CreatureGenomeResource? preset = ResourceLoader.Load<CreatureGenomeResource>(path);
            if (preset == null)
                throw new InvalidOperationException($"CreatureRegistry failed to load {path}");
            HydrateGenome(preset);
            _purePresetsById[pureId] = preset;
        }

        _loaded = true;
    }

    public CreatureClassData GetClass(string classId)
    {
        EnsureLoaded();
        return _classesById[classId];
    }

    public BodyData GetBody(string bodyId)
    {
        EnsureLoaded();
        return _bodiesById[bodyId];
    }

    public PartData GetPart(string partId)
    {
        EnsureLoaded();
        return _partsById[partId];
    }

    public IReadOnlyList<PartData> GetPartsForSlot(PartData.PartSlot slot)
    {
        EnsureLoaded();
        return _partsBySlot[slot];
    }

    public CreatureGenomeResource GetPurePreset(string pureId)
    {
        EnsureLoaded();
        return _purePresetsById[pureId];
    }

    public PartCardStats GetPartCardStats(string partId)
    {
        PartData p = GetPart(partId);
        return new PartCardStats(
            PartId: p.PartId,
            Slot: (PartSlotKind)(int)p.Slot,
            OriginClass: p.OriginClass,
            Damage: p.CardDamage,
            Shield: p.CardShield,
            EnergyCost: p.EnergyCost,
            EffectTrigger: p.EffectTrigger,
            ClassInteractionTag: p.ClassInteractionTag);
    }

    /// <summary>
    /// Resolves CreatureClass, Body, DominantParts, Recessive1Parts, and Recessive2Parts
    /// from the 8 Mendelian GeneLocusResource fields so the genome is immediately renderable.
    /// </summary>
    public CreatureGenomeResource HydrateGenome(CreatureGenomeResource genome)
    {
        if (genome.CreatureClassLocus != null && _classesById.TryGetValue(genome.CreatureClassLocus.Dominant, out var cls))
            genome.CreatureClass = cls;
        if (genome.BodyLocus != null && _bodiesById.TryGetValue(genome.BodyLocus.Dominant, out var body))
            genome.Body = body;

        foreach (var (slot, _) in SlotFolders)
        {
            GeneLocusResource? locus = genome.GetPartLocus(slot);
            if (locus == null) continue;
            if (_partsById.TryGetValue(locus.Dominant, out var dPart))
                genome.DominantParts[slot] = dPart;
            if (_partsById.TryGetValue(locus.Recessive1, out var r1Part))
                genome.Recessive1Parts[slot] = r1Part;
            if (_partsById.TryGetValue(locus.Recessive2, out var r2Part))
                genome.Recessive2Parts[slot] = r2Part;
        }
        return genome;
    }
}
