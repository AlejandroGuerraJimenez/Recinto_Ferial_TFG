using Fairground.ViewModel.Attractions.DuckFishing;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Booth props, sky and HUD lines. The sci-fi duck booth, with its tank inside, is the whole stall; the ground is all
    /// that is baked. Where the water, the ducks, the tray and the scoreboard sit lives in <see cref="DuckFishingMachineLayout"/>.
    /// </summary>
    public static class DuckFishingBoothLayout
    {
        public const string LogTag = "[DuckFishing]";

        public static readonly Color Sky = new Color(0.45f, 0.68f, 0.9f, 1f);
        public static readonly Color Pavement = new Color(0.42f, 0.43f, 0.46f, 1f);

        /// <summary>Three lines on the 1.9 x 0.65 m scoreboard: 205 units a line at 0.001 world scale. The first one glows yellow.</summary>
        public static readonly BoothHudStyle HudStyle = new BoothHudStyle
        {
            WorldScale = 0.001f,
            FontSize = 150f,
            FontSizeMin = 60f,
            LineStep = 205f,
            LabelWidth = 1700f,
            LabelHeight = 190f,
            CanvasWidth = 1750f,
            AutoSize = true,
            Bold = true,
            UpperCase = true,
            AccentFirstLine = true,
            Accent = new Color(1f, 0.82f, 0.1f, 1f),
            Color = new Color(0.94f, 0.98f, 1f, 1f),
        };

        public static BoothLayout Props()
        {
            return new BoothLayout
            {
                LogTag = LogTag,
                Sky = Sky,
                HudPosition = DuckFishingMachineLayout.HudPosition,
                HudLines = ScoreboardLines(),
                HudStyle = HudStyle,
                Lighting = new BoothLighting
                {
                    Sky = new Color(0.62f, 0.68f, 0.74f, 1f),
                    Equator = new Color(0.4f, 0.42f, 0.46f, 1f),
                    Ground = new Color(0.16f, 0.16f, 0.18f, 1f),
                },
                Pieces = new[]
                {
                    BoothPiece.Plane("Ground", new Vector3(2f, 1f, 2f), Pavement),
                },
            };
        }

        /// <summary>Points, time and ducks. The status line stays in the ViewModel; the scoreboard has room for three.</summary>
        static string[] ScoreboardLines()
        {
            string[] lines = DuckFishingHud.Opening();
            return new[] { lines[0], lines[1], lines[2] };
        }

        public static (string ChildPath, string MaterialFile)[] MaterialBindings()
        {
            return new[] { ("Ground", "BoothGround.mat") };
        }
    }
}
