using Godot;

namespace RaceTheSpire.Rendering;

public static class TeamColors
{
    private static readonly Color[] Colors = new[]
    {
        new Color(1f, 0.4f, 0.2f),    // orange
        new Color(0.3f, 0.7f, 1f),    // blue
        new Color(0.4f, 1f, 0.5f),    // green
        new Color(1f, 0.85f, 0.2f),   // gold
        new Color(0.85f, 0.3f, 1f),   // purple
        new Color(1f, 0.5f, 0.7f),    // pink
        new Color(0.2f, 1f, 0.9f),    // cyan
        new Color(1f, 0.6f, 0.4f),    // salmon
    };

    public static Color Get(int teamIndex)
    {
        return Colors[teamIndex % Colors.Length];
    }
}