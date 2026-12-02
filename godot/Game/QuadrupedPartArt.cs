#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

public static class QuadrupedPartArt
{
    public readonly record struct PaletteLut(
        Color Outline, Color Shadow, Color Mid, Color Hi, Color Belly, Color Accent);

    private static readonly Dictionary<string, PaletteLut> Luts = new(StringComparer.Ordinal)
    {
        ["tide"] = new(new Color("1c1e26"), new Color("2a5c8a"), new Color("4caed8"), new Color("94e2f4"), new Color("f8f0da"), new Color("76ecff")),
        ["ember"] = new(new Color("1c1e26"), new Color("98362a"), new Color("f27e38"), new Color("ffc05c"), new Color("fceac2"), new Color("ffa648")),
        ["bloom"] = new(new Color("1c1e26"), new Color("2e6c4e"), new Color("5cc080"), new Color("b0ea98"), new Color("f8f0da"), new Color("bcf476")),
        ["gale"] = new(new Color("1c1e26"), new Color("926226"), new Color("eeb242"), new Color("ffe080"), new Color("fcf4d4"), new Color("ffec6e")),
        ["stone"] = new(new Color("1c1e26"), new Color("52586c"), new Color("98a0b2"), new Color("d8dce2"), new Color("f4eee0"), new Color("e0d6b8")),
        ["umbra"] = new(new Color("1c1e26"), new Color("4e347c"), new Color("9868d4"), new Color("cca4f2"), new Color("f2e8f6"), new Color("d492ff")),
    };

    public static PaletteLut GetLut(string classId) => Luts.GetValueOrDefault(classId, Luts["tide"]);

