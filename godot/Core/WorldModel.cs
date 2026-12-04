#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectMenagerie.Core;

public sealed class WorldPortalDef
{
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
    [JsonPropertyName("targetMap")] public string TargetMap { get; set; } = "";
    [JsonPropertyName("targetX")] public int TargetX { get; set; }
    [JsonPropertyName("targetY")] public int TargetY { get; set; }
    [JsonPropertyName("label")] public string Label { get; set; } = "";
}

public sealed class DialogueChoiceDef
{
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("flagKey")] public string FlagKey { get; set; } = "";
    [JsonPropertyName("reply")] public string Reply { get; set; } = "";
}

public sealed class WorldNpcDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
    [JsonPropertyName("greeting")] public string Greeting { get; set; } = "";
    [JsonPropertyName("choices")] public List<DialogueChoiceDef> Choices { get; set; } = new();
}

public sealed class WorldShrineDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("bannerId")] public string BannerId { get; set; } = "standard";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
}

public sealed class WorldResourceNodeDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = "coins";
    [JsonPropertyName("amount")] public int Amount { get; set; } = 25;
}

public sealed class WildSpawnDef
{
    [JsonPropertyName("uid")] public string Uid { get; set; } = "";
    [JsonPropertyName("frameId")] public string FrameId { get; set; } = "";
    [JsonPropertyName("level")] public int Level { get; set; } = 3;
    [JsonPropertyName("rarity")] public string Rarity { get; set; } = "common";
    [JsonPropertyName("temperament")] public string Temperament { get; set; } = "wander";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
}

public sealed class TrialBossDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
    [JsonPropertyName("frameIds")] public List<string> FrameIds { get; set; } = new();
    [JsonPropertyName("rewardCoins")] public int RewardCoins { get; set; } = 100;
    [JsonPropertyName("rewardSigils")] public int RewardSigils { get; set; } = 5;
    [JsonPropertyName("clearFlag")] public string ClearFlag { get; set; } = "trial_1_cleared";
}

public sealed class WorldMapDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("regionName")] public string RegionName { get; set; } = "";
    [JsonPropertyName("width")] public int Width { get; set; }
    [JsonPropertyName("height")] public int Height { get; set; }
    [JsonPropertyName("rows")] public List<string> Rows { get; set; } = new();
    [JsonPropertyName("spawnX")] public int SpawnX { get; set; }
    [JsonPropertyName("spawnY")] public int SpawnY { get; set; }
    [JsonPropertyName("portals")] public List<WorldPortalDef> Portals { get; set; } = new();
    [JsonPropertyName("npcs")] public List<WorldNpcDef> Npcs { get; set; } = new();
    [JsonPropertyName("shrines")] public List<WorldShrineDef> Shrines { get; set; } = new();
    [JsonPropertyName("resourceNodes")] public List<WorldResourceNodeDef> ResourceNodes { get; set; } = new();
    [JsonPropertyName("wildSpawns")] public List<WildSpawnDef> WildSpawns { get; set; } = new();
    [JsonPropertyName("trialBoss")] public TrialBossDef? TrialBoss { get; set; }
}

public sealed class WildEntityState
{
    public string Uid { get; set; } = "";
    public string FrameId { get; set; } = "";
    public int Level { get; set; }
    public string Rarity { get; set; } = "common";
    public string Temperament { get; set; } = "wander";
    public int X { get; set; }
    public int Y { get; set; }
    public bool Defeated { get; set; }
}

public sealed record MoveResult(
    bool Moved,
    WorldPortalDef? PortalTriggered,
    WildEntityState? EncounteredWild);

public sealed record WorldInteraction(
    string Kind, // "npc", "shrine", "node", "boss"
    WorldNpcDef? Npc = null,
    WorldShrineDef? Shrine = null,
    WorldResourceNodeDef? Node = null,
    TrialBossDef? Boss = null);

public static class WorldValidator
{
    private static readonly HashSet<char> WalkableChars = new() { '.', ',', 'g', 'r', 'S', 'P', 'B', 'N' };

    public static bool IsTileWalkable(WorldMapDef map, int x, int y)
    {
        if (x < 0 || y < 0 || y >= map.Rows.Count || x >= map.Rows[y].Length)
            return false;
        return WalkableChars.Contains(map.Rows[y][x]);
    }

