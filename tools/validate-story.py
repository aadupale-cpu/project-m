#!/usr/bin/env python3
"""
Phase 5 Quest-Graph, Dialogue-Graph, Cutscene & String Validator.
Mirrors ProjectMenagerie.Core.StoryValidator for offline Termux/CI verification.
"""
import glob
import json
import os
import sys
from collections import deque

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA_DIR = os.path.join(ROOT, "godot", "Data")
MAX_VOICE_CHARS = 140


def load_json(path):
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def main():
    errors = []
    strings_path = os.path.join(DATA_DIR, "strings", "en.json")
    strings = load_json(strings_path)

    compiled_path = os.path.join(DATA_DIR, "story", ".compiled")
    compiled = load_json(compiled_path)
    for req_sec in ("quests", "dialogue", "cutscenes"):
        if req_sec not in compiled.get("sections", []):
            errors.append(f".compiled missing section '{req_sec}'")

    produced_flags = set()
    produced_counters = {"ch1_ridge_actions"}

    for mf in sorted(glob.glob(os.path.join(DATA_DIR, "world", "*.json"))):
        m = load_json(mf)
        for npc in m.get("npcs", []):
            for ch in npc.get("choices", []):
                if ch.get("flagKey"):
                    produced_flags.add(ch["flagKey"])
        boss = m.get("trialBoss")
        if boss and boss.get("clearFlag"):
            produced_flags.add(boss["clearFlag"])

    def require_key(key, ctx, check_voice=False):
        if not key or key not in strings:
            errors.append(f"Missing string key '{key}' in {ctx}")
            return
        if check_voice and len(strings[key]) > MAX_VOICE_CHARS:
            errors.append(f"Voice limit (>140) exceeded for '{key}' ({len(strings[key])} chars)")

    dialogue_count = 0
    for df in sorted(glob.glob(os.path.join(DATA_DIR, "story", "dialogue", "*.json"))):
        cat = load_json(df)
        for g in cat.get("graphs", []):
            dialogue_count += 1
            gid = g["id"]
            nodes = {n["id"]: n for n in g.get("nodes", [])}
            entry = g.get("entryNodeId", "")
            if entry not in nodes:
                errors.append(f"Dialogue '{gid}' entryNodeId '{entry}' not found")
                continue

            visited = {entry}
            q = deque([entry])
            has_exit = False
            while q:
                nid = q.popleft()
                n = nodes[nid]
                require_key(n.get("speakerKey"), f"dialogue:{gid}:{nid}")
                require_key(n.get("textKey"), f"dialogue:{gid}:{nid}", check_voice=True)
                produced_flags.update(n.get("setFlags", []))
                produced_counters.update(n.get("incCounters", {}).keys())

                choices = n.get("choices", [])
                if not choices:
                    has_exit = True
                for ch in choices:
                    require_key(ch.get("textKey"), f"dialogue:{gid}:{nid}:choice", check_voice=True)
                    produced_flags.update(ch.get("setFlags", []))
                    produced_counters.update(ch.get("incCounters", {}).keys())
                    nxt = ch.get("nextNodeId")
                    if not nxt:
                        has_exit = True
                    elif nxt not in nodes:
                        errors.append(f"Dialogue '{gid}' node '{nid}' -> missing nextNodeId '{nxt}'")
                    elif nxt not in visited:
                        visited.add(nxt)
                        q.append(nxt)

            if len(visited) != len(nodes):
                errors.append(f"Dialogue '{gid}' has unreachable nodes ({len(visited)}/{len(nodes)})")
            if not has_exit:
                errors.append(f"Dialogue '{gid}' has no exit path")

    cutscene_count = 0
    for cf in sorted(glob.glob(os.path.join(DATA_DIR, "story", "cutscenes", "*.json"))):
        cat = load_json(cf)
        for cs in cat.get("cutscenes", []):
            cutscene_count += 1
            if cs.get("seenFlag"):
                produced_flags.add(cs["seenFlag"])
            beats = cs.get("beats", [])
            if not beats:
                errors.append(f"Cutscene '{cs.get('id')}' has 0 beats")
            for b in beats:
                require_key(b.get("speakerKey"), f"cutscene:{cs.get('id')}")
                require_key(b.get("textKey"), f"cutscene:{cs.get('id')}", check_voice=True)

    quest_count = 0
    quests = []
    for qf in sorted(glob.glob(os.path.join(DATA_DIR, "story", "quests", "*.json"))):
        cat = load_json(qf)
        for q in cat.get("quests", []):
            quest_count += 1
            quests.append(q)
            require_key(q.get("titleKey"), f"quest:{q.get('id')}")
            require_key(q.get("summaryKey"), f"quest:{q.get('id')}")
            if q.get("completeFlag"):
                produced_flags.add(q["completeFlag"])
            for s in q.get("steps", []):
                require_key(s.get("objectiveKey"), f"quest:{q.get('id')}:{s.get('id')}")
                produced_flags.update(s.get("setFlagsOnComplete", []))

    for q in quests:
        for rf in q.get("requiresFlags", []):
            if rf not in produced_flags:
                errors.append(f"Quest '{q['id']}' requires unproduced flag '{rf}'")
        for s in q.get("steps", []):
            for rf in s.get("requiredFlags", []):
                if rf not in produced_flags:
                    errors.append(f"Quest '{q['id']}' step '{s['id']}' requires unproduced flag '{rf}'")
            for rc in s.get("requiredCounters", {}).keys():
                if rc not in produced_counters:
                    errors.append(f"Quest '{q['id']}' step '{s['id']}' requires unproduced counter '{rc}'")

    placeholders = sorted(k for k, v in strings.items() if "[PLACEHOLDER]" in v)

    # Validate Region Checklist (godot/Data/story/regions.json)
    regions_path = os.path.join(DATA_DIR, "story", "regions.json")
    region_count = 0
    if os.path.exists(regions_path):
        frames = {f["id"] for f in load_json(os.path.join(DATA_DIR, "combat", "frames.json"))}
        maps_set = {load_json(mf)["id"] for mf in glob.glob(os.path.join(DATA_DIR, "world", "*.json"))}
        qids = {q["id"] for q in quests}
        rcat = load_json(regions_path)
        for r in rcat.get("regions", []):
            region_count += 1
            rid = r["id"]
            if r.get("nameKey") not in strings:
                errors.append(f"Region '{rid}' missing nameKey")
            if len(r.get("wildRoster", [])) < 8 or any(fid not in frames for fid in r.get("wildRoster", [])):
                errors.append(f"Region '{rid}' requires >= 8 valid wildRoster frames")
            if len(r.get("hubNpcs", [])) < 3:
                errors.append(f"Region '{rid}' requires >= 3 hubNpcs")
            if len(r.get("sideQuestIds", [])) < 3 or any(sq not in qids for sq in r.get("sideQuestIds", [])):
                errors.append(f"Region '{rid}' requires >= 3 valid sideQuestIds")
            if len(r.get("secrets", [])) < 2:
                errors.append(f"Region '{rid}' requires >= 2 secrets")
            if r.get("mapId") not in maps_set:
                errors.append(f"Region '{rid}' missing map '{r.get('mapId')}'")

    if errors:
        print("[FAIL] Story validation failed:")
        for e in errors:
            print("  -", e)
        sys.exit(1)

    print(
        f"[OK] StoryValidator passed: {quest_count} quest(s), {dialogue_count} dialogue graph(s), "
        f"{cutscene_count} cutscene(s), {region_count} region(s), {len(strings)} string(s), all <= {MAX_VOICE_CHARS} chars."
    )
    print(f"[INFO] [PLACEHOLDER] keys in en.json ({len(placeholders)}): {', '.join(placeholders)}")


if __name__ == "__main__":
    main()
