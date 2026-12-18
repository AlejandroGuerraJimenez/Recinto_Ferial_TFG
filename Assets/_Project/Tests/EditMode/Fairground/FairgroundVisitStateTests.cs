using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.ViewModel;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class FairgroundVisitStateTests
    {
        [Test]
        public void Remember_StaysOnThatInstance()
        {
            var first = new FairgroundVisitState();
            var second = new FairgroundVisitState();

            first.Remember(Plane("table"), AttractionId.BalloonThrow);

            Assert.AreEqual("table", first.SelectedPlane?.Id);
            Assert.AreEqual(AttractionId.BalloonThrow, first.PendingAttraction);
            Assert.IsFalse(second.SelectedPlane.HasValue);
            Assert.AreEqual(AttractionId.None, second.PendingAttraction);
        }

        [Test]
        public void RememberPlane_ClearsThePendingAttraction()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.DuckFishing, AttractionDifficulty.Medium);

            session.Remember(Plane("floor"));

            Assert.AreEqual("floor", session.SelectedPlane?.Id);
            Assert.AreEqual(AttractionId.None, session.PendingAttraction);
            Assert.AreEqual(AttractionDifficulty.None, session.PendingDifficulty);
        }

        [Test]
        public void LeaveAttraction_KeepsTheFloor()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.FerrisWheel);

            session.LeaveAttraction();

            Assert.AreEqual("floor", session.SelectedPlane?.Id);
            Assert.AreEqual(AttractionId.None, session.PendingAttraction);
        }

        [Test]
        public void Remember_KeepsTheDifficultyUntilLeave()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.BalloonThrow, AttractionDifficulty.Hard);

            Assert.AreEqual(AttractionId.BalloonThrow, session.PendingAttraction);
            Assert.AreEqual(AttractionDifficulty.Hard, session.PendingDifficulty);

            session.LeaveAttraction();

            Assert.AreEqual("floor", session.SelectedPlane?.Id);
            Assert.AreEqual(AttractionId.None, session.PendingAttraction);
            Assert.AreEqual(AttractionDifficulty.None, session.PendingDifficulty);
        }

        [Test]
        public void SetDifficulty_IsIgnoredWhileARoundIsOpen()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.DuckFishing, AttractionDifficulty.Easy);
            session.Progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: true, score: 6);
            session.SetDifficulty(AttractionDifficulty.Easy);
            session.BeginRound();

            session.SetDifficulty(AttractionDifficulty.Hard);

            Assert.IsTrue(session.RoundOpen);
            Assert.AreEqual(AttractionDifficulty.Easy, session.LockedDifficulty);
            Assert.AreEqual(AttractionDifficulty.Easy, session.PendingDifficulty);

            session.EndRound();
            session.SetDifficulty(AttractionDifficulty.Hard);
            Assert.AreEqual(AttractionDifficulty.Hard, session.PendingDifficulty);
            session.BeginRound();
            Assert.AreEqual(AttractionDifficulty.Hard, session.LockedDifficulty);
        }

        [Test]
        public void SetDifficulty_FlipsBetweenEasyAndHard()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.BalloonThrow, AttractionDifficulty.Easy);

            session.SetDifficulty(AttractionDifficulty.Hard);
            Assert.AreEqual(AttractionDifficulty.Hard, session.PendingDifficulty);

            session.SetDifficulty(AttractionDifficulty.Easy);
            Assert.AreEqual(AttractionDifficulty.Easy, session.PendingDifficulty);

            session.SetDifficulty(AttractionDifficulty.Medium);
            Assert.AreEqual(AttractionDifficulty.Easy, session.PendingDifficulty);
        }

        [Test]
        public void Clear_DropsFloorAndAttraction()
        {
            var session = new FairgroundVisitState();
            session.Remember(Plane("floor"), AttractionId.BasketballHoop, AttractionDifficulty.Easy);

            session.Clear();

            Assert.IsFalse(session.SelectedPlane.HasValue);
            Assert.AreEqual(AttractionId.None, session.PendingAttraction);
            Assert.AreEqual(AttractionDifficulty.None, session.PendingDifficulty);
        }

        [Test]
        public void Clear_KeepsTheSavedProgress()
        {
            var session = new FairgroundVisitState();
            session.Progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, false, 2);
            session.Remember(Plane("floor"), AttractionId.DuckFishing, AttractionDifficulty.Easy);

            session.Clear();

            Assert.IsFalse(session.SelectedPlane.HasValue);
            Assert.IsTrue(session.Progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int score));
            Assert.AreEqual(2, score);
        }

        static DetectedPlane Plane(string id)
        {
            return new DetectedPlane(
                id,
                PlanePose.Identity,
                System.Array.Empty<PlanePoint>(),
                PlaneSemanticClassification.Floor,
                PlaneAlignmentKind.HorizontalUp);
        }
    }
}
