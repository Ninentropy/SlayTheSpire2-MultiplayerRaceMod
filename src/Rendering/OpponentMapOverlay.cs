using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using RaceTheSpire.Networking;

namespace RaceTheSpire.Rendering;

[HarmonyPatch(typeof(NMapScreen), "SetMap")]
public static class OpponentMapOverlaySetMap
{
    public static void Postfix(NMapScreen __instance)
    {
        OpponentMapOverlay.AttachOverlay(__instance);
    }
}

[HarmonyPatch(typeof(NMapScreen), "Open")]
public static class OpponentMapOverlayOpen
{
    public static void Postfix(NMapScreen __instance)
    {
        OpponentMapOverlay.AttachOverlay(__instance);
        OpponentMapOverlay.RequestImmediateRefresh();
    }
}

public static class OpponentMapOverlay
{
    private static OverlayNode? _overlayNode;

    private static readonly FieldInfo MapPointDictField = AccessTools.Field(
        typeof(NMapScreen), "_mapPointDictionary");

    private static readonly FieldInfo MapContainerField = AccessTools.Field(
        typeof(NMapScreen), "_mapContainer");

    public static void AttachOverlay(NMapScreen screen)
    {
        if (_overlayNode != null && GodotObject.IsInstanceValid(_overlayNode))
        {
            _overlayNode.QueueFree();
        }

        var mapContainer = (Control?)MapContainerField.GetValue(screen);
        if (mapContainer == null) return;

        var node = new OverlayNode { Screen = screen, MapContainer = mapContainer };
        node.Name = "RaceOpponentOverlay";
        node.MouseFilter = Control.MouseFilterEnum.Ignore;

        // The overlay is parented to NMapScreen itself (NOT _mapContainer).
        // _mapContainer scrolls vertically when the player drags, so anything
        // anchored inside it would scroll along with the map.
        // The HUD panel (anti-scroll layer) is added directly to NMapScreen so
        // it stays pinned to the screen edges. Map-anchored visuals (markers,
        // path dots) are added inside a child container that mirrors the
        // _mapContainer position every frame.
        node.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(node);

        _overlayNode = node;
    }

    public static void RequestImmediateRefresh()
    {
        if (_overlayNode != null && GodotObject.IsInstanceValid(_overlayNode))
        {
            _overlayNode.ForceRefresh();
        }
    }

    internal static Dictionary<MapCoord, NMapPoint>? GetMapPointDict(NMapScreen screen)
    {
        return (Dictionary<MapCoord, NMapPoint>?)MapPointDictField.GetValue(screen);
    }
}

// Two-layer overlay:
//   _mapLayer  — follows the scrollable map (markers, path highlights)
//   _hudLayer  — pinned to screen, ignores scroll (status panel)
public partial class OverlayNode : Control
{
    public NMapScreen? Screen { get; set; }
    public Control? MapContainer { get; set; }

    private Control? _mapLayer;
    private Control? _hudLayer;
    private long _renderedVersion = -1;

    public override void _Ready()
    {
        _mapLayer = new Control
        {
            Name = "MapLayer",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _mapLayer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_mapLayer);

        _hudLayer = new Control
        {
            Name = "HudLayer",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _hudLayer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_hudLayer);
    }

    public override void _Process(double delta)
    {
        // Mirror map container's scroll offset onto the map layer so
        // markers and path dots stay attached to their NMapPoints.
        if (_mapLayer != null && MapContainer != null
            && GodotObject.IsInstanceValid(MapContainer))
        {
            _mapLayer.Position = MapContainer.Position;
        }

        long current = RaceState.Version;
        if (current == _renderedVersion) return;
        _renderedVersion = current;
        Rebuild();
    }

    public void ForceRefresh() => _renderedVersion = -1;

    private void Rebuild()
    {
        if (_mapLayer == null || _hudLayer == null) return;
        if (Screen == null || !GodotObject.IsInstanceValid(Screen)) return;

        foreach (var child in _mapLayer.GetChildren())
        {
            if (child is Node n) n.QueueFree();
        }
        foreach (var child in _hudLayer.GetChildren())
        {
            if (child is Node n) n.QueueFree();
        }

        var teams = RaceState.GetOpponentTeams();
        if (teams.Count == 0) return;

        var mapPointDict = OpponentMapOverlay.GetMapPointDict(Screen);
        if (mapPointDict == null) return;

        int localActIndex = RunManager.Instance.DebugOnlyGetState()?.CurrentActIndex ?? -1;

        for (int teamIdx = 0; teamIdx < teams.Count; teamIdx++)
        {
            var team = teams[teamIdx];
            var teamColor = TeamColors.Get(teamIdx);

            var filteredPlayers = new List<PlayerStateData>();
            foreach (var p in team.Players)
            {
                filteredPlayers.Add(new PlayerStateData
                {
                    PlayerName = p.PlayerName,
                    Character = p.Character,
                    ActIndex = p.ActIndex,
                    Hp = p.Hp,
                    MaxHp = p.MaxHp,
                    Floor = p.Floor,
                    CurrentCoord = (p.CurrentCoord?.Act == localActIndex) ? p.CurrentCoord : null,
                    VisitedCoords = p.VisitedCoords
                        .Where(c => c.Act == localActIndex)
                        .ToList()
                });
            }

            bool hasContent = filteredPlayers.Any(p =>
                p.CurrentCoord != null || p.VisitedCoords.Count > 0);

            if (hasContent)
            {
                OpponentPathRenderer.Render(_mapLayer, filteredPlayers, mapPointDict, teamColor);
                OpponentMarker.Render(_mapLayer, filteredPlayers, mapPointDict);
            }
        }

        OpponentStatusPanel.Render(_hudLayer, teams);
    }
}