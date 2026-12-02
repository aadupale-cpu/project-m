#!/usr/bin/env python3
"""
Renders crisp nearest-neighbor Old (1x) vs New Pixel-Style (4x) contact sheets for:
  1. All 23 modular bodies (bodies_old_vs_new.png)
  2. All 216 modular parts across all 6 slots (parts_<slot>_old_vs_new.png + all_216_parts_master_old_vs_new.png)
  3. Pure & cross-bred hybrid assembled creatures (assembled_creatures_old_vs_new.png)
"""
import os
from PIL import Image, ImageDraw

REPO = "/storage/emulated/0/prj/project-m"
ASSETS_OLD = os.path.join(REPO, "godot/Assets")
ASSETS_NEW = os.path.join(REPO, "godot/Assets/pixel_style")
OUT_DIR = os.path.join(REPO, "assets/previews/pixel_style_contact_sheets")
os.makedirs(OUT_DIR, exist_ok=True)

CLASSES = [
    ("Class_01 Ichor",  (28,30,38), (42,92,138),  (76,174,216),  (148,226,244), (248,240,218), (118,236,255)),
    ("Class_02 Pyre",   (28,30,38), (152,54,42),  (242,126,56),  (255,192,92),  (252,234,194), (255,166,72)),
    ("Class_03 Spore",  (28,30,38), (46,108,78),  (92,192,128),  (176,234,152), (248,240,218), (188,244,118)),
    ("Class_04 Nerve",  (28,30,38), (146,98,38),  (238,178,66),  (255,224,128), (252,244,212), (255,236,110)),
    ("Class_05 Marrow", (28,30,38), (82,88,108),  (152,160,178), (216,220,226), (244,238,224), (224,214,184)),
    ("Class_06 Choir",  (28,30,38), (78,52,124),  (152,104,212), (204,164,242), (242,232,246), (212,146,255)),
]

SLOTS = ["eyes", "ears", "mouth", "horn", "back", "tail"]

BG = (20, 22, 30, 255)
CARD_BG = (30, 34, 46, 255)
CARD_BORDER = (66, 76, 102, 255)
TXT_MAIN = (238, 240, 246, 255)
TXT_MUTED = (158, 168, 192, 255)
TXT_ACCENT = (124, 232, 180, 255)

def lerp_rgb(a, b, t):
    t = max(0.0, min(1.0, t))
    return (int(a[0]+(b[0]-a[0])*t), int(a[1]+(b[1]-a[1])*t), int(a[2]+(b[2]-a[2])*t))

def shader_recolor(img, pal, secondary_override=None):
    outline, shadow, primary, highlight, belly, secondary = pal[1:]
    if secondary_override is not None:
        secondary = secondary_override
    out = img.convert("RGBA")
    px = out.load()
    w, h = out.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 115:
                px[x, y] = (0, 0, 0, 0)
                continue
            sr, sg, sb = r/255.0, g/255.0, b/255.0
            chroma = max(sr, sg, sb) - min(sr, sg, sb)
            luma = 0.299*sr + 0.587*sg + 0.114*sb
            if luma < 0.20 and chroma < 0.15:
                nr, ng, nb = outline
            elif luma > 0.92 and chroma < 0.12:
                nr, ng, nb = r, g, b
            elif sr > 0.52 and sb > 0.48 and sg < 0.35:
                t = max(0.0, min(1.0, (luma - 0.25) / 0.45))
                lo = tuple(min(255, int(c*0.68)) for c in secondary)
                hi = tuple(min(255, int(c*1.08)) for c in secondary)
                nr, ng, nb = lerp_rgb(lo, hi, t)
            elif chroma < 0.22:
                if luma < 0.42:
                    nr, ng, nb = lerp_rgb(shadow, primary, (luma - 0.16)/0.26)
                elif luma < 0.72:
                    nr, ng, nb = lerp_rgb(primary, highlight, (luma - 0.42)/0.30)
                else:
                    nr, ng, nb = lerp_rgb(highlight, belly, (luma - 0.72)/0.18)
            else:
                nr, ng, nb = r, g, b
            px[x, y] = (nr, ng, nb, 255)
    return out

