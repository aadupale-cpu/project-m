#!/usr/bin/env python3
"""
Phase 7 Content Generator:
- Generates godot/Data/story/regions.json (9 canon biomes + Hidden Reliquary)
- Generates godot/Data/world/region2_oasis.json .. region9_spire.json + region_hidden_reliquary.json
- Generates godot/Data/story/quests/chapters_2_to_12.json (Chapters 2-12 + 27 side quests)
- Appends keyed strings to godot/Data/strings/en.json
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA_DIR = os.path.join(ROOT, "godot", "Data")

ALL_FRAMES = [
    "frame_tide", "frame_ember", "frame_bloom", "frame_gale", "frame_stone", "frame_umbra",
    "frame_tide_2", "frame_ember_2", "frame_bloom_2", "frame_gale_2", "frame_stone_2", "frame_umbra_2",
]

REGIONS = [
    ("region1", "Mist Shrouds", "Mist Shrouds (Region 1) [PLACEHOLDER]", "region1_route", "starter", "1-5", "ambient_catacomb_mist", False,
     ["frame_tide", "frame_ember", "frame_bloom", "frame_gale", "frame_stone", "frame_umbra", "frame_gale_2", "frame_bloom_2"],
     ["npc_scholar_healer", "npc_trickster", "npc_scavenger_trader"], "boss_taint_warden", "trial_1_cleared",
     ["secret_r1_courier", "secret_r1_suture"]),
    ("region2", "Desert", "Sun-Bleached Bone Wastes [PLACEHOLDER]", "region2_oasis", "standard", "5-9", "ambient_desert_wind", False,
     ["frame_tide_2", "frame_ember_2", "frame_stone", "frame_gale", "frame_tide", "frame_ember", "frame_stone_2", "frame_umbra"],
     ["npc_r2_surveyor", "npc_r2_nomad", "npc_r2_surgeon"], "boss_r2_sand_warden", "trial_2_cleared",
     ["secret_r2_cistern", "secret_r2_vault"]),
    ("region3", "Tundra", "Rime-Locked Viaduct [PLACEHOLDER]", "region3_tundra", "featured", "9-13", "ambient_tundra_frost", False,
     ["frame_gale_2", "frame_stone_2", "frame_tide", "frame_umbra", "frame_gale", "frame_stone", "frame_tide_2", "frame_bloom"],
     ["npc_r3_warden", "npc_r3_archivist", "npc_r3_trapper"], "boss_r3_frost_colossus", "trial_3_cleared",
     ["secret_r3_boiler", "secret_r3_lullaby"]),
    ("region4", "Swamp", "Lymph-Marsh Sump [PLACEHOLDER]", "region4_swamp", "part", "13-17", "ambient_swamp_sludge", False,
     ["frame_bloom_2", "frame_tide", "frame_umbra", "frame_bloom", "frame_tide_2", "frame_ember", "frame_stone", "frame_gale"],
     ["npc_r4_herbalist", "npc_r4_ferryman", "npc_r4_scavenger"], "boss_r4_mire_hydra", "trial_4_cleared",
     ["secret_r4_sluice", "secret_r4_reliquary"]),
    ("region5", "Fungal Caverns", "Spore-Choir Catacombs [PLACEHOLDER]", "region5_fungal", "standard", "17-21", "ambient_fungal_spores", False,
     ["frame_bloom_2", "frame_umbra_2", "frame_bloom", "frame_umbra", "frame_stone", "frame_tide", "frame_gale", "frame_ember"],
     ["npc_r5_mycologist", "npc_r5_cantor", "npc_r5_exile"], "boss_r5_spore_matron", "trial_5_cleared",
     ["secret_r5_organ", "secret_r5_ledger"]),
    ("region6", "Lava Flats", "Fever-Slag Crucible [PLACEHOLDER]", "region6_lava", "featured", "21-25", "ambient_lava_furnace", False,
     ["frame_ember_2", "frame_ember", "frame_stone", "frame_stone_2", "frame_umbra", "frame_gale", "frame_tide", "frame_bloom"],
     ["npc_r6_stoker", "npc_r6_deserter", "npc_r6_smith"], "boss_r6_furnace_titan", "trial_6_cleared",
     ["secret_r6_vat", "secret_r6_edict"]),
    ("region7", "Sunken City", "Drowned 3337 Metro [PLACEHOLDER]", "region7_sunken", "part", "25-29", "ambient_sunken_sonar", False,
     ["frame_tide_2", "frame_tide", "frame_umbra", "frame_umbra_2", "frame_gale", "frame_bloom", "frame_stone", "frame_ember"],
     ["npc_r7_diver", "npc_r7_chronist", "npc_r7_smuggler"], "boss_r7_abyssal_choir", "trial_7_cleared",
     ["secret_r7_turnstile", "secret_r7_archive"]),
    ("region8", "Emerald Jungle", "Overgrown Graft-Canopy [PLACEHOLDER]", "region8_jungle", "standard", "29-33", "ambient_jungle_canopy", False,
     ["frame_bloom_2", "frame_gale_2", "frame_bloom", "frame_gale", "frame_tide", "frame_ember", "frame_stone", "frame_umbra"],
     ["npc_r8_botanist", "npc_r8_scout", "npc_r8_defector"], "boss_r8_canopy_stalker", "trial_8_cleared",
     ["secret_r8_nursery", "secret_r8_pod"]),
    ("region9", "Crystal Mesa", "Porcelain Spire Threshold [PLACEHOLDER]", "region9_spire", "featured", "33-38", "ambient_mesa_chime", False,
     ["frame_stone_2", "frame_gale_2", "frame_umbra_2", "frame_ember_2", "frame_tide_2", "frame_bloom_2", "frame_umbra", "frame_stone"],
     ["npc_r9_inquisitor", "npc_r9_rival_envoy", "npc_r9_surgeon"], "boss_r9_spire_herald", "trial_9_cleared",
     ["secret_r9_prism", "secret_r9_seal"]),
    ("region_hidden", "Hidden Vault", "Erased First-Conversion Vault [PLACEHOLDER]", "region_hidden_reliquary", "featured", "36-40", "ambient_splinter_hum", True,
     ALL_FRAMES[:8],
     ["npc_rh_echo", "npc_rh_witness", "npc_rh_scribe"], "boss_rh_first_splinter", "trial_hidden_cleared",
     ["secret_rh_core", "secret_rh_codex"]),
]

MAP_ROWS = [
    "################",
    "#..S........B..#",
    "#..............#",
    "#....,,,,,.....#",
    "#...,.....,....#",
    "#...,..N..,....#",
    "#...,,,,,,,...P#",
    "#.....,........#",
    "#.....,........#",
    "#..~~.....~~...#",
    "#..............#",
    "################",
]


def main():
    strings_path = os.path.join(DATA_DIR, "strings", "en.json")
    with open(strings_path, "r", encoding="utf-8") as f:
        strings = json.load(f)

    region_cards = []
    quests = []

    for idx, (rid, biome, title, map_id, banner, lvl_band, ambient, is_hidden, roster, npcs, boss_id, clear_flag, secrets) in enumerate(REGIONS, start=1):
        side_ids = [f"sq_{rid}_{n}" for n in range(1, 4)]
        strings[f"region.{rid}.name"] = title
        region_cards.append({
            "id": rid,
            "nameKey": f"region.{rid}.name",
            "biome": biome,
            "mapId": map_id,
            "shrineBannerId": banner,
            "levelBand": lvl_band,
            "ambientCue": ambient,
            "isHidden": is_hidden,
            "wildRoster": roster,
            "hubNpcs": npcs,
            "sideQuestIds": side_ids,
            "trialBossId": boss_id,
            "secrets": secrets,
        })

        # Generate world map JSON for Regions 2-9 + Hidden
        if idx >= 2:
            npc_defs = []
            npc_coords = [(5, 3), (6, 7), (11, 8)]
            for n_i, npc_id in enumerate(npcs):
                flag_key = f"flag_{npc_id}_talked"
                npc_defs.append({
                    "id": npc_id,
                    "name": f"{biome} Contact {n_i + 1} [PLACEHOLDER]",
                    "role": "contact",
                    "x": npc_coords[n_i][0],
                    "y": npc_coords[n_i][1],
                    "greeting": f"Surviving {biome} means watching every suture and shrine.",
                    "choices": [
                        {
                            "text": "Log regional intel.",
                            "flagKey": flag_key,
                            "reply": "Marked the local Taint pocket and secret cache on your route.",
                        }
                    ],
                })

            map_obj = {
                "id": map_id,
                "name": title,
                "regionName": title,
                "width": 16,
                "height": 12,
                "rows": MAP_ROWS,
                "spawnX": 4,
                "spawnY": 6,
                "portals": [
                    {
                        "x": 14,
                        "y": 6,
                        "targetMap": "region1_caravan",
                        "targetX": 4,
                        "targetY": 6,
                        "label": "Return to Caravan Sanctuary",
                    }
                ],
                "npcs": npc_defs,
                "shrines": [
                    {"id": f"shrine_{rid}", "name": f"{biome} Shrine", "bannerId": banner, "x": 3, "y": 1}
                ],
                "resourceNodes": [
                    {"id": secrets[0], "x": 7, "y": 5, "currency": "sigils", "amount": 2},
                    {"id": secrets[1], "x": 12, "y": 9, "currency": "coins", "amount": 50},
                ],
                "wildSpawns": [
                    {"uid": f"{rid}_w1", "frameId": roster[0], "level": min(38, idx * 4), "rarity": "common", "temperament": "wander", "x": 9, "y": 4},
                    {"uid": f"{rid}_w2", "frameId": roster[1], "level": min(39, idx * 4 + 1), "rarity": "uncommon", "temperament": "ambush", "x": 10, "y": 7},
                ],
                "trialBoss": {
                    "id": boss_id,
                    "name": f"{biome} Titan Squad [PLACEHOLDER]",
                    "x": 12,
                    "y": 1,
                    "frameIds": [roster[0], roster[1], roster[2]],
                    "rewardCoins": 120 + idx * 15,
                    "rewardSigils": 3,
                    "clearFlag": clear_flag,
                },
            }
            map_path = os.path.join(DATA_DIR, "world", f"{map_id}.json")
            with open(map_path, "w", encoding="utf-8") as mf:
                json.dump(map_obj, mf, indent=2)

        # 3 Side quests per region (27 for Regions 1-9, plus 3 for Hidden)
        for s_i, sq_id in enumerate(side_ids, start=1):
            req_flag = clear_flag if s_i == 3 else (
                "ch1_briefed" if (idx == 1 and s_i == 1) else
                ("ch1_ridge_intel" if (idx == 1 and s_i == 2) else f"flag_{npcs[s_i - 1]}_talked")
            )
            strings[f"quest.{sq_id}.title"] = f"{biome} Bounty {s_i} [PLACEHOLDER]"
            strings[f"quest.{sq_id}.summary"] = f"Assist Caravan contacts in {biome}."
            strings[f"quest.{sq_id}.s1"] = f"Complete {biome} task {s_i}."
            quests.append({
                "id": sq_id,
                "chapter": idx,
                "titleKey": f"quest.{sq_id}.title",
                "summaryKey": f"quest.{sq_id}.summary",
                "requiresFlags": [],
                "completeFlag": f"{sq_id}_done",
                "rewardCoins": 40,
                "rewardSigils": 1,
                "steps": [
                    {
                        "id": f"{sq_id}_step1",
                        "objectiveKey": f"quest.{sq_id}.s1",
                        "requiredFlags": [req_flag],
                        "requiredCounters": {},
                        "setFlagsOnComplete": [],
                        "rewardCoins": 20,
                        "rewardSigils": 0,
                    }
                ],
            })

    # Chapters 2 to 12 main quest chain
    chapter_defs = [
        (2, "ch2_bone_wastes", "Ch.2: Sun-Bleached Wastes [PLACEHOLDER]", "trial_2_cleared", "ch1_complete"),
        (3, "ch3_rime_viaduct", "Ch.3: Rime-Locked Viaduct [PLACEHOLDER]", "trial_3_cleared", "ch2_complete"),
        (4, "ch4_lymph_sump", "Ch.4: Lymph-Marsh Sump [PLACEHOLDER]", "trial_4_cleared", "ch3_complete"),
        (5, "ch5_spore_choir", "Ch.5: Spore-Choir Catacombs [PLACEHOLDER]", "trial_5_cleared", "ch4_complete"),
        (6, "ch6_festival_ember", "Ch.6: Crucible Festival [PLACEHOLDER]", "trial_6_cleared", "ch5_complete"),
        (7, "ch7_drowned_metro", "Ch.7: Drowned 3337 Metro [PLACEHOLDER]", "trial_7_cleared", "ch6_complete"),
        (8, "ch8_graft_canopy", "Ch.8: Overgrown Graft-Canopy [PLACEHOLDER]", "trial_8_cleared", "ch7_complete"),
        (9, "ch9_pilgrimage", "Ch.9: Crystal Mesa Pilgrimage [PLACEHOLDER]", "trial_9_cleared", "ch8_complete"),
        (10, "ch10_taint_filter", "Ch.10: The Messiah's Filter [PLACEHOLDER]", "trial_9_cleared", "ch9_complete"),
        (11, "ch11_erased_vault", "Ch.11: Erased Conversion Vault [PLACEHOLDER]", "trial_hidden_cleared", "ch10_complete"),
        (12, "ch12_final_dilemma", "Ch.12: Splinter Reckoning [PLACEHOLDER]", "trial_hidden_cleared", "ch11_complete"),
    ]
    for ch_num, qid, title, boss_flag, prev_flag in chapter_defs:
        strings[f"quest.{qid}.title"] = title
        strings[f"quest.{qid}.summary"] = f"Chapter {ch_num} main expedition through the 3337 catacombs."
        strings[f"quest.{qid}.s1"] = f"Clear the Chapter {ch_num} Trial Boss."
        quests.append({
            "id": qid,
            "chapter": ch_num,
            "titleKey": f"quest.{qid}.title",
            "summaryKey": f"quest.{qid}.summary",
            "requiresFlags": [prev_flag],
            "completeFlag": f"ch{ch_num}_complete",
            "rewardCoins": 100 + ch_num * 10,
            "rewardSigils": 3,
            "steps": [
                {
                    "id": f"{qid}_s1",
                    "objectiveKey": f"quest.{qid}.s1",
                    "requiredFlags": [boss_flag],
                    "requiredCounters": {},
                    "setFlagsOnComplete": [],
                    "rewardCoins": 50,
                    "rewardSigils": 1,
                }
            ],
        })

    with open(os.path.join(DATA_DIR, "story", "regions.json"), "w", encoding="utf-8") as rf:
        json.dump({"canonVersion": 10, "regions": region_cards}, rf, indent=2)

    with open(os.path.join(DATA_DIR, "story", "quests", "chapters_2_to_12.json"), "w", encoding="utf-8") as qf:
        json.dump({"canonVersion": 10, "quests": quests}, qf, indent=2)

    with open(strings_path, "w", encoding="utf-8") as sf:
        json.dump(strings, sf, indent=2)

    print(f"[OK] Generated {len(region_cards)} regions, 9 new world maps, {len(quests)} quests (Ch 2-12 + side quests).")


if __name__ == "__main__":
    main()
