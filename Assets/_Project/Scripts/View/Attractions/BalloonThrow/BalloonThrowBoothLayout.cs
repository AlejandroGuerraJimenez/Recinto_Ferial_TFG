using Fairground.ViewModel.Attractions.BalloonThrow;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Booth props, sky and HUD lines. The sci-fi dart machine is the whole booth; the ground is all that is baked.
    /// Where the targets, the dart and the HUD sit lives in <see cref="BalloonThrowMachineLayout"/>.
    /// </summary>
    public static class BalloonThrowBoothLayout
    {
        public const string LogTag = "[BalloonThrow]";

        public static readonly Color Sky = new Color(0.45f, 0.66f, 0.88f, 1f);
        public static readonly Color Stone = new Color(0.76f, 0.73f, 0.68f, 1f);

        /// <summary>Four lines on the 1.2 x 0.34 m marquee screen: 70 units a line at 0.001 world scale.</summary>
        public static readonly BoothHudStyle HudStyle = new BoothHudStyle
        {
            WorldScale = 0.001f,
            FontSize = 52f,
            FontSizeMin = 28f,
            LineStep = 70f,
            LabelWidth = 1100f,
            LabelHeight = 66f,
            CanvasWidth = 1120f,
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
                HudPosition = BalloonThrowMachineLayout.HudPosition,
                HudLines = BalloonThrowHud.Opening(),
                HudStyle = HudStyle,
                Lighting = new BoothLighting
                {
                    Sky = new Color(0.62f, 0.68f, 0.74f, 1f),
                    Equator = new Color(0.4f, 0.42f, 0.46f, 1f),
                    Ground = new Color(0.16f, 0.16f, 0.18f, 1f),
                },
                Pieces = new[]
                {
                    BoothPiece.Plane("Ground", new Vector3(2f, 1f, 2f), Stone),
                },
            };
        }

        public static (string ChildPath, string MaterialFile)[] MaterialBindings()
        {
            return new[] { ("Ground", "BoothGround.mat") };
        }
    }
}
