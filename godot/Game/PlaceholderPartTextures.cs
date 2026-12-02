#nullable enable
using Godot;
using ProjectMenagerie.Game.Resources;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Generates grayscale + structural accent pixel-art placeholder textures obeying our exact
/// 1px #1c1e26 dark sel-out outline and ~45-55 px/m density rules for Prompt 1 rig verification.
/// </summary>
public static class PlaceholderPartTextures
{
    private static readonly Color Ink = new("1c1e26");
    private static readonly Color ToneShadow = new(0.32f, 0.32f, 0.32f, 1f);
    private static readonly Color ToneMid = new(0.56f, 0.56f, 0.56f, 1f);
    private static readonly Color ToneHi = new(0.78f, 0.78f, 0.78f, 1f);
    private static readonly Color ToneBelly = new(0.86f, 0.86f, 0.86f, 1f);
    private static readonly Color MagentaMask = new(0.88f, 0.20f, 0.78f, 1f);
    private static readonly Color Glint = new(0.97f, 0.97f, 0.97f, 1f);
    private static readonly Color Cheek = new(0.95f, 0.52f, 0.54f, 1f);

    public static ImageTexture BuildBodyTemplate(string silhouetteKind, int variantSeed)
    {
        var img = Image.CreateEmpty(64, 48, false, Image.Format.Rgba8);
        bool box = silhouetteKind == "bastion";
        float rx = silhouetteKind == "elongated" ? 24f : silhouetteKind == "plump" ? 19f : 21f;
        float ry = silhouetteKind == "plump" ? 16f : 14f;

        for (int y = 4; y < 44; y++)
        {
            for (int x = 4; x < 60; x++)
            {
                float nx = (x - 32f) / rx;
                float ny = (y - 25f) / ry;
                bool inside = box ? (Mathf.Abs(nx) < 0.90f && Mathf.Abs(ny) < 0.86f) : (nx * nx + ny * ny <= 1f);
                if (!inside) continue;

                Color col = ToneMid;
                if (ny > 0.26f && Mathf.Abs(nx) < 0.65f) col = ToneBelly;
                else if (nx + ny < -0.32f) col = ToneHi;
                else if (nx + ny > 0.45f) col = ToneShadow;
                if (variantSeed % 3 == 2 && Mathf.Abs(ny) < 0.14f && ((x + y) % 4 == 0)) col = MagentaMask;
                img.SetPixel(x, y, col);
            }
        }
        // Four tiny stubby quadruped leg stubs along bottom silhouette
        foreach (int lx in new[] { 17, 25, 39, 47 })
            DrawEllipse(img, lx, 38, 3.2f, 4.2f, lx > 32 ? ToneMid : ToneShadow);

        ApplyOutline(img);
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture BuildPartTemplate(PartData.PartSlot slot, int variant)
    {
        return slot switch
        {
            PartData.PartSlot.Eyes => BuildEyes(variant),
            PartData.PartSlot.Ears => BuildEars(variant),
            PartData.PartSlot.Mouth => BuildMouth(variant),
            PartData.PartSlot.Horn => BuildHorn(variant),
            PartData.PartSlot.Back => BuildBack(variant),
            _ => BuildTail(variant),
        };
    }

    private static ImageTexture BuildEyes(int variant)
    {
        var img = Image.CreateEmpty(40, 22, false, Image.Format.Rgba8);
        DrawEllipse(img, 11, 14, 2.5f, 1.5f, Cheek);
        DrawEllipse(img, 29, 14, 2.5f, 1.5f, Cheek);
        foreach (int cx in new[] { 13, 27 })
        {
            DrawEllipse(img, cx, 10, 3.5f, variant % 2 == 0 ? 3.5f : 2.6f, Ink);
            img.SetPixel(cx - 1, 8, Glint);
        }
        if (variant % 3 == 1) DrawEllipse(img, 20, 4, 2.4f, 2.0f, MagentaMask);
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildEars(int variant)
    {
        var img = Image.CreateEmpty(44, 30, false, Image.Format.Rgba8);
        if (variant % 2 == 0)
        {
            DrawTriangle(img, 10, 5, 5, 24, 17, 24, ToneMid);
            DrawTriangle(img, 34, 5, 27, 24, 39, 24, ToneHi);
        }
        else
        {
            DrawEllipse(img, 11, 16, 6f, 8f, ToneMid);
            DrawEllipse(img, 33, 16, 6f, 8f, ToneHi);
            DrawEllipse(img, 33, 16, 3f, 4f, MagentaMask);
        }
        ApplyOutline(img);
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildMouth(int variant)
    {
        var img = Image.CreateEmpty(24, 16, false, Image.Format.Rgba8);
        if (variant % 2 == 0)
        {
            img.SetPixel(9, 7, Ink); img.SetPixel(10, 8, Ink); img.SetPixel(11, 7, Ink);
            img.SetPixel(12, 8, Ink); img.SetPixel(13, 7, Ink);
        }
        else
        {
            DrawEllipse(img, 12, 8, 4.2f, 2.6f, Ink);
            img.SetPixel(10, 6, Glint); img.SetPixel(14, 6, Glint);
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildHorn(int variant)
    {
        var img = Image.CreateEmpty(36, 32, false, Image.Format.Rgba8);
        if (variant % 3 == 0)
        {
            DrawTriangle(img, 18, 4, 11, 26, 25, 26, ToneBelly);
        }
        else if (variant % 3 == 1)
        {
            DrawEllipse(img, 13, 16, 6f, 3.5f, MagentaMask);
            DrawEllipse(img, 23, 16, 6f, 3.5f, MagentaMask);
        }
        else
        {
            DrawEllipse(img, 18, 12, 9f, 3.5f, MagentaMask);
            DrawEllipse(img, 18, 12, 5f, 1.5f, new Color(0f, 0f, 0f, 0f));
        }
        ApplyOutline(img);
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildBack(int variant)
    {
        var img = Image.CreateEmpty(44, 34, false, Image.Format.Rgba8);
        if (variant % 2 == 0)
        {
            DrawEllipse(img, 22, 18, 13f, 9f, ToneShadow);
            DrawEllipse(img, 20, 15, 8f, 5f, MagentaMask);
        }
        else
        {
            DrawTriangle(img, 8, 10, 30, 8, 20, 28, ToneShadow);
            DrawTriangle(img, 14, 12, 26, 12, 20, 22, MagentaMask);
        }
        ApplyOutline(img);
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildTail(int variant)
    {
        var img = Image.CreateEmpty(36, 36, false, Image.Format.Rgba8);
        for (int s = 0; s <= 12; s++)
            DrawEllipse(img, 28 - s, 26 - s, 2.2f, 2.2f, ToneShadow);
        if (variant % 2 == 0)
            DrawEllipse(img, 14, 12, 6f, 6f, MagentaMask);
        else
            DrawTriangle(img, 6, 8, 19, 11, 13, 21, ToneHi);
        ApplyOutline(img);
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

    private static void ApplyOutline(Image img)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        var copy = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        copy.CopyFrom(img);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (copy.GetPixel(x, y).A > 0.1f) continue;
                bool adj = (x > 0 && copy.GetPixel(x - 1, y).A > 0.1f)
                    || (x < w - 1 && copy.GetPixel(x + 1, y).A > 0.1f)
                    || (y > 0 && copy.GetPixel(x, y - 1).A > 0.1f)
                    || (y < h - 1 && copy.GetPixel(x, y + 1).A > 0.1f);
                if (adj) img.SetPixel(x, y, Ink);
            }
        }
    }
}
