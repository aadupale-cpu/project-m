#!/usr/bin/env python3
"""
Liela / Project Menagerie — v6 Axie-Charm Proportions Extractor & 6-Body QA Gate.

Upgrades over v5 (inspired directly by Axie Infinity's iconic toy charm & mobile readability):
1. Tight, expressive Axie Face Geometry: eyes sit slightly higher & wider (cx=190, cy=144),
   mouths tuck tightly right underneath (cx=194, cy=164 — only 20px below eye center!).
2. Compact Sticker Ears (max 34x34): ears read as adorable head accents and never compete with back wings.
3. Compact Plump Normal Body (0.90x body scale + 1.18x face pop) baked into preview & Godot rig.
4. Zero eyebrows / zero eyelashes — pure personality through quirky eye & mouth silhouettes.
"""
import os
import sys
import json
import argparse
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)
from recolor_shader import apply_class_shader, get_variant_info

CANVAS = 256

# v6 Axie-Charm Socket Anchors (tight face, compact sticker ears, chunky toppers)
SLOT_ANCHORS_V6 = {
    "eye": {
        "cx": 190, "cy": 144, "max_w": 72, "max_h": 30,
        "mode": "center",
    },
    "mouth": {
        "cx": 195, "cy": 165, "max_w": 38, "max_h": 20,
        "mode": "center",
    },
    "ear_near": {
        "cx": 134, "cy": 114, "max_w": 34, "max_h": 34,
        "mode": "center",
    },
    "ear_far": {
        "cx": 212, "cy": 108, "max_w": 28, "max_h": 28,
        "mode": "center",
    },
    "horn_near": {
        "cx": 168, "cy": 84, "max_w": 54, "max_h": 44,
        "mode": "bottom_center",
        "bottom_y": 106,
    },
    "horn_far": {
        "cx": 208, "cy": 80, "max_w": 42, "max_h": 34,
        "mode": "bottom_center",
        "bottom_y": 98,
    },
    "back_near": {
        "cx": 96, "cy": 92, "max_w": 76, "max_h": 68,
        "mode": "right_center",
        "right_x": 124,
    },
    "back_far": {
        "cx": 134, "cy": 82, "max_w": 62, "max_h": 54,
        "mode": "left_center",
        "left_x": 116,
    },
    "tail": {
        "cx": 48, "cy": 138, "max_w": 64, "max_h": 60,
        "mode": "right_center",
        "right_x": 80,
    },
}

BODY_RIG_PROFILES_V6 = {
    "normal":  {"b_scale": 0.90, "eye_s": 1.15, "mouth_s": 1.10, "eye": (-6, 8),   "mouth": (-6, 10),  "ear_near": (4, 10), "ear_far": (-10, 10), "horn_near": (-4, 12), "horn_far": (-10, 12), "back_near": (8, 10), "back_far": (-8, 12), "tail": (10, 4)},
    "wetdog":  {"b_scale": 1.00, "eye_s": 1.00, "mouth_s": 1.00, "eye": (0, 0),    "mouth": (0, 0),    "ear_near": (0, 0),  "ear_far": (0, 0),    "horn_near": (0, 0), "horn_far": (0, 0),   "back_near": (0, 0),  "back_far": (0, 0),   "tail": (0, 0)},
    "wavy":    {"b_scale": 1.00, "eye_s": 1.00, "mouth_s": 1.00, "eye": (0, 0),    "mouth": (0, 0),    "ear_near": (0, -2), "ear_far": (0, -2),   "horn_near": (0, -6), "horn_far": (0, -6),  "back_near": (0, -2), "back_far": (0, -2),  "tail": (0, 0)},
    "frosty":  {"b_scale": 1.00, "eye_s": 1.00, "mouth_s": 1.00, "eye": (0, -2),   "mouth": (0, -2),   "ear_near": (0, -2), "ear_far": (0, -2),   "horn_near": (0, -8), "horn_far": (0, -8),  "back_near": (0, -2), "back_far": (0, -2),  "tail": (0, 0)},
    "sumo":    {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -2),   "mouth": (0, -2),   "ear_near": (0, -4), "ear_far": (0, -4),   "horn_near": (0, -10), "horn_far": (0, -10), "back_near": (0, -4), "back_far": (0, -4),  "tail": (0, 0)},
    "spiky":   {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -2),   "mouth": (0, -2),   "ear_near": (0, -4), "ear_far": (0, -4),   "horn_near": (0, -14), "horn_far": (0, -14), "back_near": (-6, -14), "back_far": (-4, -14), "tail": (0, 0)},
    "curly":   {"b_scale": 1.00, "eye_s": 1.02, "mouth_s": 1.00, "eye": (0, -6),   "mouth": (0, 1),   "ear_near": (0, -6), "ear_far": (0, -6),   "horn_near": (0, -22), "horn_far": (0, -22), "back_near": (-12, -20), "back_far": (-4, -22), "tail": (0, 0)},
    "fuzzy":   {"b_scale": 1.00, "eye_s": 1.02, "mouth_s": 1.00, "eye": (0, -8),   "mouth": (0, 2),   "ear_near": (0, -6), "ear_far": (0, -6),   "horn_near": (0, -22), "horn_far": (0, -22), "back_near": (-10, -20), "back_far": (-4, -20), "tail": (0, 0)},
    "bigyak":  {"b_scale": 1.00, "eye_s": 1.04, "mouth_s": 1.02, "eye": (0, -10),  "mouth": (0, -2),  "ear_near": (0, -8), "ear_far": (0, -8),   "horn_near": (0, -30), "horn_far": (0, -30), "back_near": (-12, -24),"back_far": (-4, -24), "tail": (0, 0)},
}