    public static Dictionary<string, WorldMapDef> LoadAndValidateAll(string worldDir)
    {
        if (!Directory.Exists(worldDir))
            throw new DirectoryNotFoundException($"Missing world directory: {worldDir}");

        var maps = new Dictionary<string, WorldMapDef>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(worldDir, "*.json").OrderBy(f => f))
        {
            WorldMapDef? m = JsonSerializer.Deserialize<WorldMapDef>(File.ReadAllText(file))
                ?? throw new InvalidDataException($"Failed to parse map {file}");
            if (m.Rows.Count != m.Height || m.Rows.Any(r => r.Length != m.Width))
                throw new InvalidDataException($"Map {m.Id} row dimensions mismatch {m.Width}x{m.Height}");
            if (!IsTileWalkable(m, m.SpawnX, m.SpawnY))
                throw new InvalidDataException($"Map {m.Id} spawn ({m.SpawnX},{m.SpawnY}) is not walkable");
            maps[m.Id] = m;
        }

        foreach (WorldMapDef m in maps.Values)
        {
            var reachable = BfsReachable(m, m.SpawnX, m.SpawnY);
            foreach (WorldPortalDef p in m.Portals)
            {
                if (!maps.TryGetValue(p.TargetMap, out WorldMapDef? target))
                    throw new InvalidDataException($"Map {m.Id} portal targets missing map {p.TargetMap}");
                if (!IsTileWalkable(target, p.TargetX, p.TargetY))
                    throw new InvalidDataException($"Map {m.Id} portal target ({p.TargetX},{p.TargetY}) in {p.TargetMap} not walkable");
                if (!reachable.Contains((p.X, p.Y)))
                    throw new InvalidDataException($"Map {m.Id} portal ({p.X},{p.Y}) unreachable from spawn");
            }
            foreach (WorldNpcDef npc in m.Npcs)
            {
                if (!IsTileWalkable(m, npc.X, npc.Y) || !reachable.Contains((npc.X, npc.Y)))
                    throw new InvalidDataException($"Map {m.Id} NPC {npc.Id} unreachable");
            }
            foreach (WorldShrineDef sh in m.Shrines)
            {
                if (!IsTileWalkable(m, sh.X, sh.Y) || !reachable.Contains((sh.X, sh.Y)))
                    throw new InvalidDataException($"Map {m.Id} Shrine {sh.Id} unreachable");
            }
            foreach (WorldResourceNodeDef node in m.ResourceNodes)
            {
                if (!IsTileWalkable(m, node.X, node.Y) || !reachable.Contains((node.X, node.Y)))
                    throw new InvalidDataException($"Map {m.Id} ResourceNode {node.Id} unreachable");
            }
            foreach (WildSpawnDef w in m.WildSpawns)
            {
                if (w.Rarity != "common" && w.Rarity != "uncommon")
                    throw new InvalidDataException($"Map {m.Id} wild {w.Uid} has illegal rarity {w.Rarity} (Common/Uncommon only)");
                if (!IsTileWalkable(m, w.X, w.Y) || !reachable.Contains((w.X, w.Y)))
                    throw new InvalidDataException($"Map {m.Id} wild {w.Uid} unreachable");
            }
            if (m.TrialBoss != null)
            {
                if (!IsTileWalkable(m, m.TrialBoss.X, m.TrialBoss.Y) || !reachable.Contains((m.TrialBoss.X, m.TrialBoss.Y)))
                    throw new InvalidDataException($"Map {m.Id} TrialBoss unreachable");
            }
        }
        return maps;
    }

    private static HashSet<(int, int)> BfsReachable(WorldMapDef m, int sx, int sy)
    {
        var seen = new HashSet<(int, int)>();
        var q = new Queue<(int X, int Y)>();
        seen.Add((sx, sy));
        q.Enqueue((sx, sy));
        while (q.Count > 0)
        {
            var (cx, cy) = q.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = cx + dx, ny = cy + dy;
                if (IsTileWalkable(m, nx, ny) && seen.Add((nx, ny)))
                    q.Enqueue((nx, ny));
            }
        }
        return seen;
    }
}

public static class WorldEngine
{
    public static List<WildEntityState> CreateWildStates(WorldMapDef map) =>
        map.WildSpawns.Select(w => new WildEntityState
        {
            Uid = w.Uid,
            FrameId = w.FrameId,
            Level = w.Level,
            Rarity = w.Rarity,
            Temperament = w.Temperament,
            X = w.X,
            Y = w.Y,
        }).ToList();

