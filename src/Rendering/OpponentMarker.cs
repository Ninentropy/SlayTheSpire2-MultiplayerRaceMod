using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using Sts2_4v4_Mod.Networking;

namespace Sts2_4v4_Mod.Rendering;

public static class OpponentMarker
{
    private const string VoteIconScenePath = "ui/multiplayer_vote_icon";

    // Render character icons next to each map point that has an opponent on it.
    // Uses the game's own multiplayer_vote_icon scene so the look matches
    // exactly how the game shows vote icons in lobby map screens.
    public static void Render(
        Control container,
        List<PlayerStateData> opponents,
        Dictionary<MapCoord, NMapPoint> mapPointDict)
    {
        // Group opponents by their current coord so multiple icons stack neatly.
        var byCoord = new Dictionary<MapCoord, List<PlayerStateData>>();
        foreach (var player in opponents)
        {
            if (player.CurrentCoord == null) continue;
            var coord = new MapCoord(player.CurrentCoord.Col, player.CurrentCoord.Row);
            if (!byCoord.TryGetValue(coord, out var list))
            {
                list = new List<PlayerStateData>();
                byCoord[coord] = list;
            }
            list.Add(player);
        }

        foreach (var (coord, players) in byCoord)
        {
            if (!mapPointDict.TryGetValue(coord, out var mapPoint)) continue;
            RenderIconsAt(container, mapPoint, players);
        }
    }

    private static void RenderIconsAt(
        Control container,
        NMapPoint mapPoint,
        List<PlayerStateData> players)
    {
        const float iconSize = 24f;
        const float spacing = 4f;
        const float verticalOffset = -20f;  // sit above the node, like vote icons

        float totalWidth = players.Count * iconSize + (players.Count - 1) * spacing;
        float startX = mapPoint.Size.X / 2f - totalWidth / 2f;

        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var character = CharacterLookup.FindByTypeName(player.Character);
            if (character == null) continue;

            TextureRect icon;
            try
            {
                icon = SceneHelper.Instantiate<TextureRect>(VoteIconScenePath);
            }
            catch
            {
                continue;
            }

            icon.Texture = character.IconTexture;

            // The vote icon scene has a child "Outline" TextureRect using the
            // outline texture as a backdrop — set it just like the game does.
            var outline = icon.GetNodeOrNull<TextureRect>("Outline");
            if (outline != null)
            {
                outline.Texture = character.IconOutlineTexture;
            }

            icon.MouseFilter = Control.MouseFilterEnum.Ignore;
            icon.TooltipText = $"{player.PlayerName} ({player.Character}) — HP {player.Hp}/{player.MaxHp} · Floor {player.Floor}";

            container.AddChild(icon);

            float x = startX + i * (iconSize + spacing);
            icon.Position = mapPoint.Position + new Vector2(x, verticalOffset);
            icon.PivotOffset = new Vector2(iconSize / 2f, iconSize / 2f);

            // Subtle fade-in so updates don't look static.
            icon.Modulate = new Color(1f, 1f, 1f, 0f);
            var tween = icon.CreateTween();
            tween.TweenProperty(icon, "modulate:a", 1f, 0.25);
        }
    }
}