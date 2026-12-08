#!/usr/bin/env python3
"""Liela / Project Menagerie v5 Archetype Body Shader & 6-Color Variant System (5 Standard + 1 Legendary Shiny).
Maps the Anchor-A cool-gray master_bean_v3.png onto each class's 6 curated 5-step ramps:
  Index 0 (main): Canonical primary class color (preserved from Master-prompt.md)
  Index 1..4:     4 rich archetype sub-palettes
  Index 5 (shiny): Rarest LEGENDARY SHINY body color (iridescent/metallic/bioluminescent + subtle starlight glints)
"""
import numpy as np
from PIL import Image
from scipy import ndimage


def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], dtype=float)


# 6 Body Colors per Archetype: [Main, Variant2, Variant3, Variant4, Variant5, Legendary Shiny]
# Each entry: (variant_key, display_name, [deep_shadow, dark_mid, base, highlight, rim])
CLASS_COLOR_VARIANTS = {
    "aerial": [
        ("main",      "Porcelain Cloud",  ["#9DAAC0", "#BCC7D8", "#DCE3EE", "#F0F4FA", "#FFFFFF"]),
        ("sky",       "Zephyr Sky",       ["#5C82B8", "#7EA8DE", "#A6CBF5", "#CFE5FF", "#F2F8FF"]),
        ("dawn",      "Dawn Peach",       ["#B5767A", "#D99898", "#F5BDB6", "#FFDDD4", "#FFF5F0"]),
        ("lavender",  "Mist Lavender",    ["#7D6BA6", "#A18EC9", "#C5B4E8", "#E1D6F7", "#F7F2FF"]),
        ("cream",     "Sunlit Ivory",     ["#A89474", "#C9B591", "#E6D6B5", "#F7ECD4", "#FFFBF0"]),
        ("shiny",     "SHINY Astral Gold",["#6B5B95", "#A688C4", "#F2C66D", "#FFF0A8", "#FFFFFF"]),
    ],
    "dragon": [
        ("main",      "Royal Amethyst",   ["#4A1D7A", "#6830A6", "#8748CC", "#A66BE8", "#C89BFF"]),
        ("crimson",   "Ember Crimson",    ["#6B1424", "#9E2034", "#CC3549", "#EB636E", "#FF9EA3"]),
        ("jade",      "Imperial Jade",    ["#124D3E", "#1D755C", "#2EA37E", "#59CC9F", "#9EF0C8"]),
        ("obsidian",  "Ash Drake",        ["#24222E", "#3D3A4F", "#5B5773", "#837FA1", "#B5B2CF"]),
        ("amber",     "Solar Wyrm",       ["#7A3B0E", "#AD5816", "#DB7E23", "#F5AA45", "#FFD985"]),
        ("shiny",     "SHINY Prism Opal", ["#2A1B5E", "#5C3AA8", "#C855D4", "#FFD875", "#FFFFFF"]),
    ],
    "marine": [
        ("main",      "Ocean Cobalt",     ["#0E2F6B", "#184CA1", "#2570D4", "#4596F5", "#8AC8FF"]),
        ("teal",      "Lagoon Teal",      ["#0B4A54", "#127380", "#1FA2AD", "#4AD0D6", "#9FF4F5"]),
        ("coral",     "Reef Coral",       ["#7A243B", "#B03A58", "#E05C78", "#F78DA2", "#FFC4D0"]),
        ("abyss",     "Abyssal Indigo",   ["#14123D", "#25226B", "#3B399E", "#6164CC", "#9BA3F5"]),
        ("seafoam",   "Seafoam Pearl",    ["#1D594B", "#2F8570", "#4BB399", "#7CD9BE", "#BDF5E4"]),
        ("shiny",     "SHINY Pearl Gold", ["#173B5E", "#287C9E", "#4EE2EB", "#FFE580", "#FFFFFF"]),
    ],
    "fauna": [
        ("main",      "Timber Fur",       ["#5C3312", "#854D1E", "#B36C2E", "#D48C48", "#F0B573"]),
        ("cream",     "Fawn Cream",       ["#8C6F52", "#B39370", "#D6B994", "#EED9B8", "#FFF3DE"]),
        ("russet",    "Fox Russet",       ["#752814", "#A83F1D", "#D95D29", "#F58A4C", "#FFC08A"]),
        ("slate",     "Wolf Slate",       ["#323842", "#505866", "#737D8F", "#9EA7B8", "#CFD6E3"]),
        ("espresso",  "Bear Umber",       ["#2E1C14", "#4A2E21", "#6B4432", "#91624B", "#BA8C73"]),
        ("shiny",     "SHINY Sunlit Gold",["#6B4210", "#A86E1A", "#E3A832", "#FFE070", "#FFFCE0"]),
    ],
    "flora": [
        ("main",      "Verdant Leaf",     ["#1B5E20", "#2E7D32", "#4CAF50", "#76C96E", "#B2E89E"]),
        ("sakura",    "Sakura Blossom",   ["#8A3B58", "#B8587A", "#E381A2", "#F7B2C8", "#FFE0EB"]),
        ("autumn",    "Maple Amber",      ["#7A2E14", "#AD471C", "#DB6B27", "#F59A49", "#FFD08A"]),
        ("moss",      "Deep Moss",        ["#1B3B2B", "#2B5940", "#427D5A", "#6BA67E", "#A6D4B2"]),
        ("lotus",     "Orchid Dew",       ["#4A2E6B", "#6D4696", "#966AC2", "#C09AE6", "#E6D1FA"]),
        ("shiny",     "SHINY Gilded Dew", ["#1D5E46", "#359E6E", "#8AE070", "#FFF08A", "#FFFFFF"]),
    ],
    "insectoid": [
        ("main",      "Carapace Red",     ["#7A1212", "#AE2020", "#DC3834", "#F25E55", "#FF9A8B"]),
        ("amber",     "Honey Wasp",       ["#7A4A0B", "#B37112", "#E39B1E", "#F7C448", "#FFE88F"]),
        ("emerald",   "Jewel Scarab",     ["#0D4A36", "#157554", "#21A675", "#4CD49C", "#9EF5CC"]),
        ("cobalt",    "Rhino Cobalt",     ["#1A265E", "#2A3E8F", "#415CC2", "#6B88EB", "#A8C0FF"]),
        ("violet",    "Mantis Orchid",    ["#4E1854", "#782880", "#A640AD", "#CF6ED4", "#F2A8F5"]),
        ("shiny",     "SHINY Chrome Bug", ["#1B385C", "#2C8A8E", "#8CE06C", "#FFE875", "#FFFFFF"]),
    ],
    "cyber": [
        ("main",      "Titanium Alloy",   ["#383E4A", "#565E6E", "#7C8596", "#A4AEBF", "#D2DAE8"]),
        ("neon",      "Neon Cyan",        ["#123E52", "#1C6582", "#2995B8", "#54C8E8", "#A3EEFF"]),
        ("stealth",   "Stealth Carbon",   ["#14171F", "#232836", "#384054", "#596480", "#8B98B8"]),
        ("copper",    "Circuit Brass",    ["#5E371B", "#8C542B", "#BA7743", "#DEA06A", "#FAD0A5"]),
        ("white",     "Lab Ceramic",      ["#7A8496", "#9FA9BA", "#C8D0DE", "#E6EBF2", "#FFFFFF"]),
        ("shiny",     "SHINY Holo Gold",  ["#2E3654", "#5478B8", "#7AE8FF", "#FFE57A", "#FFFFFF"]),
    ],
    "nox": [
        ("main",      "Void Obsidian",    ["#08090C", "#13161E", "#1F2330", "#32384A", "#58627A"]),
        ("phantom",   "Phantom Violet",   ["#140C24", "#241640", "#392463", "#583B91", "#8565C4"]),
        ("blood",     "Eclipse Crimson",  ["#1C090F", "#38121E", "#5E1E32", "#8C304B", "#C25371"]),
        ("abyssal",   "Nightmare Teal",   ["#091A1F", "#123038", "#1E4D57", "#327580", "#59A8B3"]),
        ("ash",       "Wraith Smoke",     ["#181A1F", "#2B2F38", "#444957", "#666E80", "#959EB3"]),
        ("shiny",     "SHINY Bio-Neon",   ["#0A0D0B", "#142B1A", "#1F6E32", "#39FF14", "#C4FFB8"]),
    ],
    "lux": [
        ("main",      "Prism Pastel",     ["#B896CC", "#D4B2E3", "#F5BDD8", "#FFF099", "#FFFFD6"]),
        ("solar",     "Radiant Sun",      ["#B87A28", "#DB9E3B", "#F5C45B", "#FFE48A", "#FFFAD1"]),
        ("rose",      "Celestial Rose",   ["#A35275", "#CC7298", "#EB9BBF", "#FFC4DF", "#FFEDF5"]),
        ("aurora",    "Aurora Mint",      ["#4B8F8C", "#6EB8B2", "#9BE0D6", "#C8F5EB", "#EEFFFA"]),
        ("starlight", "Starlight Ivory",  ["#8A85A8", "#B0ABD1", "#D4D1ED", "#ECEBFF", "#FFFFFF"]),
        ("shiny",     "SHINY Nova Crown", ["#7A4E9E", "#C97AE0", "#FF9EC8", "#FFF08A", "#FFFFFF"]),
    ],
}

