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
        public const int DefaultBasketsToWin = BasketballHoopBalance.EasyBasketsToWin;

        public BasketballHoopRules(
            int pointsPerBasket = DefaultPointsPerBasket,
            int roundSeconds = DefaultRoundSeconds,
            int basketsToWin = DefaultBasketsToWin)
        {
            RuleGuard.Positive(pointsPerBasket, nameof(pointsPerBasket));
            RuleGuard.Positive(roundSeconds, nameof(roundSeconds));
            RuleGuard.Positive(basketsToWin, nameof(basketsToWin));
            PointsPerBasket = pointsPerBasket;
            RoundSeconds = roundSeconds;
            BasketsToWin = basketsToWin;
        }

        public int PointsPerBasket { get; }
        public int RoundSeconds { get; }
        public int BasketsToWin { get; }
    }
}
