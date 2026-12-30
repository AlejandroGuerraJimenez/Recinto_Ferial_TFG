using Fairground.Core.Attractions;

namespace Fairground.Model.Attractions.BasketballHoop
{
    /// <summary>
    /// Round length and points per basket. Balls keep coming until the clock ends.
    /// </summary>
    public sealed class BasketballHoopRules
    {
        public const int DefaultPointsPerBasket = BasketballHoopBalance.PointsPerBasket;
        public const int DefaultRoundSeconds = BasketballHoopBalance.RoundSeconds;
        public const int DefaultPointsToWin = BasketballHoopBalance.EasyPointsToWin;

        public BasketballHoopRules(
            int pointsPerBasket = DefaultPointsPerBasket,
            int roundSeconds = DefaultRoundSeconds,
            int pointsToWin = DefaultPointsToWin)
        {
            RuleGuard.Positive(pointsPerBasket, nameof(pointsPerBasket));
            RuleGuard.Positive(roundSeconds, nameof(roundSeconds));
            RuleGuard.Positive(pointsToWin, nameof(pointsToWin));
            PointsPerBasket = pointsPerBasket;
            RoundSeconds = roundSeconds;
            PointsToWin = pointsToWin;
        }

        public int PointsPerBasket { get; }
        public int RoundSeconds { get; }
        public int PointsToWin { get; }
    }
}