def fit_nearest(img, max_w, max_h):
    scale = min(max_w / img.width, max_h / img.height)
    tw = max(1, round(img.width * scale))
    th = max(1, round(img.height * scale))
    return img.resize((tw, th), Image.Resampling.NEAREST)

def render_bodies_sheet():
    cols = 4
    rows = 6  # 23 bodies
    cell_w, cell_h = 370, 176
    pad = 16
    hdr_h = 54
    sheet = Image.new("RGBA", (pad + cols*(cell_w+pad), hdr_h + pad + rows*(cell_h+pad)), BG)
    draw = ImageDraw.Draw(sheet)
    draw.text((pad, 18), "PROJECT MENAGERIE - ALL 23 MODULAR BODIES: OLD (64x48) vs NEW PIXEL-STYLE (256x192, 4x UNIFORM GRID)", fill=TXT_MAIN)

    for i in range(23):
        c = i % cols
        r = i // cols
        x0 = pad + c * (cell_w + pad)
        y0 = hdr_h + pad + r * (cell_h + pad)
        draw.rounded_rectangle([x0, y0, x0+cell_w, y0+cell_h], radius=8, fill=CARD_BG, outline=CARD_BORDER, width=1)

        pal = CLASSES[i % 6]
        body_id = f"body_{i+1:02d}"
        old_spr = shader_recolor(Image.open(os.path.join(ASSETS_OLD, "bodies", f"{body_id}.png")), pal)
        new_spr = shader_recolor(Image.open(os.path.join(ASSETS_NEW, "bodies", f"{body_id}.png")), pal)

        old_fit = old_spr.resize((152, 114), Image.Resampling.NEAREST)
        new_fit = new_spr.resize((152, 114), Image.Resampling.NEAREST)

        draw.text((x0 + 12, y0 + 8), f"{body_id} ({pal[0]})", fill=TXT_MAIN)
        draw.text((x0 + 48, y0 + 26), "OLD 1x", fill=TXT_MUTED)
        draw.text((x0 + 228, y0 + 26), "NEW 4x", fill=TXT_ACCENT)

        sheet.alpha_composite(old_fit, (x0 + 18, y0 + 46))
        sheet.alpha_composite(new_fit, (x0 + 196, y0 + 46))

    out_p = os.path.join(OUT_DIR, "01_bodies_old_vs_new.png")
    sheet.save(out_p)
    return out_p

