using Fairground.Model.Attractions;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Standing zones and restricted volumes in each machine's local space. Front is toward -Z.
    /// </summary>
    public static class PlayAreaCatalog
    {
        public const float Tolerance = 0.04f;
        public const float Hysteresis = 0.08f;

        public static PlayAreaRules BalloonThrow()
        {
            return new PlayAreaRules(
                new PlayAreaBox(-1.8f, -0.2f, -6.2f, 1.8f, 2.5f, -2.70f),
                new[] { new PlayAreaBox(-1.45f, 0f, -2.52f, 1.45f, 4.1f, 1.25f) },
                Tolerance,
                Hysteresis,
                new[] { new PlayAreaBox(-1.20f, 0.55f, -0.35f, 1.20f, 3.4f, 1.10f) });
        }

        public static PlayAreaRules DuckFishing()
        {
            return new PlayAreaRules(
                new PlayAreaBox(-2.1f, -0.2f, -4.6f, 2.1f, 2.5f, -1.05f),
                new[]
                {
                    new PlayAreaBox(-1.85f, 0f, -0.92f, 1.85f, 3.7f, 1.85f),
                    new PlayAreaBox(-0.95f, 0.35f, -0.40f, 0.95f, 1.7f, 1.40f),
                },
                Tolerance,
                Hysteresis,
                new[] { new PlayAreaBox(-0.95f, 0.35f, -0.40f, 0.95f, 1.7f, 1.40f) });
        }

        public static PlayAreaRules PunchingBall()
        {
            return new PlayAreaRules(
                new PlayAreaBox(-1.6f, -0.2f, -5.2f, 1.6f, 2.5f, -1.22f),
                new[] { new PlayAreaBox(-1.05f, 0f, -0.90f, 1.00f, 2.85f, 0.82f) },
                Tolerance,
                Hysteresis);
        }

        public static PlayAreaRules BasketballHoop()
        {
            return new PlayAreaRules(
                new PlayAreaBox(-1.5f, -0.2f, -6.4f, 1.5f, 2.5f, -2.78f),
                new[] { new PlayAreaBox(-1.05f, 0f, -2.58f, 1.05f, 3.2f, 0.85f) },
                Tolerance,
                Hysteresis,
                new[] { new PlayAreaBox(-0.55f, 1.20f, -0.45f, 0.55f, 2.45f, 0.70f) });
        }
    }
}