    public static ImageTexture BuildBodyTexture(string classId, string rig)
    {
        PaletteLut lut = GetLut(classId);
        var img = Image.CreateEmpty(64, 48, false, Image.Format.Rgba8);
        bool box = rig == "chibi_cube_husk";

        // Quadruped horizontal chubby egg/bean-loaf torso (wider than tall)
        for (int y = 4; y < 44; y++)
        {
            for (int x = 6; x < 58; x++)
            {
                float nx = (x - 32f) / 22f;
                float ny = (y - 25f) / 15f;
                bool inside = box ? (Mathf.Abs(nx) < 0.92f && Mathf.Abs(ny) < 0.88f) : (nx * nx + ny * ny <= 1.0f);
                if (!inside) continue;

                Color c = lut.Mid;
                if (ny > 0.25f && nx > -0.6f && nx < 0.65f) c = lut.Belly;
                else if (nx + ny < -0.35f) c = lut.Hi;
                else if (nx + ny > 0.45f) c = lut.Shadow;
                img.SetPixel(x, y, c);
            }
        }
        ApplySelOutAndRim(img, lut);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildEarOrCrestTexture(string classId, string partShape)
    {
        PaletteLut lut = GetLut(classId);
        var img = Image.CreateEmpty(48, 36, false, Image.Format.Rgba8);

        if (partShape == "cracked_halo")
        {
            DrawBand(img, 10, 14, 18, 17, new Color("ffd866"));
            DrawBand(img, 24, 14, 34, 17, new Color("ffd866"));
        }
        else if (partShape == "sutured_sprout" || partShape == "plumed_spine")
        {
            DrawEllipse(img, 18, 20, 7, 5, lut.Hi);
            DrawEllipse(img, 29, 17, 7, 5, lut.Mid);
            DrawBand(img, 18, 25, 29, 27, new Color("dc3646"));
        }
        else if (partShape == "bone_mitre" || partShape == "riveted_horn")
        {
            DrawTriangle(img, 24, 5, 16, 28, 32, 28, new Color("f4eed8"));
        }
        else
        {
            DrawTriangle(img, 14, 6, 8, 28, 20, 26, lut.Mid);
            DrawTriangle(img, 32, 6, 26, 26, 38, 28, lut.Hi);
        }
        ApplySelOutAndRim(img, lut);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildLegTexture(string classId, string accentHex)
    {
        PaletteLut lut = GetLut(classId);
        Color accent = Color.FromHtml(string.IsNullOrEmpty(accentHex) ? "#7dcfa6" : accentHex);
        var img = Image.CreateEmpty(20, 20, false, Image.Format.Rgba8);
        DrawEllipse(img, 10, 10, 5.5f, 6.5f, lut.Mid.Lerp(accent, 0.25f));
        ApplySelOutAndRim(img, lut);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildTailTexture(string classId, string shape)
    {
        PaletteLut lut = GetLut(classId);
        var img = Image.CreateEmpty(36, 36, false, Image.Format.Rgba8);
        DrawBand(img, 24, 24, 14, 14, lut.Shadow);
        if (shape == "fuse_wick")
        {
            DrawEllipse(img, 12, 12, 6, 6, new Color("ff783a"));
            DrawEllipse(img, 12, 11, 3, 3, new Color("ffe270"));
        }
        else if (shape == "censer_mace" || shape == "suture_cord")
        {
            DrawEllipse(img, 12, 15, 6, 6, lut.Hi);
            DrawEllipse(img, 12, 15, 2.5f, 2.5f, new Color("dc3646"));
        }
        else
        {
            DrawTriangle(img, 6, 8, 18, 12, 12, 22, lut.Hi);
        }
        ApplySelOutAndRim(img, lut);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildMantleTexture(string classId, string shape)
    {
        PaletteLut lut = GetLut(classId);
        var img = Image.CreateEmpty(48, 36, false, Image.Format.Rgba8);
        if (shape == "grafted_bastion" || shape == "salted_shell")
        {
            DrawEllipse(img, 24, 19, 14, 10, new Color("e8dfcc"));
            DrawEllipse(img, 22, 17, 10, 7, lut.Hi);
        }
        else if (shape == "wing_cape" || shape == "tattered_shroud")
        {
            DrawTriangle(img, 8, 12, 28, 10, 16, 28, lut.Shadow);
        }
        else
        {
            DrawEllipse(img, 23, 19, 13, 9, lut.Shadow);
            DrawEllipse(img, 21, 16, 5, 3, lut.Hi);
        }
        ApplySelOutAndRim(img, lut);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildEyesTexture(string expr, string eyesShape)
    {
        var img = Image.CreateEmpty(44, 24, false, Image.Format.Rgba8);
        var ink = new Color("1c1e26");
        var white = new Color("fcfaf6");
        var blush = new Color("f4868a");
        var crimson = new Color("dc3848");
        var gold = new Color("fcd45c");

        DrawEllipse(img, 11, 16, 3f, 1.8f, blush);
        DrawEllipse(img, 33, 16, 3f, 1.8f, blush);

        if (expr == "blink")
        {
            DrawBand(img, 11, 12, 17, 13, ink);
            DrawBand(img, 27, 12, 33, 13, ink);
        }
        else if (expr == "attack")
        {
            DrawEllipse(img, 14, 11, 3.8f, 3.8f, white);
            DrawEllipse(img, 30, 11, 3.8f, 3.8f, white);
            DrawEllipse(img, 15, 11, 1.8f, 2f, ink);
            DrawEllipse(img, 31, 11, 1.8f, 2f, ink);
        }
        else
        {
            float h = expr == "ready" ? 2.6f : 3.6f;
            DrawEllipse(img, 14, 11, 3.2f, h, ink);
            DrawEllipse(img, 30, 11, 3.2f, h, ink);
            Color glint = expr == "cast" ? gold : white;
            img.SetPixel(13, 9, glint); img.SetPixel(14, 9, glint);
            img.SetPixel(29, 9, glint); img.SetPixel(30, 9, glint);
        }

        if (eyesShape == "third_eye_brow" || eyesShape == "cinder_sockets")
        {
            DrawEllipse(img, 22, 5, 3f, 2.2f, crimson);
            img.SetPixel(22, 5, ink);
        }
        else if (eyesShape == "stitched_pearls")
        {
            DrawBand(img, 9, 17, 17, 17, crimson);
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildMawTexture(string expr)
    {
        var img = Image.CreateEmpty(24, 16, false, Image.Format.Rgba8);
        var ink = new Color("1c1e26");
        if (expr == "attack" || expr == "cast")
        {
            DrawEllipse(img, 12, 8, 4.5f, 2.8f, ink);
            img.SetPixel(10, 6, Colors.White);
            img.SetPixel(14, 6, Colors.White);
        }
        else if (expr == "ready")
        {
            DrawBand(img, 8, 8, 16, 9, ink);
        }
        else
        {
            img.SetPixel(9, 7, ink); img.SetPixel(10, 8, ink); img.SetPixel(11, 7, ink);
            img.SetPixel(12, 8, ink); img.SetPixel(13, 7, ink);
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static void DrawEllipse(Image img, float cx, float cy, float rx, float ry, Color col)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x - cx) / Math.Max(0.5f, rx);
                float ny = (y - cy) / Math.Max(0.5f, ry);
                if (nx * nx + ny * ny <= 1f) img.SetPixel(x, y, col);
            }
    }

    private static void DrawBand(Image img, int x0, int y0, int x1, int y1, Color col)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        int steps = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
        for (int i = 0; i <= steps; i++)
        {
            int px = Math.Clamp((int)Mathf.Lerp(x0, x1, i / (float)steps), 0, w - 1);
            int py = Math.Clamp((int)Mathf.Lerp(y0, y1, i / (float)steps), 0, h - 1);
            img.SetPixel(px, py, col);
        }
    }

    private static void DrawTriangle(Image img, float x0, float y0, float x1, float y1, float x2, float y2, Color col)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        float Edge(float ax, float ay, float bx, float by, float px, float py) => (px - ax) * (by - ay) - (py - ay) * (bx - ax);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float e0 = Edge(x0, y0, x1, y1, x, y);
                float e1 = Edge(x1, y1, x2, y2, x, y);
                float e2 = Edge(x2, y2, x0, y0, x, y);
                if ((e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0))
                    img.SetPixel(x, y, col);
            }
    }

    private static void ApplySelOutAndRim(Image img, PaletteLut lut)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        var orig = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        orig.CopyFrom(img);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (orig.GetPixel(x, y).A > 0.1f) continue;
                bool adj = (x > 0 && orig.GetPixel(x - 1, y).A > 0.1f)
                    || (x < w - 1 && orig.GetPixel(x + 1, y).A > 0.1f)
                    || (y > 0 && orig.GetPixel(x, y - 1).A > 0.1f)
                    || (y < h - 1 && orig.GetPixel(x, y + 1).A > 0.1f);
                if (adj) img.SetPixel(x, y, lut.Outline);
            }
        }
    }
}
