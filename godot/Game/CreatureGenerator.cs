#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Procedural creature assembler, deterministic randomizer, and battle deck compiler
/// backed by CreatureRegistry and ModularCreatureGenerator.
/// </summary>
public static class CreatureGenerator
{
    public static CreatureGenomeResource GenerateRandomCreature(
        Godot.Collections.Dictionary? options = null,
        string? seed = null,
        CreatureRegistry? registry = null)
    {
        CreatureRegistry reg = registry ?? CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload is not initialized.");
        reg.EnsureLoaded();

        RandomizerOptions parsed = ParseOptions(options);
        RngStream rng = RngStream.Create(string.IsNullOrWhiteSpace(seed) ? "creature_gen_default" : seed);
        ModularGenomeData core = ModularCreatureGenerator.GenerateRandomGenome(rng, parsed);
        CreatureGenomeResource res = CreatureGenomeResource.FromCoreGenome(core);
        return reg.HydrateGenome(res);
    }

    public static IReadOnlyList<CompiledDeckCard> CompileBattleDeck(
        CreatureGenomeResource genome,
        CreatureRegistry? registry = null)
    {
        CreatureRegistry reg = registry ?? CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload is not initialized.");
        reg.EnsureLoaded();
        return ModularCreatureGenerator.CompileBattleDeck(genome.ToCoreGenome(), reg.GetPartCardStats);
    }

    public static void MountGenomeWithHarmony(
        ModularCreature3D rig,
        CreatureGenomeResource genome,
        CreatureRegistry? registry = null)
    {
        CreatureRegistry reg = registry ?? CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload is not initialized.");
        reg.EnsureLoaded();
        reg.HydrateGenome(genome);
        rig.LoadGenome(genome);

        if (genome.CreatureClass == null) return;
        var harmony = (ColorHarmonyKind)genome.ColorHarmonyMode;
        rig.ApplyColorHarmony(genome.CreatureClass, harmony, genome.DominantParts, reg);
    }

    private static RandomizerOptions ParseOptions(Godot.Collections.Dictionary? dict)
    {
        if (dict == null || dict.Count == 0)
            return new RandomizerOptions();

        GenomeRollMode mode = GenomeRollMode.WeightedClass;
        if (dict.TryGetValue("roll_mode", out Variant modeVar))
        {
            if (modeVar.VariantType == Variant.Type.Int)
            {
                mode = (GenomeRollMode)Math.Clamp(modeVar.AsInt32(), 0, 2);
            }
            else if (modeVar.VariantType == Variant.Type.String)
            {
                mode = modeVar.AsString().ToLowerInvariant() switch
                {
                    "pure_class" or "pure" => GenomeRollMode.PureClass,
                    "full_hybrid" or "hybrid" => GenomeRollMode.FullHybrid,
                    _ => GenomeRollMode.WeightedClass,
                };
            }
        }

        string? forcedClass = dict.TryGetValue("forced_class_id", out Variant clsVar) ? clsVar.AsString() : null;
        string? forcedBody = dict.TryGetValue("forced_body_id", out Variant bodyVar) ? bodyVar.AsString() : null;
        double affinity = dict.TryGetValue("class_affinity_weight", out Variant wVar) ? wVar.AsDouble() : 0.72;
        string? genomeId = dict.TryGetValue("genome_id", out Variant idVar) ? idVar.AsString() : null;

        ColorHarmonyKind harmony = ColorHarmonyKind.ClassUnified;
        if (dict.TryGetValue("color_harmony", out Variant hVar))
        {
            harmony = hVar.VariantType == Variant.Type.Int
                ? (ColorHarmonyKind)Math.Clamp(hVar.AsInt32(), 0, 2)
                : hVar.AsString().ToLowerInvariant() switch
                {
                    "accent_preserved" => ColorHarmonyKind.AccentPreserved,
                    "split_complement" => ColorHarmonyKind.SplitComplement,
                    _ => ColorHarmonyKind.ClassUnified,
                };
        }

        return new RandomizerOptions(
            RollMode: mode,
            ForcedClassId: string.IsNullOrWhiteSpace(forcedClass) ? null : forcedClass,
            ForcedBodyId: string.IsNullOrWhiteSpace(forcedBody) ? null : forcedBody,
            ClassAffinityWeight: affinity,
            ColorHarmony: harmony,
            GenomeId: string.IsNullOrWhiteSpace(genomeId) ? null : genomeId);
    }
}
