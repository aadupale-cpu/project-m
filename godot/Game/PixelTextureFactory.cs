#nullable enable
using Godot;
using System;

namespace ProjectMenagerie.Game;

public static class PixelTextureFactory
{
    public static ImageTexture MakeSandstoneTileTexture()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var baseC = new Color("d6c8a6");
        var mortar = new Color("857862");
        var hi = new Color("ede0bf");
        var moss = new Color("659e4f");

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                Color c = baseC;
                if (x == 0 || y == 0 || x == 31 || y == 31) c = mortar;
                else if (x == 1 || y == 1) c = hi;
                else if ((x == 14 && y > 4 && y < 18) || (y == 19 && x > 10 && x < 24)) c = mortar;
                else if (((x * 7 + y * 13) % 29) == 0) c = hi;
                else if (((x * 11 + y * 5) % 43) == 0 && (x < 7 || y > 24)) c = moss;
                img.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture MakeMossyBrickTexture()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var stone = new Color("8f9084");
        var dark = new Color("3f424a");
        var moss = new Color("5a9448");
        var mossBright = new Color("7dc25b");
        var vein = new Color("962c38");

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool seam = (y % 8 == 0) || ((x + (y / 8) * 6) % 16 == 0);
                Color c = seam ? dark : stone;
                if (y < 6 && ((x * 5 + y * 3) % 7) < 4) c = ((x + y) % 3 == 0) ? mossBright : moss;
                else if (y > 24 && x > 10 && x < 22 && ((x + y) % 5 == 0)) c = vein;
                else if (!seam && ((x * 13 + y * 17) % 19 == 0)) c = dark.Lerp(stone, 0.55f);
                img.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture MakeBoneRibTexture()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var bone = new Color("e9dfd0");
        var shade = new Color("a39789");
        var dark = new Color("35323d");
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                Color c = (y % 8 == 0) ? shade : bone;
                if (x == 0 || x == 31) c = dark;
                else if ((x * 9 + y * 3) % 31 == 0) c = shade;
                img.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static ImageTexture MakeBackdropTreeTexture()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var deep = new Color("15261c");
        var mid = new Color("233d28");
        var lit = new Color("4c7838");
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                int n = (x * 7 + y * 11) % 17;
                Color c = n < 6 ? deep : (n < 13 ? mid : lit);
                if (y > 22) c = deep;
                img.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static StandardMaterial3D NearestMaterial(Texture2D tex, float roughness = 0.85f) => new()
    {
        AlbedoTexture = tex,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        Roughness = roughness,
    };
}
