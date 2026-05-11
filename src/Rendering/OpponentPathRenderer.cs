using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using RaceTheSpire.Networking;

namespace RaceTheSpire.Rendering;

public static class OpponentPathRenderer
{
    private static readonly Color HighlightColor = new Color(1f, 0.4f, 0.2f, 0.35f);
    private static readonly Color PathDotColor = new Color(1f, 0.4f, 0.2f, 0.55f);
    private const float DotSpacing = 22f;
    private const float DotSize = 6f;

    public static void Render(
        Control container,
        List<PlayerStateData> opponents,
        Dictionary<MapCoord, NMapPoint> mapPointDict,
        Color teamColor)
    {
        var highlightColor = new Color(teamColor.R, teamColor.G, teamColor.B, 0.35f);
        var dotColor = new Color(teamColor.R, teamColor.G, teamColor.B, 0.55f);
        var allVisited = new HashSet<(int col, int row)>();
        foreach (var player in opponents)
        {
            foreach (var coord in player.VisitedCoords)
            {
                allVisited.Add((coord.Col, coord.Row));
            }
        }

        // 1. Translucent orange CIRCLE on every visited map point.
        foreach (var (col, row) in allVisited)
        {
            var coord = new MapCoord(col, row);
            if (!mapPointDict.TryGetValue(coord, out var point)) continue;

            var highlight = new HighlightCircle
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Color = highlightColor,
            };
            float radius = (point.Size.X + 16f) * 0.5f;
            highlight.Size = new Vector2(radius * 2f, radius * 2f);
            highlight.Position = point.Position
                                 + point.Size / 2f
                                 - new Vector2(radius, radius);
            container.AddChild(highlight);
            container.MoveChild(highlight, 0); // behind everything else
        }

        // 2. Simple colored dots between adjacent-row visited nodes.
        var visitedList = allVisited.OrderBy(c => c.row).ThenBy(c => c.col).ToList();
        for (int i = 0; i < visitedList.Count - 1; i++)
        {
            var fromTuple = visitedList[i];
            var toTuple = visitedList[i + 1];
            if (toTuple.row != fromTuple.row + 1) continue;

            var from = new MapCoord(fromTuple.col, fromTuple.row);
            var to = new MapCoord(toTuple.col, toTuple.row);

            if (!mapPointDict.TryGetValue(from, out var fromPoint)) continue;
            if (!mapPointDict.TryGetValue(to, out var toPoint)) continue;

            var fromCenter = fromPoint.Position + fromPoint.Size / 2f;
            var toCenter = toPoint.Position + toPoint.Size / 2f;
            DrawDottedLine(container, fromCenter, toCenter, dotColor);
        }
    }

    private static void DrawDottedLine(Control container, Vector2 from, Vector2 to, Color dotColor)
    {
        var direction = (to - from).Normalized();
        float distance = from.DistanceTo(to);
        int dotCount = (int)(distance / DotSpacing);
        if (dotCount <= 0) return;

        for (int i = 1; i <= dotCount; i++)
        {
            float t = (float)i / (dotCount + 1);
            var pos = from.Lerp(to, t);

            var dot = new ColorRect
            {
                Size = new Vector2(DotSize, DotSize),
                Position = pos - new Vector2(DotSize / 2f, DotSize / 2f),
                Color = dotColor,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            container.AddChild(dot);
        }
    }
}

// Anti-aliased filled circle — Godot has no built-in CircleRect.
public partial class HighlightCircle : Control
{
    public Color Color { get; set; } = Colors.White;

    public override void _Draw()
    {
        var center = Size / 2f;
        float radius = Mathf.Min(Size.X, Size.Y) / 2f;
        DrawCircle(center, radius, Color, antialiased: true);
    }
}