using Fairground.ViewModel.Attractions.BasketballHoop;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Booth props, sky, and HUD lines. The arcade machine mesh is the whole cabinet; the ground stays the out-of-play surface.
    /// </summary>
    public static class BasketballHoopBoothLayout
    {
        public const string LogTag = "[BasketballHoop]";

        public static readonly Color Sky = new Color(0.45f, 0.66f, 0.88f, 1f);

        static readonly Color Concrete = new Color(0.22f, 0.22f, 0.26f, 1f);

        /// <summary>Three lines on the 1.0 x 0.26 m scoreboard screen: 70 units a line at 0.001 world scale.</summary>
        public static readonly BoothHudStyle HudStyle = new BoothHudStyle
        {
            WorldScale = 0.001f,
            FontSize = 52f,
            FontSizeMin = 28f,
            LineStep = 70f,
            LabelWidth = 900f,
            LabelHeight = 66f,
            CanvasWidth = 920f,
            AutoSize = true,
            Bold = true,
            Color = new Color(0.9f, 0.97f, 1f, 1f),
        };

        public static BoothLayout Props()
        {
            return new BoothLayout
            {
                LogTag = LogTag,
                Sky = Sky,
                HudPosition = BasketballHoopLayout.HudPosition,
                HudLines = BasketballHoopHud.Opening(),
                HudStyle = HudStyle,
                Lighting = new BoothLighting
                {
                    Sky = new Color(0.62f, 0.68f, 0.74f, 1f),
                    Equator = new Color(0.4f, 0.42f, 0.46f, 1f),
                    Ground = new Color(0.16f, 0.16f, 0.18f, 1f),
                },
                Pieces = new[]
                {
                    BoothPiece.Plane("Ground", new Vector3(2f, 1f, 2f), Concrete, MarkOutOfPlay),
                },
            };
        }

        static void MarkOutOfPlay(GameObject target)
        {
            target.AddComponent<BallOutOfPlayZone>();
        }
    }
}