def render_slot_sheets_and_master():
    slot_paths = []
    master_strips = []

    for slot in SLOTS:
        cols = 6  # v01..v06
        rows = 6  # Class_01..Class_06
        cell_w, cell_h = 256, 138
        pad = 12
        hdr_h = 50
        sheet = Image.new("RGBA", (pad + cols*(cell_w+pad), hdr_h + pad + rows*(cell_h+pad)), BG)
        draw = ImageDraw.Draw(sheet)
        draw.text((pad, 16), f"SLOT: {slot.upper()} (36 PARTS) - LEFT: OLD 1x | RIGHT: NEW PIXEL-STYLE 4x", fill=TXT_MAIN)

        for c_idx in range(6):
            pal = CLASSES[c_idx]
            for v_idx in range(6):
                x0 = pad + v_idx * (cell_w + pad)
                y0 = hdr_h + pad + c_idx * (cell_h + pad)
                draw.rounded_rectangle([x0, y0, x0+cell_w, y0+cell_h], radius=6, fill=CARD_BG, outline=CARD_BORDER, width=1)

                part_id = f"{slot}_c0{c_idx+1}_v0{v_idx+1}"
                old_spr = shader_recolor(Image.open(os.path.join(ASSETS_OLD, "parts", slot, f"{part_id}.png")), pal)
                new_spr = shader_recolor(Image.open(os.path.join(ASSETS_NEW, "parts", slot, f"{part_id}.png")), pal)

                old_fit = fit_nearest(old_spr, 108, 92)
                new_fit = fit_nearest(new_spr, 108, 92)

                draw.text((x0 + 8, y0 + 6), f"{part_id}", fill=TXT_MAIN)
                draw.text((x0 + 196, y0 + 6), "OLD|NEW", fill=TXT_MUTED)
                draw.line([(x0 + 128, y0 + 28), (x0 + 128, y0 + cell_h - 8)], fill=(52, 58, 78, 255), width=1)

                sheet.alpha_composite(old_fit, (x0 + 64 - old_fit.width//2, y0 + 80 - old_fit.height//2))
                sheet.alpha_composite(new_fit, (x0 + 192 - new_fit.width//2, y0 + 80 - new_fit.height//2))

        sp = os.path.join(OUT_DIR, f"02_parts_{slot}_old_vs_new.png")
        sheet.save(sp)
        slot_paths.append(sp)
        master_strips.append(sheet)

    # Combine all 6 slot sheets (216 parts total) into a 2x3 master grid
    sw, sh = master_strips[0].size
    master = Image.new("RGBA", (sw * 2 + 24, sh * 3 + 32), (14, 16, 22, 255))
    for idx, strip in enumerate(master_strips):
        mx = 8 + (idx % 2) * (sw + 8)
        my = 8 + (idx // 2) * (sh + 8)
        master.alpha_composite(strip, (mx, my))
    mp = os.path.join(OUT_DIR, "03_all_216_parts_master_old_vs_new.png")
    master.save(mp)
    return slot_paths, mp

def assemble_creature(base_dir, pixel_size, body_idx, primary_cls_idx, slot_parts, harmony_accent=False, canvas_sz=360):
    band = body_idx // 6
    step = body_idx % 6
    w = (0.96 + step*0.04) if band==0 else (1.18 + step*0.04) if band==1 else (0.90 + step*0.03) if band==2 else (1.12 + step*0.05)
    h = (0.88 + step*0.025) if band==0 else (0.76 + step*0.02) if band==1 else (1.04 + step*0.04) if band==2 else (0.94 + step*0.035)
    arch = (step - 2.5) * 0.02
    ps = 0.94 + (step % 3) * 0.06
    pal = CLASSES[primary_cls_idx]

    out_px_world = 0.0045
    scale_mult = round(pixel_size / out_px_world)
    canvas = Image.new("RGBA", (canvas_sz, canvas_sz), (0, 0, 0, 0))
    cx, cy = canvas_sz // 2 + 10, canvas_sz // 2 + 24

    def paste_centered(spr, wx, wy, sx, sy, rot_deg=0):
        tw = max(1, round(spr.width * scale_mult * sx))
        th = max(1, round(spr.height * scale_mult * sy))
        s = spr.resize((tw, th), Image.Resampling.NEAREST)
        if abs(rot_deg) > 0.5:
            s = s.rotate(rot_deg, resample=Image.Resampling.NEAREST, expand=True)
        px_x = round(cx + wx / out_px_world - s.width / 2)
        px_y = round(cy - wy / out_px_world - s.height / 2)
        canvas.alpha_composite(s, (px_x, px_y))

    slots_sorted = [
        ("back",  -0.11*w, (0.17+arch)*h,     ps, ps, -6+step),
        ("tail",  -0.37*w, (0.03+arch*0.5)*h, ps, ps, 8-step*2),
        ("BODY",  0.0,     0.0,               w,  h,  0),
        ("ears",  -0.02*w, (0.29+arch)*h,     ps, ps, 0),
        ("horn",   0.08*w, (0.35+arch)*h,     ps, ps, -4+step),
        ("eyes",   0.19*w, (0.09+arch*0.5)*h, ps, ps, 0),
        ("mouth",  0.23*w, (-0.05+arch*0.3)*h,ps, ps, 0),
    ]
    for name, wx, wy, sx, sy, rot in slots_sorted:
        if name == "BODY":
            p = os.path.join(base_dir, "bodies", f"body_{body_idx+1:02d}.png")
            spr = shader_recolor(Image.open(p), pal)
        else:
            pc, pv = slot_parts[name]
            p = os.path.join(base_dir, "parts", name, f"{name}_c0{pc+1}_v0{pv+1}.png")
            sec = CLASSES[pc][6] if harmony_accent and pc != primary_cls_idx else None
            spr = shader_recolor(Image.open(p), pal, sec)
        paste_centered(spr, wx, wy, sx, sy, rot)
    return canvas

def render_assembled_sheet():
    builds = [
        ("pure_01 Brine-Tot (Ichor Pure)", 0, 0, {s:(0,0) for s in SLOTS}, False),
        ("pure_08 Fever-Pup (Pyre Pure)",  7, 1, {s:(1,1) for s in SLOTS}, False),
        ("pure_15 Moss-Kin (Spore Pure)",  13, 2, {s:(2,2) for s in SLOTS}, False),
        ("pure_22 Twitch-Pip (Nerve Pure)",9, 3, {s:(3,3) for s in SLOTS}, False),
        ("pure_29 Marrow-Cub (Marrow Pure)",19,4, {s:(4,4) for s in SLOTS}, False),
        ("pure_36 Hymn-Doll (Choir Pure)", 22, 5, {s:(5,5) for s in SLOTS}, False),
        ("Bred Hybrid A (Ichor x Pyre)",   5, 0, {"eyes":(1,3),"ears":(0,2),"mouth":(1,1),"horn":(1,0),"back":(0,4),"tail":(1,2)}, True),
        ("Bred Hybrid B (Spore x Choir)",  15, 2, {"eyes":(5,5),"ears":(2,0),"mouth":(5,1),"horn":(5,2),"back":(2,1),"tail":(5,0)}, True),
        ("Bred Hybrid C (Marrow x Nerve)", 20, 4, {"eyes":(3,1),"ears":(3,4),"mouth":(4,0),"horn":(3,0),"back":(4,2),"tail":(3,3)}, True),
    ]
    cols = 3
    rows = 3
    cell_w, cell_h = 500, 290
    pad = 16
    hdr_h = 54
    sheet = Image.new("RGBA", (pad + cols*(cell_w+pad), hdr_h + pad + rows*(cell_h+pad)), BG)
    draw = ImageDraw.Draw(sheet)
    draw.text((pad, 18), "PROJECT MENAGERIE - ASSEMBLED CREATURES (6 PURE CASTES + 3 CROSS-BRED HYBRIDS): OLD 1x vs NEW PIXEL-STYLE 4x", fill=TXT_MAIN)

    for idx, (title, b_idx, p_cls, sparts, harm) in enumerate(builds):
        c = idx % cols
        r = idx // cols
        x0 = pad + c * (cell_w + pad)
        y0 = hdr_h + pad + r * (cell_h + pad)
        draw.rounded_rectangle([x0, y0, x0+cell_w, y0+cell_h], radius=8, fill=CARD_BG, outline=CARD_BORDER, width=1)

        old_c = assemble_creature(ASSETS_OLD, 0.018, b_idx, p_cls, sparts, harm, 340).resize((230, 230), Image.Resampling.NEAREST)
        new_c = assemble_creature(ASSETS_NEW, 0.0045, b_idx, p_cls, sparts, harm, 340).resize((230, 230), Image.Resampling.NEAREST)

        draw.text((x0 + 12, y0 + 10), title, fill=TXT_MAIN)
        draw.text((x0 + 78, y0 + 30), "OLD (1x)", fill=TXT_MUTED)
        draw.text((x0 + 312, y0 + 30), "NEW PIXEL-STYLE (4x)", fill=TXT_ACCENT)
        draw.line([(x0 + 250, y0 + 34), (x0 + 250, y0 + cell_h - 10)], fill=(52, 58, 78, 255), width=1)

        sheet.alpha_composite(old_c, (x0 + 10, y0 + 48))
        sheet.alpha_composite(new_c, (x0 + 258, y0 + 48))

    ap = os.path.join(OUT_DIR, "04_assembled_creatures_old_vs_new.png")
    sheet.save(ap)
    return ap

if __name__ == "__main__":
    b_path = render_bodies_sheet()
    s_paths, m_path = render_slot_sheets_and_master()
    a_path = render_assembled_sheet()
    print("Generated contact sheets:")
    for p in [b_path] + s_paths + [m_path, a_path]:
        print(" ", p)
