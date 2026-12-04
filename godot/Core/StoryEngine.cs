#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class QuestStepDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("objectiveKey")] public string ObjectiveKey { get; set; } = "";
    [JsonPropertyName("requiredFlags")] public List<string> RequiredFlags { get; set; } = new();
    [JsonPropertyName("requiredCounters")] public Dictionary<string, int> RequiredCounters { get; set; } = new();
    [JsonPropertyName("setFlagsOnComplete")] public List<string> SetFlagsOnComplete { get; set; } = new();
    [JsonPropertyName("rewardCoins")] public int RewardCoins { get; set; }
    [JsonPropertyName("rewardSigils")] public int RewardSigils { get; set; }
}

public sealed class QuestDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("chapter")] public int Chapter { get; set; } = 1;
    [JsonPropertyName("titleKey")] public string TitleKey { get; set; } = "";
    [JsonPropertyName("summaryKey")] public string SummaryKey { get; set; } = "";
    [JsonPropertyName("requiresFlags")] public List<string> RequiresFlags { get; set; } = new();
    [JsonPropertyName("steps")] public List<QuestStepDef> Steps { get; set; } = new();
    [JsonPropertyName("completeFlag")] public string CompleteFlag { get; set; } = "";
    [JsonPropertyName("rewardCoins")] public int RewardCoins { get; set; }
    [JsonPropertyName("rewardSigils")] public int RewardSigils { get; set; }
}

public sealed class QuestCatalog
{
    [JsonPropertyName("canonVersion")] public int CanonVersion { get; set; } = 10;
    [JsonPropertyName("quests")] public List<QuestDef> Quests { get; set; } = new();
}

public sealed class DialogueChoiceGraphDef
{
    [JsonPropertyName("textKey")] public string TextKey { get; set; } = "";
    [JsonPropertyName("nextNodeId")] public string? NextNodeId { get; set; }
    [JsonPropertyName("requiresFlags")] public List<string> RequiresFlags { get; set; } = new();
    [JsonPropertyName("forbiddenFlags")] public List<string> ForbiddenFlags { get; set; } = new();
    [JsonPropertyName("setFlags")] public List<string> SetFlags { get; set; } = new();
    [JsonPropertyName("incCounters")] public Dictionary<string, int> IncCounters { get; set; } = new();
    [JsonPropertyName("triggerCutsceneId")] public string? TriggerCutsceneId { get; set; }
}

public sealed class DialogueNodeDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("speakerKey")] public string SpeakerKey { get; set; } = "";
    [JsonPropertyName("textKey")] public string TextKey { get; set; } = "";
    [JsonPropertyName("setFlags")] public List<string> SetFlags { get; set; } = new();
    [JsonPropertyName("incCounters")] public Dictionary<string, int> IncCounters { get; set; } = new();
    [JsonPropertyName("triggerCutsceneId")] public string? TriggerCutsceneId { get; set; }
    [JsonPropertyName("choices")] public List<DialogueChoiceGraphDef> Choices { get; set; } = new();
}

public sealed class DialogueGraphDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("npcId")] public string NpcId { get; set; } = "";
    [JsonPropertyName("entryNodeId")] public string EntryNodeId { get; set; } = "";
    [JsonPropertyName("nodes")] public List<DialogueNodeDef> Nodes { get; set; } = new();
}

public sealed class DialogueCatalog
{
    [JsonPropertyName("graphs")] public List<DialogueGraphDef> Graphs { get; set; } = new();
}

public sealed class CutsceneBeatDef
{
    [JsonPropertyName("speakerKey")] public string SpeakerKey { get; set; } = "";
    [JsonPropertyName("textKey")] public string TextKey { get; set; } = "";
    [JsonPropertyName("musicCue")] public string MusicCue { get; set; } = "";
    [JsonPropertyName("cameraOffsetX")] public float CameraOffsetX { get; set; }
    [JsonPropertyName("cameraOffsetY")] public float CameraOffsetY { get; set; }
    [JsonPropertyName("cameraOffsetZ")] public float CameraOffsetZ { get; set; }
    [JsonPropertyName("durationSec")] public float DurationSec { get; set; } = 3.0f;
}

public sealed class CutsceneDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("triggerFlag")] public string TriggerFlag { get; set; } = "";
    [JsonPropertyName("seenFlag")] public string SeenFlag { get; set; } = "";
    [JsonPropertyName("beats")] public List<CutsceneBeatDef> Beats { get; set; } = new();
}