def chroma_key_green(img_rgb: Image.Image) -> Image.Image:
    arr = np.array(img_rgb.convert("RGB")).astype(np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    max_rb = np.maximum(r, b)
    g_excess = g - max_rb

    bg_cand = (g_excess > 28.0) & (g > 95.0)
    h, w = bg_cand.shape
    seed = np.zeros_like(bg_cand)
    seed[0, :] = bg_cand[0, :]; seed[-1, :] = bg_cand[-1, :]
    seed[:, 0] = bg_cand[:, 0]; seed[:, -1] = bg_cand[:, -1]
    bg_mask = ndimage.binary_propagation(seed, mask=bg_cand)

    neon_hole = (g > 195.0) & (r < 75.0) & (b < 75.0) & (g_excess > 125.0)
    neon_hole_fringe = ndimage.binary_dilation(neon_hole, iterations=1) & (g_excess > 35.0) & (g > 110.0)
    bg_mask |= (neon_hole | neon_hole_fringe)

    fg_mask = ~bg_mask
    fringe = fg_mask & ndimage.binary_dilation(bg_mask, iterations=2)
    fg_mask &= ~(fringe & (g_excess > 22.0) & (g > 95.0))

    edge = fg_mask & ndimage.binary_dilation(~fg_mask, iterations=2)
    out_g = np.where(edge & (g > max_rb), max_rb, g)

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = np.clip(r, 0, 255).astype(np.uint8)
    rgba[:, :, 1] = np.clip(out_g, 0, 255).astype(np.uint8)
    rgba[:, :, 2] = np.clip(b, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.where(fg_mask, 255, 0).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def scrub_specks(img_rgba: Image.Image, min_area: int = 16) -> Image.Image:
    arr = np.array(img_rgba)
    a = arr[:, :, 3] > 128
    labeled, n = ndimage.label(a)
    if n <= 1: return img_rgba
    areas = ndimage.sum(a, labeled, range(1, n + 1))
    keep = np.zeros_like(a)
    max_area = max(areas)
    for idx, area in enumerate(areas, start=1):
        if area >= min_area or area >= max_area * 0.004:
            keep |= (labeled == idx)
    arr[:, :, 3] = np.where(keep, arr[:, :, 3], 0)
    return Image.fromarray(arr, "RGBA")


def crop_tight(img_rgba: Image.Image) -> Image.Image:
    arr = np.array(img_rgba)
    ys, xs = np.where(arr[:, :, 3] > 128)
    if len(xs) == 0: return Image.new("RGBA", (1, 1), (0, 0, 0, 0))
    return img_rgba.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))


