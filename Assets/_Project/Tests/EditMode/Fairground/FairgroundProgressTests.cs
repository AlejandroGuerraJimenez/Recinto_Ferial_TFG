using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.DuckFishing;
using Fairground.Model.Attractions.FerrisWheel;
using Fairground.ViewModel;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class FairgroundProgressTests
    {
        [Test]
        public void Zero_IsARecord_UnplayedIsNot()
        {
            var progress = new FairgroundProgress();

            Assert.IsFalse(progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out _));

            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 0);

            Assert.IsTrue(progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int score));
            Assert.AreEqual(0, score);
            Assert.IsFalse(progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Hard, out _));
            Assert.AreEqual(0, progress.FairPoints);
        }

        [Test]
        public void LowerOrTiedScore_DoesNotReplaceTheRecord()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 400);

            ProgressNotice lower = progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 200);
            Assert.IsFalse(lower.Repeat);
            Assert.IsTrue(lower.Announce);
            Assert.IsFalse(lower.NewRecord);
            Assert.AreEqual(400, lower.Record);
            Assert.IsTrue(lower.HadPrevious);
            Assert.AreEqual(400, lower.PreviousRecord);

            ProgressNotice tie = progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 400);
            Assert.IsFalse(tie.Repeat);
            Assert.IsTrue(tie.Announce);
            Assert.IsFalse(tie.NewRecord);
            Assert.AreEqual(400, Read(progress));
        }

        [Test]
        public void Improvement_RaisesTheRecordAndAnnouncesIt()
        {
            var progress = new FairgroundProgress();
            ProgressNotice first = progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: false, score: 20);
            Assert.IsTrue(first.Announce);
            Assert.IsFalse(first.NewRecord);

            ProgressNotice better = progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: false, score: 40);
            Assert.IsTrue(better.NewRecord);
            Assert.IsTrue(better.Announce);
            Assert.AreEqual(40, better.Record);
            Assert.IsFalse(better.FirstVisit);
        }

        [Test]
        public void ReferenceAboveTheCap_StopsAtTheModeWeight()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 10_000);

            Assert.AreEqual(FairScore.EasyWeight, progress.FairPoints);
        }

        [Test]
        public void DuckExample_ThreeAndFourThenFive()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 3);
            Assert.IsFalse(progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.AreEqual(20, progress.FairPoints);

            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);
            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.AreEqual(40, progress.FairPoints);

            // Hard stays locked until the easy win. A full easy mark is 40; four of six on hard is another 40.
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 4);
            Assert.AreEqual(80, progress.FairPoints);

            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 2);
            Assert.AreEqual(80, progress.FairPoints);

            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 5);
            Assert.AreEqual(90, progress.FairPoints);
        }

        [Test]
        public void Unlock_IsPerAttraction()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);

            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsFalse(progress.IsHardUnlocked(AttractionId.BalloonThrow));
            Assert.IsFalse(progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Hard, won: true, score: 60).Accepted);
        }

        [Test]
        public void Abandon_WritesNothing()
        {
            var progress = new FairgroundProgress();
            ProgressNotice notice = progress.NoteAbandon();

            Assert.IsFalse(notice.Accepted);
            Assert.AreEqual(0, progress.ExploredCount);
            Assert.AreEqual(0, progress.FairPoints);
        }

        [Test]
        public void DuplicateFinish_DoesNotAnnounceOrAddADestination()
        {
            var progress = new FairgroundProgress();
            progress.OpenRound();
            ProgressNotice first = progress.RecordMatch(AttractionId.BasketballHoop, AttractionDifficulty.Easy, won: false, score: 8);
            int points = progress.FairPoints;

            ProgressNotice again = progress.RecordMatch(AttractionId.BasketballHoop, AttractionDifficulty.Easy, won: false, score: 8);

            Assert.IsTrue(first.Announce);
            Assert.IsTrue(first.FirstVisit);
            Assert.IsTrue(again.Repeat);
            Assert.IsFalse(again.Announce);
            Assert.IsFalse(again.NewRecord);
            Assert.IsFalse(again.FirstVisit);
            Assert.AreEqual(1, progress.ExploredCount);
            Assert.AreEqual(points, progress.FairPoints);
        }

        [Test]
        public void TwoMatches_SameScore_BothAnnounceWithoutANewRecord()
        {
            var progress = new FairgroundProgress();
            progress.OpenRound();
            ProgressNotice first = progress.RecordMatch(AttractionId.BasketballHoop, AttractionDifficulty.Easy, won: false, score: 8);

            progress.OpenRound();
            ProgressNotice second = progress.RecordMatch(AttractionId.BasketballHoop, AttractionDifficulty.Easy, won: false, score: 8);

            Assert.IsTrue(first.Announce);
            Assert.IsFalse(first.NewRecord);
            Assert.IsTrue(second.Announce);
            Assert.IsFalse(second.Repeat);
            Assert.IsFalse(second.NewRecord);
            Assert.AreEqual(8, second.Record);
            Assert.AreEqual(8, second.PreviousRecord);
        }

        [Test]
        public void FirstLoss_ExploresAndLeavesHardLocked_WinDoesNotAddTheCityAgain()
        {
            var progress = new FairgroundProgress();
            ProgressNotice loss = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 1);

            Assert.IsTrue(loss.FirstVisit);
            Assert.AreEqual(1, progress.ExploredCount);
            Assert.IsFalse(progress.IsHardUnlocked(AttractionId.DuckFishing));

            ProgressNotice win = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);

            Assert.IsFalse(win.FirstVisit);
            Assert.IsTrue(win.UnlockedHard);
            Assert.AreEqual(1, progress.ExploredCount);
            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.DuckFishing));
        }

        [Test]
        public void Ride_AddsExplorationOnly()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 30);
            int points = progress.FairPoints;

            ProgressNotice ride = progress.RecordRide(AttractionId.FerrisWheel);

            Assert.IsTrue(ride.FirstVisit);
            Assert.IsFalse(ride.HasRecord);
            Assert.AreEqual(2, progress.ExploredCount);
            Assert.AreEqual(points, progress.FairPoints);
            Assert.IsFalse(progress.RecordRide(AttractionId.FerrisWheel).FirstVisit);
            Assert.AreEqual(2, progress.ExploredCount);
        }

        [Test]
        public void ImprovingAFinishedCity_OnlyMovesCompetition()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 100);
            Assert.AreEqual(1, progress.ExploredCount);
            int before = progress.FairPoints;

            progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 500);

            Assert.AreEqual(1, progress.ExploredCount);
            Assert.Greater(progress.FairPoints, before);
        }

        [Test]
        public void CompletingTheMap_DoesNotBlockTheOtherGoalOrReplays()
        {
            var progress = new FairgroundProgress();
            VisitAll(progress);

            Assert.IsTrue(progress.MapComplete);
            Assert.IsTrue(progress.TryBeginCelebration());
            Assert.IsFalse(progress.TryBeginCelebration());

            ProgressNotice replay = progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 60);
            Assert.IsTrue(replay.Accepted);
            Assert.IsFalse(replay.MapJustCompleted);
            Assert.LessOrEqual(progress.FairPoints, FairScore.MaxPoints);
        }

        [Test]
        public void Codec_RoundTrip_KeepsZeroWinAndCelebration()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 0);
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 30);
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Hard, won: false, score: 12);
            progress.RecordRide(AttractionId.FerrisWheel);
            VisitAll(progress);
            Assert.IsTrue(progress.TryBeginCelebration());

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(ProgressCodec.Encode(progress), restored);

            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int ducks));
            Assert.AreEqual(0, ducks);
            Assert.IsFalse(restored.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsTrue(restored.IsHardUnlocked(AttractionId.BalloonThrow));
            Assert.IsTrue(restored.TryGetRecord(AttractionId.BalloonThrow, AttractionDifficulty.Hard, out int darts));
            Assert.AreEqual(12, darts);
            Assert.IsTrue(restored.IsExplored(AttractionId.FerrisWheel));
            Assert.AreEqual(progress.FairPoints, restored.FairPoints);
            Assert.AreEqual(progress.ExploredCount, restored.ExploredCount);
            Assert.IsTrue(restored.CelebrationPlayed);
            Assert.IsFalse(restored.TryBeginCelebration());
        }

        [Test]
        public void Meters_MoveIndependently()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 3);
            FairgroundMeters meters = FairgroundMeters.From(progress);

            Assert.AreEqual(1, meters.Explored);
            Assert.AreEqual(5, meters.Destinations);
            Assert.Greater(meters.ExplorationFill, 0f);
            Assert.AreEqual(20, meters.Points);
            Assert.AreEqual(FairScore.MaxPoints, meters.PointsMax);
            Assert.AreNotEqual(meters.ExplorationFill, meters.CompetitionFill);
        }

        [Test]
        public void EntryCard_HidesScoreOnTheWheel_AndLocksHard()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 2);

            string ducks = EntryCardText.Body(AttractionId.DuckFishing, progress);
            StringAssert.Contains("Sídney", EntryCardText.Title(AttractionId.DuckFishing));
            StringAssert.Contains("Patos", ducks);
            StringAssert.Contains("Fácil  2", ducks);
            StringAssert.Contains(EntryCardText.HardLocked, ducks);
            Assert.IsTrue(EntryCardText.ShowsScore(AttractionId.DuckFishing));

            string wheel = EntryCardText.Body(AttractionId.FerrisWheel, progress);
            Assert.IsFalse(EntryCardText.ShowsScore(AttractionId.FerrisWheel));
            StringAssert.Contains(EntryCardText.RidePending, wheel);
            StringAssert.DoesNotContain("Fácil", wheel);
            StringAssert.DoesNotContain("Difícil", wheel);
            StringAssert.DoesNotContain("Récord", wheel);
        }

        [Test]
        public void HeadsetClip_RaisesRio_AndLowersANearBooth()
        {
            Assert.AreEqual(1600f, HeadsetClip.Resolve(1000f, 1600f));
            Assert.AreEqual(300f, HeadsetClip.Resolve(1000f, 300f));
            Assert.AreEqual(1000f, HeadsetClip.Resolve(1000f, 0f));
        }

        [Test]
        public void HeightSample_KeepsTheEstimateUntilTheStreetIsPlausible()
        {
            Assert.IsFalse(BoothHeightPolicy.TryAccept(146.1, 0.0, out _));
            Assert.IsTrue(BoothHeightPolicy.TryAccept(146.1, 150.4, out double accepted));
            Assert.AreEqual(150.4, accepted, 0.001);
        }

        [Test]
        public void SmallMap_SeparatesChicagoAndNewYork()
        {
            const double width = 0.45d;
            const double depth = 0.3d;
            ParcelWorldMap.Place(-73.9935159d, 40.7505129d, width, depth, true, out double nyX, out double nyZ);
            ParcelWorldMap.Place(-87.6741851d, 41.8806831d, width, depth, true, out double chiX, out double chiZ);
            double dx = nyX - chiX;
            double dz = nyZ - chiZ;
            float nearest = (float)System.Math.Sqrt(dx * dx + dz * dz);
            float size = ParcelMarkerFit.Size((float)width, nearest);

            Assert.Less(size, nearest);
            Assert.GreaterOrEqual(ParcelMarkerFit.Size(2f, 0f), ParcelMarkerFit.MinPreferred);
            ParcelMarkerFit.Away(nyX, nyZ, chiX, chiZ, out double awayX, out double awayZ);
            Assert.Greater(awayX * dx + awayZ * dz, 0d);
        }

        [Test]
        public void Westminster_SitsWestOfTheEye_ThamesIsAReachNotTheRiver()
        {
            GeoOffset.LocalEnu(
                -0.1196765d,
                51.5033416d,
                123d,
                LondonLandmarks.Westminster.Longitude,
                LondonLandmarks.Westminster.Latitude,
                LondonLandmarks.Westminster.AnchorHeightMeters,
                out double east,
                out double north,
                out double up);

            Assert.Less(east, 0d);
            Assert.Less(north, 0d);
            Assert.Less(up, 0d);
            Assert.AreEqual("thames-westminster", LondonLandmarks.ThamesReach.Id);
            Assert.AreNotEqual(LondonLandmarks.Westminster.Latitude, LondonLandmarks.ThamesReach.Latitude);
            Assert.AreEqual("Landmarks/westminster", LondonLandmarks.Westminster.PhotoResource);
            Assert.AreEqual("Landmarks/thames-westminster", LondonLandmarks.ThamesReach.PhotoResource);
            StringAssert.Contains("CC BY-SA", LondonLandmarks.Westminster.PhotoCredit);
            StringAssert.Contains("CC BY-SA", LondonLandmarks.ThamesReach.PhotoCredit);
        }

        [Test]
        public void Landmark_HidesWhatIsBehind_AndTheFartherOverlap()
        {
            Assert.IsTrue(LandmarkVisibility.InFront(0f, 0f, 1f, 0f, 0f, 10f, 0.2f, 1500f));
            Assert.IsFalse(LandmarkVisibility.InFront(0f, 0f, 1f, 0f, 0f, -10f, 0.2f, 1500f));
            Assert.IsFalse(LandmarkVisibility.InFront(0f, 0f, 1f, 0f, 0f, 2000f, 0.2f, 1500f));
            Assert.IsTrue(LandmarkVisibility.ScreensOverlap(0.5f, 0.5f, 0.52f, 0.5f, 0.08f));
            Assert.IsFalse(LandmarkVisibility.ScreensOverlap(0.2f, 0.2f, 0.8f, 0.8f, 0.08f));
        }

        [Test]
        public void Wheel_CompletesOnlyAfterAFullTurn()
        {
            var ride = new FerrisWheelRide(new FerrisWheelRules(90f));
            ride.Start();
            ride.Advance(3f);
            Assert.IsFalse(ride.CircuitComplete);
            ride.Advance(1f);
            Assert.IsTrue(ride.CircuitComplete);
            Assert.AreEqual(0f, ride.AngleDegrees, 0.001f);
        }

        [Test]
        public void DuckWin_RequiresEveryDuck()
        {
            var match = new DuckFishingMatch(new DuckFishingRules(30, 6));
            match.Start();
            Assert.IsTrue(match.TryRegisterCatch());
            match.Tick(30f);
            Assert.AreEqual(MatchPhase.Lost, match.Phase);

            var cleared = new DuckFishingMatch(new DuckFishingRules(30, 2));
            cleared.Start();
            cleared.TryRegisterCatch();
            cleared.TryRegisterCatch();
            Assert.AreEqual(MatchPhase.Won, cleared.Phase);
        }

        [Test]
        public void Sequence_LossWinTieLowerAndImprovement_Restores()
        {
            var progress = new FairgroundProgress();
            ProgressNotice loss = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 0);
            Assert.IsTrue(loss.FirstVisit);
            Assert.IsFalse(progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.AreEqual("Fácil  0", Mode(AttractionId.DuckFishing, progress));
            StringAssert.DoesNotContain(EntryCardText.NotPlayed, EntryCardText.Body(AttractionId.DuckFishing, progress).Split('\n')[1]);

            ProgressNotice win = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);
            Assert.IsTrue(win.UnlockedHard);
            Assert.IsTrue(win.NewRecord);
            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.DuckFishing));

            ProgressNotice tie = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);
            Assert.IsTrue(tie.Announce);
            Assert.IsFalse(tie.NewRecord);
            Assert.AreEqual(6, tie.Record);

            ProgressNotice lower = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 2);
            Assert.IsTrue(lower.Announce);
            Assert.IsFalse(lower.NewRecord);
            Assert.AreEqual(6, lower.Record);

            ProgressNotice better = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 4);
            Assert.IsFalse(better.NewRecord);
            better = progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 5);
            Assert.IsTrue(better.NewRecord);
            Assert.IsTrue(better.Announce);

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(ProgressCodec.Encode(progress), restored);
            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int easy));
            Assert.AreEqual(6, easy);
            Assert.IsTrue(restored.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Hard, out int hard));
            Assert.AreEqual(5, hard);
            Assert.AreEqual(progress.FairPoints, restored.FairPoints);
        }

        [Test]
        public void FullHouse_ReachesFourHundred_AndTheWheelDoesNot()
        {
            var progress = new FairgroundProgress();
            ScoreBoth(progress, AttractionId.BalloonThrow, BalloonThrowBalance.FairReference);
            ScoreBoth(progress, AttractionId.DuckFishing, DuckFishingBalance.FairReference);
            ScoreBoth(progress, AttractionId.PunchingBall, PunchingBallBalance.FairReference);
            ScoreBoth(progress, AttractionId.BasketballHoop, BasketballHoopBalance.FairTargetScore);

            Assert.AreEqual(4, progress.ExploredCount);
            Assert.AreEqual(FairScore.MaxPoints, progress.FairPoints);

            int points = progress.FairPoints;
            ProgressNotice ride = progress.RecordRide(AttractionId.FerrisWheel);
            Assert.IsTrue(ride.FirstVisit);
            Assert.IsFalse(ride.HasRecord);
            Assert.AreEqual(points, progress.FairPoints);
            Assert.AreEqual(5, progress.ExploredCount);
            Assert.AreEqual(5, progress.DestinationCount);
            Assert.IsFalse(progress.RecordRide(AttractionId.FerrisWheel).FirstVisit);
            Assert.AreEqual(FairScore.MaxPoints, progress.FairPoints);
            Assert.IsTrue(progress.TryBeginCelebration());
            Assert.IsFalse(progress.TryBeginCelebration());
        }

        [Test]
        public void ReferenceChange_KeepsTheMark_AndRebuildsTheShare()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 1);
            string saved = ProgressCodec.Encode(progress);

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(saved, restored);
            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int mark));
            Assert.AreEqual(1, mark);
            int share = FairScore.Contribution(mark, FairScore.Reference(AttractionId.DuckFishing, AttractionDifficulty.Easy), FairScore.EasyWeight);
            Assert.AreEqual(share, restored.FairPoints);
            Assert.AreEqual(7, FairScore.Contribution(1, 6, 40));
            Assert.AreEqual(12, FairScore.Contribution(6, BasketballHoopBalance.FairTargetScore, FairScore.EasyWeight));
        }

        [Test]
        public void ClearSaved_DropsRecordsUnlocksAndVisits()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 30);
            progress.RecordRide(AttractionId.FerrisWheel);
            progress.TryBeginCelebration();

            progress.ClearSaved();

            Assert.AreEqual(0, progress.ExploredCount);
            Assert.AreEqual(0, progress.FairPoints);
            Assert.IsFalse(progress.IsHardUnlocked(AttractionId.BalloonThrow));
            Assert.IsFalse(progress.TryGetRecord(AttractionId.BalloonThrow, AttractionDifficulty.Easy, out _));
            Assert.IsFalse(progress.CelebrationPlayed);
        }

        static string Mode(AttractionId id, FairgroundProgress progress)
        {
            string body = EntryCardText.Body(id, progress);
            string[] lines = body.Split('\n');
            return lines.Length > 1 ? lines[1] : body;
        }

        static void ScoreBoth(FairgroundProgress progress, AttractionId id, int score)
        {
            progress.RecordMatch(id, AttractionDifficulty.Easy, won: true, score: score);
            progress.RecordMatch(id, AttractionDifficulty.Hard, won: true, score: score);
        }

        static int Read(FairgroundProgress progress)
        {
            Assert.IsTrue(progress.TryGetRecord(AttractionId.PunchingBall, AttractionDifficulty.Easy, out int score));
            return score;
        }

        static void VisitAll(FairgroundProgress progress)
        {
            AttractionDescriptor[] playable = AttractionCatalog.Playable;
            for (int i = 0; i < playable.Length; i++)
            {
                AttractionId id = playable[i].Id;
                if (AttractionPlaces.IsRide(id))
                    progress.RecordRide(id);
                else if (!progress.IsExplored(id))
                    progress.RecordMatch(id, AttractionDifficulty.Easy, won: false, score: 1);
            }
        }
    }
}