public sealed class CutsceneCatalog
{
    [JsonPropertyName("cutscenes")] public List<CutsceneDef> Cutscenes { get; set; } = new();
}

public sealed record QuestJournalEntry(
    string QuestId,
    string TitleKey,
    string SummaryKey,
    string Status,
    int CurrentStepIndex,
    int TotalSteps,
    string CurrentObjectiveKey);

public sealed class StoryBundle
{
    public List<QuestDef> Quests { get; } = new();
    public List<DialogueGraphDef> Dialogues { get; } = new();
    public List<CutsceneDef> Cutscenes { get; } = new();
}

public static class StoryLoader
{
    public static StoryBundle LoadAll(string dataDir)
    {
        var bundle = new StoryBundle();
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        string questsDir = Path.Combine(dataDir, "story", "quests");
        if (Directory.Exists(questsDir))
        {
            foreach (string file in Directory.GetFiles(questsDir, "*.json").OrderBy(f => f))
            {
                QuestCatalog? cat = JsonSerializer.Deserialize<QuestCatalog>(File.ReadAllText(file), opts);
                if (cat?.Quests != null) bundle.Quests.AddRange(cat.Quests);
            }
        }

        string dlgDir = Path.Combine(dataDir, "story", "dialogue");
        if (Directory.Exists(dlgDir))
        {
            foreach (string file in Directory.GetFiles(dlgDir, "*.json").OrderBy(f => f))
            {
                DialogueCatalog? cat = JsonSerializer.Deserialize<DialogueCatalog>(File.ReadAllText(file), opts);
                if (cat?.Graphs != null) bundle.Dialogues.AddRange(cat.Graphs);
            }
        }

        string csDir = Path.Combine(dataDir, "story", "cutscenes");
        if (Directory.Exists(csDir))
        {
            foreach (string file in Directory.GetFiles(csDir, "*.json").OrderBy(f => f))
            {
                CutsceneCatalog? cat = JsonSerializer.Deserialize<CutsceneCatalog>(File.ReadAllText(file), opts);
                if (cat?.Cutscenes != null) bundle.Cutscenes.AddRange(cat.Cutscenes);
            }
        }

        return bundle;
    }
}

public static class QuestEngine
{
    public static bool HasFlag(SaveFile save, string flag) =>
        !string.IsNullOrEmpty(flag) && save.Flags.TryGetValue(flag, out bool v) && v;

    public static int GetCounter(SaveFile save, string key) =>
        !string.IsNullOrEmpty(key) && save.Counters.TryGetValue(key, out int v) ? v : 0;

    public static bool IsStepComplete(SaveFile save, QuestStepDef step)
    {
        foreach (string f in step.RequiredFlags)
        {
            if (!HasFlag(save, f)) return false;
        }
        foreach (var kv in step.RequiredCounters)
        {
            if (GetCounter(save, kv.Key) < kv.Value) return false;
        }
        return true;
    }

    public static List<QuestJournalEntry> SyncQuests(SaveFile save, StoryBundle bundle)
    {
        var entries = new List<QuestJournalEntry>();
        foreach (QuestDef q in bundle.Quests)
        {
            bool unlocked = q.RequiresFlags.All(f => HasFlag(save, f));
            if (!unlocked) continue;

            int activeIdx = 0;
            while (activeIdx < q.Steps.Count)
            {
                QuestStepDef step = q.Steps[activeIdx];
                if (!IsStepComplete(save, step)) break;

                foreach (string setFlag in step.SetFlagsOnComplete)
                    save.Flags[setFlag] = true;

                string stepRewardKey = $"quest_reward_{q.Id}_{step.Id}";
                if (!HasFlag(save, stepRewardKey))
                {
                    save.Flags[stepRewardKey] = true;
                    save.Currencies.Coins += step.RewardCoins;
                    save.Currencies.Sigils += step.RewardSigils;
                }
                activeIdx++;
            }

            bool completed = q.Steps.Count > 0 && activeIdx >= q.Steps.Count;
            if (completed)
            {
                if (!string.IsNullOrEmpty(q.CompleteFlag))
                    save.Flags[q.CompleteFlag] = true;

                string questRewardKey = $"quest_reward_{q.Id}";
                if (!HasFlag(save, questRewardKey))
                {
                    save.Flags[questRewardKey] = true;
                    save.Currencies.Coins += q.RewardCoins;
                    save.Currencies.Sigils += q.RewardSigils;
                }
            }

            string objKey = completed
                ? (q.Steps.Count > 0 ? q.Steps[^1].ObjectiveKey : q.SummaryKey)
                : q.Steps[activeIdx].ObjectiveKey;

            entries.Add(new QuestJournalEntry(
                q.Id,
                q.TitleKey,
                q.SummaryKey,
                completed ? "completed" : "active",
                Math.Min(activeIdx + 1, q.Steps.Count),
                q.Steps.Count,
                objKey));
        }
        return entries;
    }
}