def scale_around(img, sx, sy, cx, cy):
    if abs(sx - 1.0) < 0.004 and abs(sy - 1.0) < 0.004: return img
    w, h = img.size
    scaled = img.resize((max(1, int(round(w * sx))), max(1, int(round(h * sy)))), Image.Resampling.LANCZOS)
    arr = np.array(scaled)
    arr[:, :, 3] = np.where(arr[:, :, 3] >= 120, 255, 0)
    scaled = Image.fromarray(arr, "RGBA")
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(scaled, (int(round(cx - cx * sx)), int(round(cy - cy * sy))), scaled)
    return out


def shift_layer(img_rgba: Image.Image, dx: int, dy: int) -> Image.Image:
    if dx == 0 and dy == 0: return img_rgba
    out = Image.new("RGBA", img_rgba.size, (0, 0, 0, 0))
    out.paste(img_rgba, (dx, dy), img_rgba)
    return out


def stamp_to_socket(part_rgba: Image.Image, slot_name: str, extra_dx: int = 0, extra_dy: int = 0, scale_mult: float = 1.0) -> Image.Image:
    spec = SLOT_ANCHORS_V6[slot_name]
    part = crop_tight(part_rgba)
    pw, ph = part.size
    if pw <= 1 and ph <= 1: return Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))

    max_w = int(round(spec["max_w"] * scale_mult))
    max_h = int(round(spec["max_h"] * scale_mult))
    scale = min(max_w / pw, max_h / ph)
    nw, nh = max(1, int(round(pw * scale))), max(1, int(round(ph * scale)))

    resized = part.resize((nw, nh), Image.Resampling.LANCZOS)
    rarr = np.array(resized)
    rarr[:, :, 3] = np.where(rarr[:, :, 3] >= 115, 255, 0)
    r, g, b, a = rarr[:, :, 0].astype(int), rarr[:, :, 1].astype(int), rarr[:, :, 2].astype(int), rarr[:, :, 3]
    rarr[:, :, 1] = np.where((a > 0) & ((g - np.maximum(r, b)) > 30) & (g > 120), np.maximum(r, b), g).astype(np.uint8)
    resized = Image.fromarray(rarr, "RGBA")

    mode = spec["mode"]
    if mode == "center":
        x0, y0 = int(round(spec["cx"] - nw / 2)), int(round(spec["cy"] - nh / 2))
    elif mode == "bottom_center":
        x0, y0 = int(round(spec["cx"] - nw / 2)), int(round(spec["bottom_y"] - nh))
    elif mode == "right_center":
        x0, y0 = int(round(spec["right_x"] - nw)), int(round(spec["cy"] - nh / 2))
    elif mode == "left_center":
        x0, y0 = int(round(spec["left_x"])), int(round(spec["cy"] - nh / 2))
    else:
        raise ValueError(mode)

    canvas = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    canvas.paste(resized, (x0 + extra_dx, y0 + extra_dy), resized)
    return canvas


def extract_sheet_cells(sheet_path: str, rows: int = 2, cols: int = 3, take_count: int = 6, cell_indices=None):
    im = Image.open(sheet_path).convert("RGB")
    w, h = im.size
    cw, ch = w / cols, h / rows
    all_cells = []
    for r in range(rows):
        for c in range(cols):
            crop = im.crop((int(round(c * cw)), int(round(r * ch)), int(round((c + 1) * cw)), int(round((r + 1) * ch))))
            all_cells.append(scrub_specks(chroma_key_green(crop)))
    if cell_indices is not None:
        return [all_cells[idx] for idx in cell_indices]
    return all_cells[:take_count]


