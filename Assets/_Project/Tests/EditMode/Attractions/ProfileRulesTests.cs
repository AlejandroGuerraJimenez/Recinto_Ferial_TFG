using Fairground.Core.Attractions;
using Fairground.Model.Attractions.BalloonThrow;
using Fairground.Model.Attractions.BasketballHoop;
using Fairground.Model.Attractions.DuckFishing;
using Fairground.Model.Attractions.PunchingBall;
using Fairground.ViewModel.Attractions;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions
{
    public sealed class ProfileRulesTests
    {
        [Test]
        public void Profiles_MatchTheAgreedTable()
        {
            BalloonThrowProfile dartsEasy = BalloonThrowBalance.Profile(AttractionDifficulty.Easy);
            BalloonThrowProfile dartsHard = BalloonThrowBalance.Profile(AttractionDifficulty.Hard);
            Assert.AreEqual(8, dartsEasy.StartingThrows);
            Assert.IsFalse(dartsEasy.TargetsMove);
            Assert.AreEqual(7, dartsHard.StartingThrows);
            Assert.IsTrue(dartsHard.TargetsMove);
            Assert.AreEqual(5, BalloonThrowBalance.BombPenalty);
            Assert.AreEqual(60, BalloonThrowBalance.FairReference);
            Assert.IsTrue(BalloonThrowBalance.DriftClearsNeighbours(0.55f, 0.215f));

            DuckFishingProfile ducksEasy = DuckFishingBalance.Profile(AttractionDifficulty.Easy);
            DuckFishingProfile ducksHard = DuckFishingBalance.Profile(AttractionDifficulty.Hard);
            Assert.AreEqual(45, ducksEasy.RoundSeconds);
            Assert.AreEqual(1f, ducksEasy.SpeedScale);
            Assert.AreEqual(30, ducksHard.RoundSeconds);
            Assert.AreEqual(1.5f, ducksHard.SpeedScale);
            Assert.AreEqual(6, DuckFishingBalance.FairReference);

            PunchingBallProfile punchEasy = PunchingBallBalance.Profile(AttractionDifficulty.Easy);
            PunchingBallProfile punchHard = PunchingBallBalance.Profile(AttractionDifficulty.Hard);
            Assert.AreEqual(700, punchEasy.WinScoreThreshold);
            Assert.AreEqual(5, punchEasy.StartingPunches);
            Assert.AreEqual(850, punchHard.WinScoreThreshold);
            Assert.AreEqual(3, punchHard.StartingPunches);
            Assert.AreEqual(999, PunchingBallBalance.FairReference);

            Assert.AreEqual(3, BasketballHoopBalance.Profile(AttractionDifficulty.Easy).BasketsToWin);
            Assert.AreEqual(6, BasketballHoopBalance.Profile(AttractionDifficulty.Hard).BasketsToWin);
            Assert.AreEqual(20, BasketballHoopBalance.FairTargetScore);
            Assert.AreEqual(40, FairScore.EasyWeight);
            Assert.AreEqual(60, FairScore.HardWeight);
            Assert.AreEqual(400, FairScore.MaxPoints);
        }

        [Test]
        public void BuiltRules_UseTheProfile_AndFairScoreReadsTheSameCeiling()
        {
            var darts = new BalloonThrowRules(
                BalloonThrowBalance.PointsPerBalloon,
                BalloonThrowBalance.Profile(AttractionDifficulty.Hard).StartingThrows,
                BalloonThrowBalance.BalloonCount,
                BalloonThrowBalance.BombPenalty);
            Assert.AreEqual(7, darts.StartingThrows);
            Assert.AreEqual(5, darts.BombPenalty);

            var ducks = new DuckFishingRules(
                DuckFishingBalance.Profile(AttractionDifficulty.Hard).RoundSeconds,
                DuckFishingBalance.DuckCount,
                DuckFishingBalance.Profile(AttractionDifficulty.Hard).SpeedScale);
            Assert.AreEqual(30, ducks.RoundSeconds);
            Assert.AreEqual(1.5f, ducks.SpeedScale);

            var punch = new PunchingBallRules(
                PunchingBallBalance.Profile(AttractionDifficulty.Hard).StartingPunches,
                PunchingBallBalance.Profile(AttractionDifficulty.Hard).WinScoreThreshold,
                PunchingBallBalance.MaxScore,
                PunchingBallBalance.MaxImpactSpeed);
            Assert.IsTrue(punch.IsWin(850));
            Assert.IsFalse(punch.IsWin(849));

            var hoop = new BasketballHoopRules(
                BasketballHoopBalance.PointsPerBasket,
                BasketballHoopBalance.RoundSeconds,
                BasketballHoopBalance.Profile(AttractionDifficulty.Hard).BasketsToWin);
            Assert.AreEqual(6, hoop.BasketsToWin);

            Assert.AreEqual(BalloonThrowBalance.FairReference, FairScore.Reference(AttractionId.BalloonThrow, AttractionDifficulty.Hard));
            Assert.AreEqual(DuckFishingBalance.FairReference, FairScore.Reference(AttractionId.DuckFishing, AttractionDifficulty.Easy));
            Assert.AreEqual(PunchingBallBalance.FairReference, FairScore.Reference(AttractionId.PunchingBall, AttractionDifficulty.Hard));
            Assert.AreEqual(BasketballHoopBalance.FairTargetScore, FairScore.Reference(AttractionId.BasketballHoop, AttractionDifficulty.Easy));
        }

        [Test]
        public void Panel_NamesTheRuleTheRecordAndTheLock()
        {
            string easy = AttractionBrief.Panel(AttractionId.BasketballHoop, AttractionDifficulty.Easy, false, false, 0);
            StringAssert.Contains("Fácil", easy);
            StringAssert.Contains("3 canastas en 40 s", easy);
            StringAssert.Contains("Sin jugar", easy);
            StringAssert.Contains("Gana en fácil", easy);

            string hard = AttractionBrief.Panel(AttractionId.DuckFishing, AttractionDifficulty.Hard, true, true, 4);
            StringAssert.Contains("Difícil", hard);
            StringAssert.Contains("6 capturas en 30 s", hard);
            StringAssert.Contains("Récord 4", hard);
            StringAssert.DoesNotContain("Sin jugar", hard);
        }
    }
}