public static class DialogueEngine
{
    public static DialogueGraphDef? GetGraphForNpc(StoryBundle bundle, string npcId) =>
        bundle.Dialogues.FirstOrDefault(g => string.Equals(g.NpcId, npcId, StringComparison.Ordinal));

    public static DialogueGraphDef? GetGraphById(StoryBundle bundle, string graphId) =>
        bundle.Dialogues.FirstOrDefault(g => string.Equals(g.Id, graphId, StringComparison.Ordinal));

    public static DialogueNodeDef? GetNode(DialogueGraphDef graph, string nodeId) =>
        graph.Nodes.FirstOrDefault(n => string.Equals(n.Id, nodeId, StringComparison.Ordinal));

    public static void ApplyNodeEffects(SaveFile save, DialogueNodeDef node)
    {
        foreach (string f in node.SetFlags)
            save.Flags[f] = true;
        foreach (var kv in node.IncCounters)
            save.Counters[kv.Key] = QuestEngine.GetCounter(save, kv.Key) + kv.Value;
    }

    public static List<DialogueChoiceGraphDef> GetAvailableChoices(SaveFile save, DialogueNodeDef node)
    {
        var result = new List<DialogueChoiceGraphDef>();
        foreach (DialogueChoiceGraphDef c in node.Choices)
        {
            if (c.RequiresFlags.Any(f => !QuestEngine.HasFlag(save, f))) continue;
            if (c.ForbiddenFlags.Any(f => QuestEngine.HasFlag(save, f))) continue;
            result.Add(c);
        }
        return result;
    }

    public static (DialogueNodeDef? NextNode, string? CutsceneId) SelectChoice(
        SaveFile save, DialogueGraphDef graph, DialogueChoiceGraphDef choice)
    {
        foreach (string f in choice.SetFlags)
            save.Flags[f] = true;
        foreach (var kv in choice.IncCounters)
            save.Counters[kv.Key] = QuestEngine.GetCounter(save, kv.Key) + kv.Value;

        DialogueNodeDef? next = string.IsNullOrEmpty(choice.NextNodeId) ? null : GetNode(graph, choice.NextNodeId);
        string? cs = choice.TriggerCutsceneId;
        if (next != null)
        {
            ApplyNodeEffects(save, next);
            if (string.IsNullOrEmpty(cs)) cs = next.TriggerCutsceneId;
        }
        return (next, cs);
    }
}

public static class CutsceneEngine
{
    public static CutsceneDef? FindPendingCutscene(SaveFile save, StoryBundle bundle)
    {
        foreach (CutsceneDef cs in bundle.Cutscenes)
        {
            if (QuestEngine.HasFlag(save, cs.SeenFlag)) continue;
            if (string.IsNullOrEmpty(cs.TriggerFlag) || QuestEngine.HasFlag(save, cs.TriggerFlag))
                return cs;
        }
        return null;
    }

    public static CutsceneDef? GetCutsceneById(StoryBundle bundle, string id) =>
        bundle.Cutscenes.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.Ordinal));

    public static void MarkSeen(SaveFile save, CutsceneDef cs)
    {
        if (!string.IsNullOrEmpty(cs.SeenFlag))
            save.Flags[cs.SeenFlag] = true;
    }
}

public static class StoryValidator
{
    private const int MaxVoiceChars = 140;

