#nullable enable
using Godot;

namespace ProjectMenagerie.Game;

/// <summary>
/// Unified Liela "Sunlit Porcelain & Brass Reliquary" UI kit (canonVersion 11).
/// Guarantees >=48dp touch targets, consistent iconography, emote bubbles, and mobile readability.
/// </summary>
public static class UiHelper
{
    public static readonly Color SlateBg = new("151923f4");
    public static readonly Color SlateDark = new("0b0f18f4");
    public static readonly Color PorcelainText = new("f4efe6");
    public static readonly Color BrassGold = new("c9a255");
    public static readonly Color SutureTeal = new("7dd3fc");
    public static readonly Color VitalSage = new("8de0a8");
    public static readonly Color TaintCrimson = new("d47474");
    public static readonly Color BtnNeutral = new("222836");
    public static readonly Color BtnPrimary = new("2e6f56");
    public static readonly Color BtnDanger = new("3b2a2f");

    public static StyleBoxFlat MakePanelStyle(Color bg, Color border, int radius = 10) => new()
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

    public static StyleBoxFlat MakeReliquaryPanel(bool danger = false) =>
        MakePanelStyle(SlateBg, danger ? TaintCrimson : BrassGold, 10);

    public static Button MakeButton(string text, Color bg, Color border, int fontSize = 14)
    {
        var btn = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(88, 48),
            FocusMode = Control.FocusModeEnum.All,
        };
        btn.AddThemeStyleboxOverride("normal", MakePanelStyle(bg, border, 8));
        btn.AddThemeStyleboxOverride("hover", MakePanelStyle(bg.Lightened(0.12f), PorcelainText, 8));
        btn.AddThemeStyleboxOverride("pressed", MakePanelStyle(bg.Darkened(0.15f), border, 8));
        btn.AddThemeFontSizeOverride("font_size", fontSize);
        btn.AddThemeColorOverride("font_color", PorcelainText);
        return btn;
    }

    public static PanelContainer MakeEmoteBubble(string emoteText, Color accent)
    {
        var panel = new PanelContainer { Visible = false };
        panel.AddThemeStyleboxOverride("panel", MakePanelStyle(SlateDark, accent, 8));
        var lbl = new Label { Name = "EmoteText", Text = emoteText };
        lbl.AddThemeFontSizeOverride("font_size", 14);
        lbl.AddThemeColorOverride("font_color", accent);
        panel.AddChild(lbl);
        return panel;
    }

    public static string Icon(string kind) => kind switch
    {
        "coins" => "[C]",
        "sigils" => "[S]",
        "echo" => "[E]",
        "essence" => "[Ess]",
        "quest" => "[?]",
        "boss" => "[!]",
        "bond" => "[+]",
        "shrine" => "[*]",
        _ => "[-]",
    };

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
