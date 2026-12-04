#!/usr/bin/env python3
"""Validate all Phase 4 Open World maps in godot/Data/world/."""

from collections import deque
import json
from pathlib import Path

WORLD_DIR = Path(__file__).resolve().parent.parent / "godot" / "Data" / "world"
WALKABLE = set(".,grSPBN")


def is_walkable(m, x, y):
    if y < 0 or y >= len(m["rows"]) or x < 0 or x >= len(m["rows"][y]):
        return False
    return m["rows"][y][x] in WALKABLE


def bfs(m, sx, sy):
    seen = {(sx, sy)}
    q = deque([(sx, sy)])
    while q:
        cx, cy = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = cx + dx, cy + dy
            if is_walkable(m, nx, ny) and (nx, ny) not in seen:
                seen.add((nx, ny))
                q.append((nx, ny))
    return seen


def main():
    maps = {}
    for p in sorted(WORLD_DIR.glob("*.json")):
        m = json.loads(p.read_text(encoding="utf-8"))
        assert len(m["rows"]) == m["height"], f"{m['id']}: height mismatch"
        assert all(len(r) == m["width"] for r in m["rows"]), f"{m['id']}: width mismatch"
        assert is_walkable(m, m["spawnX"], m["spawnY"]), f"{m['id']}: spawn not walkable"
        maps[m["id"]] = m

    for mid, m in maps.items():
        reach = bfs(m, m["spawnX"], m["spawnY"])
        for pt in m.get("portals", []):
            assert pt["targetMap"] in maps, f"{mid}: missing targetMap {pt['targetMap']}"
            t = maps[pt["targetMap"]]
            assert is_walkable(t, pt["targetX"], pt["targetY"]), f"{mid}: portal target not walkable"
            assert (pt["x"], pt["y"]) in reach, f"{mid}: portal ({pt['x']},{pt['y']}) unreachable"
        for npc in m.get("npcs", []):
            assert (npc["x"], npc["y"]) in reach, f"{mid}: NPC {npc['id']} unreachable"
        for sh in m.get("shrines", []):
            assert (sh["x"], sh["y"]) in reach, f"{mid}: Shrine {sh['id']} unreachable"
        for nd in m.get("resourceNodes", []):
            assert (nd["x"], nd["y"]) in reach, f"{mid}: Node {nd['id']} unreachable"
        for w in m.get("wildSpawns", []):
            assert w["rarity"] in ("common", "uncommon"), f"{mid}: illegal wild rarity {w['rarity']}"
            assert (w["x"], w["y"]) in reach, f"{mid}: wild {w['uid']} unreachable"
        boss = m.get("trialBoss")
        if boss:
            assert (boss["x"], boss["y"]) in reach, f"{mid}: TrialBoss unreachable"
        print(f"[OK] {mid} ({m['width']}x{m['height']}) — {len(reach)} walkable tiles, all entities reachable")


if __name__ == "__main__":
    main()
