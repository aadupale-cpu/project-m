#nullable enable
using Godot;
using ProjectMenagerie.Core;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Godot 4 C# facade over BreedingEngineCore: breeds two CreatureGenomeResource parents,
/// calculates exact pre-breed outcome percentages, and mounts offspring directly onto ModularCreature3D.tscn.
/// </summary>
public static class BreedingEngine
{
    public static CreatureGenomeResource BreedCreatures(
        CreatureGenomeResource parentA,
        CreatureGenomeResource parentB,
        string? seed = null,
        CreatureRegistry? registry = null)
    {
        CreatureRegistry reg = registry ?? CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload is not initialized.");
        reg.EnsureLoaded();

        RngStream rng = RngStream.Create(string.IsNullOrWhiteSpace(seed) ? "breed_default" : seed);
        ModularGenomeData offspringCore = BreedingEngineCore.BreedCreatures(
            parentA.ToCoreGenome(),
            parentB.ToCoreGenome(),
            rng);

        CreatureGenomeResource offspring = CreatureGenomeResource.FromCoreGenome(offspringCore);
        return reg.HydrateGenome(offspring);
    }

    /// <summary>
    /// Returns a Godot Dictionary mapping each of the 8 locus names ("creature_class", "body",
    /// "eyes", "ears", "mouth", "horn", "back", "tail") to a Dictionary of { allele_id: exact_percent }.
    /// </summary>
    public static Godot.Collections.Dictionary CalculateBreedingProbabilities(
        CreatureGenomeResource parentA,
        CreatureGenomeResource parentB)
    {
        BreedingProbabilityReport report = BreedingEngineCore.CalculateBreedingProbabilities(
            parentA.ToCoreGenome(),
            parentB.ToCoreGenome());

        var result = new Godot.Collections.Dictionary();
        foreach (var kv in report.ByLocus)
        {
            var locusDict = new Godot.Collections.Dictionary();
            foreach (AlleleOutcomeProbability item in kv.Value)
            {
                locusDict[item.AlleleId] = item.DominantPercent;
            }
            result[kv.Key] = locusDict;
        }
        return result;
    }

    /// <summary>
    /// Breeds two parents, mounts the offspring directly onto ModularCreature3D.tscn with cohesive
    /// color harmony, and compiles its 6-card battle deck immediately.
    /// </summary>
    public static (CreatureGenomeResource Offspring, IReadOnlyList<CompiledDeckCard> Deck) BreedAndMount(
        ModularCreature3D rig,
        CreatureGenomeResource parentA,
        CreatureGenomeResource parentB,
        string? seed = null,
        CreatureRegistry? registry = null)
    {
        CreatureRegistry reg = registry ?? CreatureRegistry.Instance
            ?? throw new InvalidOperationException("CreatureRegistry autoload is not initialized.");
        CreatureGenomeResource offspring = BreedCreatures(parentA, parentB, seed, reg);
        CreatureGenerator.MountGenomeWithHarmony(rig, offspring, reg);
        IReadOnlyList<CompiledDeckCard> deck = CreatureGenerator.CompileBattleDeck(offspring, reg);
        return (offspring, deck);
    }
}