    public static MoveResult TryMove(WorldMapDef map, SaveFile save, List<WildEntityState> wilds, int dx, int dy)
    {
        if (dx == 1) save.Player.Facing = "right";
        else if (dx == -1) save.Player.Facing = "left";
        else if (dy == 1) save.Player.Facing = "down";
        else if (dy == -1) save.Player.Facing = "up";

        int nx = save.Player.X + dx;
        int ny = save.Player.Y + dy;
        if (!WorldValidator.IsTileWalkable(map, nx, ny))
            return new MoveResult(false, null, null);

        save.Player.X = nx;
        save.Player.Y = ny;

        WorldPortalDef? portal = map.Portals.FirstOrDefault(p => p.X == nx && p.Y == ny);
        if (portal != null)
        {
            save.Player.MapId = portal.TargetMap;
            save.Player.X = portal.TargetX;
            save.Player.Y = portal.TargetY;
            return new MoveResult(true, portal, null);
        }

        RngStream rng = RngStream.Deserialize(save.Rng.World);
        WildEntityState? hit = wilds.FirstOrDefault(w => !w.Defeated && w.X == nx && w.Y == ny);
        if (hit == null)
        {
            StepWilds(map, save, wilds, rng);
            hit = wilds.FirstOrDefault(w => !w.Defeated && w.X == nx && w.Y == ny);
        }
        save.Rng.World = rng.Serialize();
        return new MoveResult(true, null, hit);
    }

    private static void StepWilds(WorldMapDef map, SaveFile save, List<WildEntityState> wilds, RngStream rng)
    {
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (0, 0) };
        foreach (WildEntityState w in wilds)
        {
            if (w.Defeated) continue;
            int dist = Math.Abs(w.X - save.Player.X) + Math.Abs(w.Y - save.Player.Y);
            int mx = 0, my = 0;
            if (w.Temperament == "ambush" && dist <= 3)
            {
                mx = Math.Sign(save.Player.X - w.X);
                my = mx == 0 ? Math.Sign(save.Player.Y - w.Y) : 0;
            }
            else if (w.Temperament == "flee" && dist <= 2)
            {
                mx = -Math.Sign(save.Player.X - w.X);
                my = mx == 0 ? -Math.Sign(save.Player.Y - w.Y) : 0;
            }
            else if (rng.Chance(0.5))
            {
                (mx, my) = rng.Pick(dirs);
            }

            int wx = w.X + mx, wy = w.Y + my;
            if (WorldValidator.IsTileWalkable(map, wx, wy))
            {
                w.X = wx;
                w.Y = wy;
            }
        }
    }

    public static WorldInteraction? FindInteraction(WorldMapDef map, SaveFile save)
    {
        var (fx, fy) = save.Player.Facing switch
        {
            "right" => (save.Player.X + 1, save.Player.Y),
            "left" => (save.Player.X - 1, save.Player.Y),
            "up" => (save.Player.X, save.Player.Y - 1),
            _ => (save.Player.X, save.Player.Y + 1),
        };
        var coords = new[] { (save.Player.X, save.Player.Y), (fx, fy), (save.Player.X + 1, save.Player.Y), (save.Player.X - 1, save.Player.Y), (save.Player.X, save.Player.Y + 1), (save.Player.X, save.Player.Y - 1) };
        foreach (var (cx, cy) in coords)
        {
            if (map.TrialBoss != null && !save.Flags.GetValueOrDefault(map.TrialBoss.ClearFlag, false) && map.TrialBoss.X == cx && map.TrialBoss.Y == cy)
                return new WorldInteraction("boss", Boss: map.TrialBoss);
            WorldShrineDef? sh = map.Shrines.FirstOrDefault(s => s.X == cx && s.Y == cy);
            if (sh != null) return new WorldInteraction("shrine", Shrine: sh);
            WorldNpcDef? npc = map.Npcs.FirstOrDefault(n => n.X == cx && n.Y == cy);
            if (npc != null) return new WorldInteraction("npc", Npc: npc);
            WorldResourceNodeDef? node = map.ResourceNodes.FirstOrDefault(r => r.X == cx && r.Y == cy && !save.Flags.GetValueOrDefault($"node:{r.Id}", false));
            if (node != null) return new WorldInteraction("node", Node: node);
        }
        return null;
    }

    public static bool HarvestResourceNode(SaveFile save, WorldResourceNodeDef node)
    {
        string flag = $"node:{node.Id}";
        if (save.Flags.GetValueOrDefault(flag, false)) return false;
        save.Flags[flag] = true;
        if (node.Currency == "sigils") save.Currencies.Sigils += node.Amount;
        else save.Currencies.Coins += node.Amount;
        return true;
    }
}
