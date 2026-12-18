using Fairground.Core.Attractions;

namespace Fairground.ViewModel.Attractions
{
    /// <summary>
    /// What the mode panel says before a round: difficulty, how to win, and the record of that mode.
    /// </summary>
    public static class AttractionBrief
    {
        public static string Rule(AttractionId attractionId, AttractionDifficulty difficulty)
        {
            switch (attractionId)
            {
                case AttractionId.BalloonThrow:
                    BalloonThrowProfile darts = BalloonThrowBalance.Profile(difficulty);
                    string motion = darts.TargetsMove ? " globos en movimiento · " : " globos · ";
                    return BalloonThrowBalance.BalloonCount + motion + darts.StartingThrows + " dardos";
                case AttractionId.DuckFishing:
                    DuckFishingProfile ducks = DuckFishingBalance.Profile(difficulty);
                    return DuckFishingBalance.DuckCount + " capturas en " + ducks.RoundSeconds + " s";
                case AttractionId.PunchingBall:
                    PunchingBallProfile punch = PunchingBallBalance.Profile(difficulty);
                    return punch.WinScoreThreshold + " en " + punch.StartingPunches + " golpes";
                case AttractionId.BasketballHoop:
                    BasketballHoopProfile hoop = BasketballHoopBalance.Profile(difficulty);
                    return hoop.BasketsToWin + " canastas en " + BasketballHoopBalance.RoundSeconds + " s";
                default:
                    return "";
            }
        }

        public static string Panel(
            AttractionId attractionId,
            AttractionDifficulty difficulty,
            bool hardOpen,
            bool hasRecord,
            int record)
        {
            string mode = difficulty == AttractionDifficulty.Hard ? "Difícil" : "Fácil";
            string mark = hasRecord ? "Récord " + record : EntryCardText.NotPlayed;
            string body = mode + "\n" + Rule(attractionId, difficulty) + "\n" + mark;
            if (difficulty != AttractionDifficulty.Hard && !hardOpen && AttractionPlaces.KeepsScore(attractionId))
                body += "\nGana en fácil";

            return body;
        }
    }
}