# Backwards-compatible default ramp lookup (returns Main Canonical ramp)
CLASS_RAMPS = {k: v[0][2] for k, v in CLASS_COLOR_VARIANTS.items()}


def _sample_ramp(t, hex_stops):
    stops = np.array([_hex(h) for h in hex_stops], dtype=float)
    n = len(stops) - 1
    pos = np.clip(t, 0.0, 1.0) * n
    idx = np.clip(np.floor(pos).astype(int), 0, n - 1)
    frac = (pos - idx)[..., None]
    return stops[idx] * (1.0 - frac) + stops[idx + 1] * frac


def get_variant_info(cls_name: str, variant=0):
    """Resolve variant by integer index (0..5) or string key ('main', 'shiny', etc.)."""
    cls = cls_name.lower()
    variants = CLASS_COLOR_VARIANTS.get(cls, CLASS_COLOR_VARIANTS["dragon"])
    if isinstance(variant, int):
        return variants[variant % len(variants)]
    vlow = str(variant).lower()
    for item in variants:
        if item[0] == vlow:
            return item
    return variants[0]


def apply_class_shader(img_rgba, cls_name="dragon", variant=0):
    cls = cls_name.lower()
    vkey, vlabel, ramp = get_variant_info(cls, variant)
    arr = np.array(img_rgba.convert("RGBA")).astype(float)
    rgb = arr[:, :, :3]
    alpha = arr[:, :, 3]
    in_body = alpha > 128

    lum = (0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]) / 255.0
    # Crisp dark charcoal outline ONLY (lum < 0.17)
    outline = lum < 0.17
    interior = in_body & (~outline)

    # Normalize interior luminance smoothly across [0.18, 0.90]
    t = np.clip((lum - 0.18) / (0.90 - 0.18), 0.0, 1.0)
    out = _sample_ramp(t, ramp)

    # Normalized body coordinates (u in [0,1] left->right, v in [0,1] top->bottom)
    h, w = alpha.shape
    ys, xs = np.where(in_body)
    bx0, bx1, by0, by1 = xs.min(), xs.max(), ys.min(), ys.max()
    yy, xx = np.mgrid[0:h, 0:w]
    u = (xx - bx0) / max(bx1 - bx0, 1.0)
    v = (yy - by0) / max(by1 - by0, 1.0)
    gx, gy = xx // 2, yy // 2

    if cls == "dragon":
        # Sparse, cute clusters of 3 pixel-art scales across 3 body zones
        clusters = [(0.28, 0.38), (0.45, 0.56), (0.24, 0.62)]
        scale_dark = np.zeros_like(interior)
        scale_hi = np.zeros_like(interior)
        for cu, cv in clusters:
            for du, dv in [(0.0, 0.0), (0.045, 0.025), (-0.035, 0.035)]:
                dx_g = (u - (cu + du)) * 180.0
                dy_g = (v - (cv + dv)) * 135.0
                arc = (np.abs(dx_g) <= 3.5) & (np.abs(dy_g - (0.18 * dx_g * dx_g - 1.5)) < 0.85)
                hi = (np.abs(dx_g) <= 1.5) & (np.abs(dy_g + 1.5) < 0.75)
                scale_dark |= (interior & arc)
                scale_hi |= (interior & hi)
        out = np.where(scale_dark[..., None], out * 0.78, out)
        out = np.where(scale_hi[..., None], np.clip(out * 1.16, 0, 255), out)

    elif cls == "marine":
        # Subtle glossy water-drop speculars on upper-left flank (avoiding face zone u > 0.65)
        rng = np.random.default_rng(303)
        speck_grid = rng.random((h // 2 + 1, w // 2 + 1))
        cyan_dots = interior & (v > 0.16) & (v < 0.56) & (u > 0.14) & (u < 0.62) & (speck_grid[gy, gx] > 0.975)
        out = np.where(cyan_dots[..., None], _hex("#B5F4FF"), out)

    elif cls == "lux" and vkey == "main":
        prismatic = (
            _hex("#FFF29C") * np.clip(1.0 - v * 1.1, 0, 1)[..., None]
            + _hex("#FFB8D8") * np.clip(1.0 - np.abs(v - 0.55) * 2.2, 0, 1)[..., None]
            + _hex("#C8A8E8") * np.clip((v - 0.45) * 1.8, 0, 1)[..., None]
        )
        wsum = (
            np.clip(1.0 - v * 1.1, 0, 1)
            + np.clip(1.0 - np.abs(v - 0.55) * 2.2, 0, 1)
            + np.clip((v - 0.45) * 1.8, 0, 1)
        )
        prismatic = prismatic / np.maximum(wsum[..., None], 1e-4)
        out = np.where(interior[..., None], prismatic * (0.78 + 0.28 * t[..., None]), out)

    elif cls == "nox":
        # Clean glossy obsidian/void body (zero stray hardcoded green lines)
        pass

    # LEGENDARY SHINY signature: crisp subtle diagonal iridescent rim sheen + 4 tiny starlight glints
    if vkey == "shiny":
        sheen = interior & (np.abs((u * 0.8 + v * 0.6) - 0.58) < 0.045)
        out = np.where(sheen[..., None], np.clip(out * 1.14 + 18.0, 0, 255), out)
        # 4 tiny 2px pixel-art star sparkles on upper-left/mid body (never over face)
        spark_coords = [(0.26, 0.30), (0.42, 0.24), (0.34, 0.52), (0.50, 0.36)]
        stars = np.zeros_like(interior)
        for su, sv in spark_coords:
            sx = int(round(bx0 + su * (bx1 - bx0)))
            sy = int(round(by0 + sv * (by1 - by0)))
            cross = ((np.abs(xx - sx) <= 2) & (np.abs(yy - sy) <= 0)) | ((np.abs(xx - sx) <= 0) & (np.abs(yy - sy) <= 2))
            stars |= (interior & cross)
        out = np.where(stars[..., None], _hex("#FFFFFF"), out)

    # Preserve crisp #1C1E24 outline
    out = np.where(outline[..., None], rgb, out)

    res = np.zeros_like(arr, dtype=np.uint8)
    res[:, :, :3] = np.clip(out, 0, 255).astype(np.uint8)
    res[:, :, 3] = alpha.astype(np.uint8)
    return Image.fromarray(res, "RGBA")


SECONDARY_RAMPS = {
    "aerial":    ["#4E5D78", "#7486A6", "#A2B4D4", "#D0DCF0", "#F5F8FF"],
    "dragon":    ["#2B0E4A", "#4A1D7A", "#6D32AD", "#9654DB", "#C694FF"],
    "marine":    ["#09214D", "#123D85", "#1F62C2", "#478EE8", "#8FC9FF"],
    "fauna":     ["#3D200B", "#633614", "#8F5122", "#B8743B", "#E0A56C"],
    "flora":     ["#103B14", "#1F5E24", "#34853A", "#5CB35F", "#9BE098"],
    "insectoid": ["#4D0B0B", "#7A1515", "#AD2424", "#D94540", "#FF857A"],
    "cyber":     ["#262B36", "#3E4554", "#5C667A", "#8692A8", "#BAC4D6"],
    "nox":       ["#0D1017", "#1A202E", "#2C354A", "#465473", "#7388B0"],
    "lux":       ["#7A5499", "#9F74BF", "#C79AE3", "#E6C7FA", "#FFF5CC"],
}


def harmonize_part_60_30_10(part_im, cls_name="dragon"):
    ramp = SECONDARY_RAMPS.get(cls_name.lower(), SECONDARY_RAMPS["dragon"])
    arr = np.array(part_im.convert("RGBA")).astype(float)
    rgb = arr[:, :, :3]
    alpha = arr[:, :, 3]
    a = alpha > 128
    sat = rgb.max(axis=2) - rgb.min(axis=2)
    lum = (0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]) / 255.0
    uncolored = a & (sat < 28.0) & (lum >= 0.22) & (lum <= 0.85)
    if np.any(uncolored):
        t = np.clip((lum - 0.20) / (0.85 - 0.20), 0.0, 1.0)
        mapped = _sample_ramp(t, ramp)
        rgb = np.where(uncolored[..., None], mapped, rgb)
    res = np.zeros_like(arr, dtype=np.uint8)
    res[:, :, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    res[:, :, 3] = alpha.astype(np.uint8)
    return Image.fromarray(res, "RGBA")