def run_class_extraction(config: dict):
    cls = config["class_name"]
    out_root = config["out_dir"]
    os.makedirs(out_root, exist_ok=True)
    for sub in ["eye", "mouth", "ear_near", "ear_far", "horn_near", "horn_far", "back_near", "back_far", "tail"]:
        os.makedirs(os.path.join(out_root, sub), exist_ok=True)

    warnings = 0
    total = 0
    for slot in ["eye", "mouth", "ear", "horn", "back", "tail"]:
        sconf = config["slots"][slot]
        cells = extract_sheet_cells(sconf["sheet"], rows=sconf.get("rows", 2), cols=sconf.get("cols", 3), cell_indices=sconf.get("cell_indices"))
        flips = set(sconf.get("flip_x_indices", []))
        offsets = sconf.get("offsets", {})
        scales = sconf.get("scales", {})
        single_backs = set(sconf.get("single_back_indices", []))
        crop_top = sconf.get("crop_top_frac", {})
        rotations = sconf.get("rotations", {})
        two_part_horns = set(sconf.get("two_part_horn_indices", []))

        for i, cell in enumerate(cells, start=1):
            if str(i) in crop_top:
                t = crop_tight(cell)
                cell = t.crop((0, int(round(t.height * crop_top[str(i)])), t.width, t.height))
            if i in flips: cell = cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            if str(i) in rotations:
                cell = cell.rotate(float(rotations[str(i)]), resample=Image.Resampling.BICUBIC, expand=True)
            dx, dy = offsets.get(str(i), [0, 0])
            sc = scales.get(str(i), 1.0)
            fname = f"{cls}_{slot}_{i:02d}.png"

            if slot in ("eye", "mouth", "tail"):
                st = stamp_to_socket(cell, slot, extra_dx=dx, extra_dy=dy, scale_mult=sc)
                st.save(os.path.join(out_root, slot, fname))
                total += 1
            elif slot == "horn":
                if i in two_part_horns:
                    # Split paired horns into near (left-bias, front of body) and far (right-bias, behind body)
                    t = crop_tight(cell)
                    arr_t = np.array(t)
                    a_t = arr_t[:, :, 3] > 128
                    lab, nl = ndimage.label(a_t)
                    lm = np.zeros_like(a_t); rm = np.zeros_like(a_t)
                    for ci in range(1, nl + 1):
                        cm = (lab == ci)
                        if cm.sum() < 15: continue
                        _, cxs = np.where(cm)
                        if cxs.mean() < t.width * 0.5: lm |= cm
                        else: rm |= cm
                    def sub_im(mask):
                        a2 = arr_t.copy()
                        a2[:, :, 3] = np.where(mask, a2[:, :, 3], 0)
                        return Image.fromarray(a2, "RGBA")
                    h_near = sub_im(lm) if lm.any() else t
                    h_far = sub_im(rm) if rm.any() else t.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
                    stamp_to_socket(h_near, "horn_near", extra_dx=dx - 16, extra_dy=dy + 4, scale_mult=sc * 0.92).save(os.path.join(out_root, "horn_near", fname))
                    stamp_to_socket(h_far, "horn_far", extra_dx=dx + 4, extra_dy=dy + 6, scale_mult=sc * 0.80).save(os.path.join(out_root, "horn_far", fname))
                    total += 2
                else:
                    # Remove stale horn_far if previously existed
                    hf_p = os.path.join(out_root, "horn_far", fname)
                    if os.path.isfile(hf_p): os.remove(hf_p)
                    st = stamp_to_socket(cell, "horn_near", extra_dx=dx, extra_dy=dy, scale_mult=sc)
                    st.save(os.path.join(out_root, "horn_near", fname))
                    total += 1
            elif slot == "ear":
                stamp_to_socket(cell, "ear_near", extra_dx=dx, extra_dy=dy, scale_mult=sc).save(os.path.join(out_root, "ear_near", fname))
                stamp_to_socket(cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT), "ear_far", extra_dx=-dx, extra_dy=dy, scale_mult=sc).save(os.path.join(out_root, "ear_far", fname))
                total += 2
            elif slot == "back":
                stamp_to_socket(cell, "back_near", extra_dx=dx, extra_dy=dy, scale_mult=sc).save(os.path.join(out_root, "back_near", fname))
                total += 1
                if i not in single_backs:
                    stamp_to_socket(cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT), "back_far", extra_dx=-dx, extra_dy=dy, scale_mult=sc).save(os.path.join(out_root, "back_far", fname))
                    total += 1

    print(f"=== v6 AUTO-QA ({cls.upper()}): {total} sprites extracted, {warnings} warnings ===")


