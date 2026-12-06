using Fairground.ViewModel.Attractions.PunchingBall;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Punch booth props, sky, and HUD lines. The shared shell builds everything else.
    /// </summary>
    public static class PunchingBallBoothLayout
    {
        public const string LogTag = "[PunchingBall]";

        public static readonly Color Sky = new Color(0.45f, 0.68f, 0.9f, 1f);
        // Left of the screen, clear of the pad at x = 0.40. Machine root is at z = 2.65.
        public static readonly Vector3 HudPosition = new Vector3(-0.12f, 1.55f, 2.645f);

        public static readonly BoothHudStyle HudStyle = new BoothHudStyle
        {
            WorldScale = 0.001f,
            FontSize = 64f,
            FontSizeMin = 32f,
            LineStep = 100f,
            LabelWidth = 220f,
            LabelHeight = 90f,
            CanvasWidth = 240f,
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
                HudPosition = HudPosition,
                HudLines = PunchingBallHud.Opening(),
                HudStyle = HudStyle,
                Pieces = new[]
                {
                    BoothPiece.Plane("Ground", new Vector3(2f, 1f, 2f), new Color(0.22f, 0.22f, 0.26f, 1f)),
                },
            };
        }
    }
}
