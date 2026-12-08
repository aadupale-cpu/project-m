#!/usr/bin/env python3
"""Render 8 cross-class v6.2 hybrid preview creatures into tmp/asset-eval/v6_hybrids_8preview.png (pure PIL)."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "godot", "assets", "creatures", "bean_v6")
OUT_DIR = os.path.join(ROOT, "tmp", "asset-eval", "hybrids_8")
SHEET_OUT = os.path.join(ROOT, "tmp", "asset-eval", "v6_hybrids_8preview.png")

BODY_PROFILES = {
    "normal": {"b_scale": 0.90, "eye_s": 1.15, "mouth_s": 1.10, "eye": (-6, 8),  "mouth": (-6, 10), "ear_near": (4, 10), "ear_far": (-10, 10), "horn_near": (-4, 12), "horn_far": (-10, 12), "back_near": (8, 10),   "back_far": (-8, 12),  "tail": (10, 4)},
    "wavy":   {"b_scale": 1.00, "eye_s": 1.00, "mouth_s": 1.00, "eye": (0, 0),   "mouth": (0, 0),   "ear_near": (0, -2), "ear_far": (0, -2),   "horn_near": (0, -6),  "horn_far": (0, -6),   "back_near": (0, -2),   "back_far": (0, -2),   "tail": (0, 0)},
    "frosty": {"b_scale": 1.00, "eye_s": 1.00, "mouth_s": 1.00, "eye": (0, -2),  "mouth": (0, -2),  "ear_near": (0, -2), "ear_far": (0, -2),   "horn_near": (0, -8),  "horn_far": (0, -8),   "back_near": (0, -2),   "back_far": (0, -2),   "tail": (0, 0)},
    "sumo":   {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -2),  "mouth": (0, -2),  "ear_near": (0, -4), "ear_far": (0, -4),   "horn_near": (0, -10), "horn_far": (0, -10),  "back_near": (0, -4),   "back_far": (0, -4),   "tail": (0, 0)},
    "spiky":  {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -2),  "mouth": (0, -2),  "ear_near": (0, -4), "ear_far": (0, -4),   "horn_near": (0, -14), "horn_far": (0, -14),  "back_near": (-6, -14), "back_far": (-4, -14), "tail": (0, 0)},
    "curly":  {"b_scale": 1.00, "eye_s": 1.02, "mouth_s": 1.00, "eye": (0, -6),  "mouth": (0, 1),   "ear_near": (0, -6), "ear_far": (0, -6),   "horn_near": (0, -22), "horn_far": (0, -22),  "back_near": (-12, -20),"back_far": (-4, -22), "tail": (0, 0)},
    "fuzzy":  {"b_scale": 1.00, "eye_s": 1.02, "mouth_s": 1.00, "eye": (0, -8),  "mouth": (0, 2),   "ear_near": (0, -6), "ear_far": (0, -6),   "horn_near": (0, -22), "horn_far": (0, -22),  "back_near": (-10, -20),"back_far": (-4, -20), "tail": (0, 0)},
    "bigyak": {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -10), "mouth": (0, -2),  "ear_near": (0, -8), "ear_far": (0, -8),   "horn_near": (0, -30), "horn_far": (0, -30),  "back_near": (-12, -24),"back_far": (-4, -24), "tail": (0, 0)},
}

PALETTES = {
    ("marine", 0):    ["#0E2F6B", "#184CA1", "#2570D4", "#4596F5", "#8AC8FF"],
    ("dragon", 1):    ["#6B1424", "#9E2034", "#CC3549", "#EB636E", "#FF9EA3"],
    ("flora", 0):     ["#1B5E20", "#2E7D32", "#4CAF50", "#76C96E", "#B2E89E"],
    ("cyber", 1):     ["#123E52", "#1C6582", "#2995B8", "#54C8E8", "#A3EEFF"],
    ("fauna", 2):     ["#752814", "#A83F1D", "#D95D29", "#F58A4C", "#FFC08A"],
    ("nox", 5):       ["#0A0D0B", "#142B1A", "#1F6E32", "#39FF14", "#C4FFB8"],
    ("lux", 5):       ["#7A4E9E", "#C97AE0", "#FF9EC8", "#FFF08A", "#FFFFFF"],
    ("insectoid", 2): ["#0D4A36", "#157554", "#21A675", "#4CD49C", "#9EF5CC"],
}

HYBRIDS = [
    ("1. Marine/Aerial (Normal)",  "normal", "marine",    0, ("aerial", 2),    ("marine", 1),    ("aerial", 1),    ("marine", 3),    ("aerial", 2),    ("marine", 1)),
    ("2. Dragon/Nox (Spiky)",      "spiky",  "dragon",    1, ("nox", 1),       ("dragon", 2),    ("dragon", 1),    ("nox", 5),       ("dragon", 1),    ("nox", 2)),
    ("3. Flora/Fauna (Curly)",     "curly",  "flora",     0, ("fauna", 1),     ("flora", 3),     ("fauna", 2),     ("flora", 2),     ("flora", 1),     ("fauna", 1)),
    ("4. Cyber/Lux (Sumo)",        "sumo",   "cyber",     1, ("cyber", 4),     ("lux", 2),       ("cyber", 2),     ("lux", 1),       ("cyber", 1),     ("lux", 3)),
    ("5. Fauna/Insect (Fuzzy)",    "fuzzy",  "fauna",     2, ("insectoid", 1), ("fauna", 1),     ("fauna", 4),     ("insectoid", 1), ("insectoid", 2), ("fauna", 3)),
    ("6. Nox/Dragon SHINY",        "bigyak", "nox",       5, ("nox", 3),       ("nox", 1),       ("dragon", 3),    ("dragon", 2),    ("nox", 4),       ("dragon", 4)),
    ("7. Lux/Aerial SHINY",        "wavy",   "lux",       5, ("lux", 1),       ("aerial", 2),    ("lux", 2),     ("aerial", 1),    ("lux", 1),       ("aerial", 3)),
    ("8. Insect/Flora (Frosty)",   "frosty", "insectoid", 2, ("flora", 2),     ("insectoid", 3), ("insectoid", 1), ("flora", 4),     ("flora", 3),     ("insectoid", 1)),
]


def hex_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))


def sample_ramp(t, ramp_rgb):
    pos = max(0.0, min(1.0, t)) * (len(ramp_rgb) - 1)
    idx = min(int(pos), len(ramp_rgb) - 2)
    frac = pos - idx
    c0, c1 = ramp_rgb[idx], ramp_rgb[idx + 1]
    return tuple(int(round(c0[k] * (1 - frac) + c1[k] * frac)) for k in range(3))


def recolor_body_pil(img, cls_name, cidx):
    ramp_rgb = [hex_rgb(h) for h in PALETTES[(cls_name, cidx)]]
    out = img.copy()
    px = out.load()
    w, h = out.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a <= 128:
                continue
            lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
            if lum < 0.22:
                continue  # keep #1C1E24 outline
            t = (lum - 0.22) / (0.94 - 0.22)
            nr, ng, nb = sample_ramp(t, ramp_rgb)
            px[x, y] = (nr, ng, nb, a)
    return out


def load_part(cls, slot, idx):
    p = os.path.join(ASSETS, "parts", cls, slot, f"{cls}_{slot.split('_')[0]}_{idx:02d}.png")
    return Image.open(p).convert("RGBA") if os.path.exists(p) else None


def place_layer(canvas, img, dx=0, dy=0, scale=1.0):
    if img is None:
        return
    if abs(scale - 1.0) > 1e-3:
        nw = max(1, int(round(img.width * scale)))
        nh = max(1, int(round(img.height * scale)))
        img = img.resize((nw, nh), Image.NEAREST)
        dx = int(round(dx + (256 - nw) * 0.5))
        dy = int(round(dy + (256 - nh) * 0.5))
    canvas.alpha_composite(img, (dx, dy))


def render_one(spec):
    label, btype, bcls, cidx, eye, mouth, ear, horn, back, tail = spec
    prof = BODY_PROFILES[btype]
    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    raw_body = Image.open(os.path.join(ASSETS, "bodies", f"body_{btype}.png")).convert("RGBA")
    body_im = recolor_body_pil(raw_body, bcls, cidx)

    # Exact v6.2 Back-Behind-Body Z-Order
    place_layer(canvas, load_part(back[0],  "back_far",  back[1]),  *prof["back_far"])
    place_layer(canvas, load_part(back[0],  "back_near", back[1]),  *prof["back_near"])
    place_layer(canvas, load_part(horn[0],  "horn_far",  horn[1]),  *prof["horn_far"])
    place_layer(canvas, load_part(ear[0],   "ear_far",   ear[1]),   *prof["ear_far"])
    place_layer(canvas, load_part(tail[0],  "tail",      tail[1]),  *prof["tail"])
    place_layer(canvas, body_im, 0, 0, prof["b_scale"])
    place_layer(canvas, load_part(horn[0],  "horn_near", horn[1]),  *prof["horn_near"])
    place_layer(canvas, load_part(ear[0],   "ear_near",  ear[1]),   *prof["ear_near"])
    place_layer(canvas, load_part(eye[0],   "eye",       eye[1]),   prof["eye"][0],   prof["eye"][1],   prof["eye_s"])
    place_layer(canvas, load_part(mouth[0], "mouth",     mouth[1]), prof["mouth"][0], prof["mouth"][1], prof["mouth_s"])
    return canvas


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    sheet = Image.new("RGBA", (4 * 260 + 20, 2 * 286 + 20), (28, 30, 36, 255))
    draw = ImageDraw.Draw(sheet)
    for i, spec in enumerate(HYBRIDS):
        im = render_one(spec)
        im.save(os.path.join(OUT_DIR, f"hybrid_{i + 1}.png"))
        col, row = i % 4, i // 4
        x0, y0 = 10 + col * 260, 10 + row * 286
        sheet.alpha_composite(im, (x0, y0))
        draw.text((x0 + 8, y0 + 258), spec[0], fill=(244, 239, 230, 255))
    sheet.save(SHEET_OUT)
    print(f"[OK] Rendered 8 v6.2 hybrid previews -> {SHEET_OUT}")


if __name__ == "__main__":
    main()