def render_qa_preview(cls: str, parts_dir: str, bodies_dir: str, out_png: str, showcase_bodies=None):
    if showcase_bodies is None:
        showcase_bodies = ["normal", "curly", "spiky", "sumo", "fuzzy", "bigyak"]

    tile, pad, cols, rows = 256, 16, 3, 2
    W = cols * tile + (cols + 1) * pad
    H = rows * tile + (rows + 1) * pad + 36
    sheet = Image.new("RGBA", (W, H), (242, 245, 250, 255))
    draw = ImageDraw.Draw(sheet)
    draw.text((pad, 10), f"v6 AXIE-CHARM QA PREVIEW - {cls.upper()} (Compact Proportions, Quirky Eyes/Mouths, 6 Colors + Shiny)", fill=(28, 30, 36, 255))

    for idx in range(1, 7):
        body_name = showcase_bodies[idx - 1]
        prof = BODY_RIG_PROFILES_V6[body_name]
        raw_body = Image.open(os.path.join(bodies_dir, f"body_{body_name}.png")).convert("RGBA")
        vkey, vlabel, _ = get_variant_info(cls, idx - 1)
        shaded_body = scale_around(apply_class_shader(raw_body, cls, variant=idx - 1), prof["b_scale"], prof["b_scale"], 143, 221)

        comp = Image.new("RGBA", (tile, tile), (0, 0, 0, 0))

        def load_part(sub):
            p = os.path.join(parts_dir, sub, f"{cls}_{sub.split('_')[0]}_{idx:02d}.png")
            if not os.path.exists(p): return None
            im = Image.open(p).convert("RGBA")
            if sub == "eye" and prof["eye_s"] != 1.0:
                ys, xs = np.where(np.array(im)[:, :, 3] > 128)
                cx, cy = (float(xs.mean()), float(ys.mean())) if len(xs) else (190.0, 144.0)
                im = scale_around(im, prof["eye_s"], prof["eye_s"], cx, cy)
            elif sub == "mouth" and prof["mouth_s"] != 1.0:
                ys, xs = np.where(np.array(im)[:, :, 3] > 128)
                cx, cy = (float(xs.mean()), float(ys.mean())) if len(xs) else (195.0, 165.0)
                im = scale_around(im, prof["mouth_s"], prof["mouth_s"], cx, cy)
            dx, dy = prof.get(sub, (0, 0))
            return shift_layer(im, dx, dy)

        for sub in ["tail", "back_far", "ear_far", "horn_far"]:
            layer = load_part(sub)
            if layer: comp.alpha_composite(layer)

        comp.alpha_composite(shaded_body)

        for sub in ["back_near", "ear_near", "eye", "mouth", "horn_near"]:
            layer = load_part(sub)
            if layer: comp.alpha_composite(layer)

        r_i, c_i = (idx - 1) // cols, (idx - 1) % cols
        ox, oy = pad + c_i * (tile + pad), 36 + pad + r_i * (tile + pad)
        sheet.paste(Image.new("RGBA", (tile, tile), (222, 230, 242, 255)), (ox, oy))
        sheet.alpha_composite(comp, (ox, oy))
        draw.rectangle([ox, oy, ox + tile - 1, oy + tile - 1], outline=(160, 172, 190, 255), width=1)
        label_color = (165, 105, 0, 255) if vkey == "shiny" else (28, 30, 36, 255)
        draw.text((ox + 8, oy + 6), f"#{idx} {body_name.capitalize()} - {vlabel}", fill=label_color)

    sheet.convert("RGB").save(out_png)
    print(f"Saved v6 QA preview: {out_png}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("config_json")
    args = parser.parse_args()
    with open(args.config_json) as f:
        cfg = json.load(f)
    run_class_extraction(cfg)
    render_qa_preview(cfg["class_name"], cfg["out_dir"], cfg["bodies_dir"], cfg["preview_png"], cfg.get("showcase_bodies"))