    public static void ValidateAll(
        StoryBundle bundle,
        IReadOnlyDictionary<string, string> strings,
        Dictionary<string, WorldMapDef> maps)
    {
        void RequireKey(string key, string ctx, bool checkVoiceLen = false)
        {
            if (string.IsNullOrEmpty(key) || !strings.TryGetValue(key, out string? val))
                throw new InvalidDataException($"Missing string key '{key}' in {ctx}");
            if (checkVoiceLen && val.Length > MaxVoiceChars)
                throw new InvalidDataException($"Voice limit (>140 chars) exceeded for '{key}' ({val.Length} chars)");
        }

        var producedFlags = new HashSet<string>(StringComparer.Ordinal);
        var producedCounters = new HashSet<string>(StringComparer.Ordinal) { "ch1_ridge_actions" };

        foreach (WorldMapDef m in maps.Values)
        {
            foreach (WorldNpcDef npc in m.Npcs)
                foreach (DialogueChoiceDef c in npc.Choices)
                    if (!string.IsNullOrEmpty(c.FlagKey)) producedFlags.Add(c.FlagKey);
            if (m.TrialBoss != null && !string.IsNullOrEmpty(m.TrialBoss.ClearFlag))
                producedFlags.Add(m.TrialBoss.ClearFlag);
        }

        foreach (DialogueGraphDef g in bundle.Dialogues)
        {
            var nodeMap = g.Nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);
            if (!nodeMap.ContainsKey(g.EntryNodeId))
                throw new InvalidDataException($"Dialogue graph '{g.Id}' entryNodeId '{g.EntryNodeId}' not found");

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            queue.Enqueue(g.EntryNodeId);
            visited.Add(g.EntryNodeId);
            bool hasExit = false;

            while (queue.Count > 0)
            {
                DialogueNodeDef n = nodeMap[queue.Dequeue()];
                RequireKey(n.SpeakerKey, $"dialogue:{g.Id}:{n.Id}");
                RequireKey(n.TextKey, $"dialogue:{g.Id}:{n.Id}", checkVoiceLen: true);
                foreach (string f in n.SetFlags) producedFlags.Add(f);
                foreach (string c in n.IncCounters.Keys) producedCounters.Add(c);

                if (n.Choices.Count == 0) hasExit = true;
                foreach (DialogueChoiceGraphDef ch in n.Choices)
                {
                    RequireKey(ch.TextKey, $"dialogue:{g.Id}:{n.Id}:choice", checkVoiceLen: true);
                    foreach (string f in ch.SetFlags) producedFlags.Add(f);
                    foreach (string c in ch.IncCounters.Keys) producedCounters.Add(c);
                    if (string.IsNullOrEmpty(ch.NextNodeId))
                    {
                        hasExit = true;
                    }
                    else
                    {
                        if (!nodeMap.ContainsKey(ch.NextNodeId))
                            throw new InvalidDataException($"Dialogue '{g.Id}' node '{n.Id}' points to missing nextNodeId '{ch.NextNodeId}'");
                        if (visited.Add(ch.NextNodeId))
                            queue.Enqueue(ch.NextNodeId);
                    }
                }
            }

            if (visited.Count != g.Nodes.Count)
                throw new InvalidDataException($"Dialogue '{g.Id}' has unreachable nodes ({visited.Count}/{g.Nodes.Count} reachable)");
            if (!hasExit)
                throw new InvalidDataException($"Dialogue '{g.Id}' has no exit path");
        }

        foreach (CutsceneDef cs in bundle.Cutscenes)
        {
            if (!string.IsNullOrEmpty(cs.SeenFlag)) producedFlags.Add(cs.SeenFlag);
            if (cs.Beats.Count == 0)
                throw new InvalidDataException($"Cutscene '{cs.Id}' has no beats");
            foreach (CutsceneBeatDef b in cs.Beats)
            {
                RequireKey(b.SpeakerKey, $"cutscene:{cs.Id}");
                RequireKey(b.TextKey, $"cutscene:{cs.Id}", checkVoiceLen: true);
            }
        }

        foreach (QuestDef q in bundle.Quests)
        {
            RequireKey(q.TitleKey, $"quest:{q.Id}");
            RequireKey(q.SummaryKey, $"quest:{q.Id}");
            if (!string.IsNullOrEmpty(q.CompleteFlag)) producedFlags.Add(q.CompleteFlag);
            foreach (QuestStepDef s in q.Steps)
            {
                RequireKey(s.ObjectiveKey, $"quest:{q.Id}:{s.Id}");
                foreach (string f in s.SetFlagsOnComplete) producedFlags.Add(f);
            }
        }

        foreach (QuestDef q in bundle.Quests)
        {
            foreach (string rf in q.RequiresFlags)
                if (!producedFlags.Contains(rf))
                    throw new InvalidDataException($"Quest '{q.Id}' requires unproduced flag '{rf}'");
            foreach (QuestStepDef s in q.Steps)
            {
                foreach (string rf in s.RequiredFlags)
                    if (!producedFlags.Contains(rf))
                        throw new InvalidDataException($"Quest '{q.Id}' step '{s.Id}' requires unproduced flag '{rf}'");
                foreach (string rc in s.RequiredCounters.Keys)
                    if (!producedCounters.Contains(rc))
                        throw new InvalidDataException($"Quest '{q.Id}' step '{s.Id}' requires unproduced counter '{rc}'");
            }
        }
    }
}
