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
            Assert.IsTrue(lower.Repeat);
            Assert.IsFalse(lower.NewRecord);
            Assert.AreEqual(400, lower.Record);

            ProgressNotice tie = progress.RecordMatch(AttractionId.PunchingBall, AttractionDifficulty.Easy, won: false, score: 400);
            Assert.IsTrue(tie.Repeat);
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

            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);
            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.DuckFishing));

            // The example keeps the easy mark at 3. Rebuild it that way: win is separate from the best catch count
            // only when the win score is the one stored. The example's easy record is 3, which is not a win.
            var example = new FairgroundProgress();
            example.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 3);
            example.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 4);

            Assert.AreEqual(60, example.FairPoints);

            example.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 2);
            Assert.AreEqual(60, example.FairPoints);

            example.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Hard, won: false, score: 5);
            Assert.AreEqual(70, example.FairPoints);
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
