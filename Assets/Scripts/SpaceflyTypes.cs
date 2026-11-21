using UnityEngine;

namespace Spacefly
{
    public enum GamePhase
    {
        Menu,
        Countdown,
        Flying,
        Paused,
        Finished
    }

    public enum MenuMode
    {
        Title,
        Paused,
        Results
    }

    public sealed class SectorPalette
    {
        public readonly string Name;
        public readonly Color Primary;
        public readonly Color Secondary;
        public readonly Color Accent;
        public readonly Color Dust;
        public readonly Color SkyTint;
        public readonly Color PlanetBase;
        public readonly Color PlanetRim;
        public readonly Color StarColor;

        public SectorPalette(string name, Color primary, Color secondary, Color accent, Color dust,
            Color skyTint, Color planetBase, Color planetRim, Color starColor)
        {
            Name = name;
            Primary = primary;
            Secondary = secondary;
            Accent = accent;
            Dust = dust;
            SkyTint = skyTint;
            PlanetBase = planetBase;
            PlanetRim = planetRim;
            StarColor = starColor;
        }

        public static Color Hex(string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color)) color = Color.white;
            return color;
        }
    }

    public static class SpaceflyStyle
    {
        public static readonly Color White = SectorPalette.Hex("#F4FAFF");
        public static readonly Color Muted = SectorPalette.Hex("#9FB6D9");
        public static readonly Color Dim = SectorPalette.Hex("#5E7699");
        public static readonly Color Ink = SectorPalette.Hex("#050B18");
        public static readonly Color Panel = new Color(0.035f, 0.065f, 0.14f, 0.72f);
        public static readonly Color PanelLight = new Color(0.10f, 0.18f, 0.34f, 0.55f);
        public static readonly Color Gold = SectorPalette.Hex("#FFD166");
        public static readonly Color Cyan = SectorPalette.Hex("#5FF6FF");
        public static readonly Color Mint = SectorPalette.Hex("#7CFFCB");
        public static readonly Color Coral = SectorPalette.Hex("#FF5A6E");
        public static readonly Color Violet = SectorPalette.Hex("#D57BFF");
        public static readonly Color HandLeft = SectorPalette.Hex("#66F6FF");
        public static readonly Color HandRight = SectorPalette.Hex("#FFD27A");

        public static readonly SectorPalette[] Sectors =
        {
            new SectorPalette(
                "CYAN DRIFT",
                SectorPalette.Hex("#5FF6FF"),
                SectorPalette.Hex("#3C7BFF"),
                SectorPalette.Hex("#C7FBFF"),
                SectorPalette.Hex("#FFE08A"),
                new Color(0.86f, 0.95f, 1.08f, 1f),
                SectorPalette.Hex("#1D4FA8"),
                SectorPalette.Hex("#63E8FF"),
                new Color(0.70f, 0.86f, 1.00f, 1f)),
            new SectorPalette(
                "VIOLET RIFT",
                SectorPalette.Hex("#D57BFF"),
                SectorPalette.Hex("#FF5FC8"),
                SectorPalette.Hex("#FFD0FF"),
                SectorPalette.Hex("#FFE08A"),
                new Color(1.00f, 0.86f, 1.12f, 1f),
                SectorPalette.Hex("#5A2AA8"),
                SectorPalette.Hex("#F08CFF"),
                new Color(0.88f, 0.72f, 1.00f, 1f)),
            new SectorPalette(
                "SOLAR CROWN",
                SectorPalette.Hex("#FFD166"),
                SectorPalette.Hex("#FF7A3D"),
                SectorPalette.Hex("#FFF3C4"),
                SectorPalette.Hex("#8DF6FF"),
                new Color(1.10f, 0.88f, 0.78f, 1f),
                SectorPalette.Hex("#9A4A1E"),
                SectorPalette.Hex("#FFC15C"),
                new Color(1.00f, 0.86f, 0.68f, 1f))
        };

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static string FormatScore(int score)
        {
            return score.ToString("N0");
        }
    }
}
