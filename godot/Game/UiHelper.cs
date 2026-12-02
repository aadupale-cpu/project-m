#nullable enable
using Godot;

namespace ProjectMenagerie.Game;

public static class UiHelper
{
    public static StyleBoxFlat MakePanelStyle(Color bg, Color border, int radius = 12) => new()
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = 2,
        BorderWidthTop = 2,
        BorderWidthRight = 2,
        BorderWidthBottom = 2,
        CornerRadiusTopLeft = radius,
        CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius,
        CornerRadiusBottomRight = radius,
        ContentMarginLeft = 12,
        ContentMarginRight = 12,
        ContentMarginTop = 10,
        ContentMarginBottom = 10,
    };

    public static Button MakeButton(string text, Color bg, Color border, int fontSize = 15)
    {
        var btn = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(88, 42),
            FocusMode = Control.FocusModeEnum.All,
        };
        btn.AddThemeStyleboxOverride("normal", MakePanelStyle(bg, border, 8));
        btn.AddThemeStyleboxOverride("hover", MakePanelStyle(bg.Lightened(0.12f), Colors.White, 8));
        btn.AddThemeStyleboxOverride("pressed", MakePanelStyle(bg.Darkened(0.15f), border, 8));
        btn.AddThemeFontSizeOverride("font_size", fontSize);
        btn.AddThemeColorOverride("font_color", new Color("f7f1de"));
        return btn;
    }

    public static AtlasTexture? LoadIdlePortrait(string frameId)
    {
        string path = $"res://Assets/Creatures/{frameId}.png";
        if (!ResourceLoader.Exists(path)) return null;
        Texture2D sheet = GD.Load<Texture2D>(path);
        return new AtlasTexture
        {
            Atlas = sheet,
            Region = new Rect2(0, 0, sheet.GetWidth() / 4f, sheet.GetHeight()),
        };
    }
}
