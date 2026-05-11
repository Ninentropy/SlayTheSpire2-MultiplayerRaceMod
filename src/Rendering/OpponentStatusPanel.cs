using System.Collections.Generic;
using Godot;
using RaceTheSpire.Networking;

namespace RaceTheSpire.Rendering;

public static class OpponentStatusPanel
{
    private const float PanelMarginRight = 16f;
    private const float PanelMarginTop = 24f;
    private const float RowSpacing = 6f;
    private const float RowWidth = 240f;
    private const float IconSize = 40f;
    private const float HpBarHeight = 14f;

    private static readonly Color HpBarBackground = new Color(0.05f, 0.05f, 0.05f, 0.8f);
    private static readonly Color HpBarFill = new Color(0.85f, 0.25f, 0.25f, 0.95f);
    private static readonly Color RowBackground = new Color(0f, 0f, 0f, 0.45f);

    public static void Render(Control container, List<OpponentTeam> teams)
    {
        var panel = new VBoxContainer
        {
            Name = "OpponentStatusPanel",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(RowWidth, 0f),
        };
        panel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        panel.OffsetLeft = -RowWidth - PanelMarginRight;
        panel.OffsetRight = -PanelMarginRight;
        panel.OffsetTop = PanelMarginTop;
        panel.AddThemeConstantOverride("separation", (int)RowSpacing);

        for (int teamIdx = 0; teamIdx < teams.Count; teamIdx++)
        {
            var team = teams[teamIdx];
            if (team.Players.Count == 0) continue;

            var teamColor = TeamColors.Get(teamIdx);

            foreach (var player in team.Players)
            {
                panel.AddChild(BuildRow(player, teamColor));
            }
        }

        container.AddChild(panel);
    }

    private static Control BuildRow(PlayerStateData player, Color teamColor)
    {
        var row = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };

        var bg = new StyleBoxFlat
        {
            BgColor = RowBackground,
            BorderColor = teamColor,
            BorderWidthLeft = 3,
            BorderWidthRight = 0,
            BorderWidthTop = 0,
            BorderWidthBottom = 0,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            ContentMarginLeft = 10,
            ContentMarginRight = 6,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
        };
        row.AddThemeStyleboxOverride("panel", bg);

        var hbox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 8);

        var character = CharacterLookup.FindByTypeName(player.Character);
        if (character != null)
        {
            var icon = new TextureRect
            {
                Texture = character.IconTexture,
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            hbox.AddChild(icon);
        }

        hbox.AddChild(BuildInfoColumn(player));
        row.AddChild(hbox);
        return row;
    }

    private static Control BuildInfoColumn(PlayerStateData player)
    {
        var col = new VBoxContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        col.AddThemeConstantOverride("separation", 2);

        var topLine = new Label
        {
            Text = $"{player.Character}  ·  Floor {player.Floor}",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        topLine.AddThemeColorOverride("font_color", new Color(0.95f, 0.92f, 0.78f));
        col.AddChild(topLine);

        col.AddChild(BuildHpBar(player));
        return col;
    }

    private static Control BuildHpBar(PlayerStateData player)
    {
        float pct = player.MaxHp > 0
            ? Mathf.Clamp((float)player.Hp / player.MaxHp, 0f, 1f)
            : 0f;

        var wrapper = new Control
        {
            CustomMinimumSize = new Vector2(0, HpBarHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        var bgRect = new ColorRect
        {
            Color = HpBarBackground,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        bgRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        wrapper.AddChild(bgRect);

        var fill = new ColorRect
        {
            Color = HpBarFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        fill.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        fill.AnchorRight = pct;
        wrapper.AddChild(fill);

        var label = new Label
        {
            Text = $"{player.Hp} / {player.MaxHp}",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        label.AddThemeColorOverride("font_color", Colors.White);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        wrapper.AddChild(label);

        return wrapper;
    }
}
