using Fairground.Core.Attractions;
using Fairground.Model;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class ProgressRestoreGuardTests
    {
        [Test]
        public void LegitimateSave_RestoresZeroRecordFerrisCelebrationHardUnlockAndFairPoints()
        {
            var progress = new FairgroundProgress();
            progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, won: false, score: 0);
            progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, won: true, score: 30);
            progress.RecordRide(AttractionId.FerrisWheel);
            Assert.IsTrue(progress.IsHardUnlocked(AttractionId.BalloonThrow));

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(ProgressCodec.Encode(progress), restored);

            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int ducks));
            Assert.AreEqual(0, ducks);
            Assert.IsTrue(restored.IsExplored(AttractionId.FerrisWheel));
            Assert.IsTrue(restored.IsHardUnlocked(AttractionId.BalloonThrow));
            Assert.AreEqual(progress.FairPoints, restored.FairPoints);
            Assert.AreEqual(progress.ExploredCount, restored.ExploredCount);

            VisitRemaining(progress);
            Assert.IsTrue(progress.TryBeginCelebration());
            var celebrated = new FairgroundProgress();
            ProgressCodec.Decode(ProgressCodec.Encode(progress), celebrated);
            Assert.IsTrue(celebrated.CelebrationPlayed);
            Assert.IsTrue(celebrated.IsExplored(AttractionId.FerrisWheel));
            Assert.AreEqual(progress.FairPoints, celebrated.FairPoints);
        }

        [Test]
        public void TamperedSave_IgnoresUnknownExploredIdsAndNegativeScores()
        {
            const string tampered =
                "v1\n" +
                "C 1\n" +
                "M 2 1 0 0\n" +
                "M 1 1 30 1\n" +
                "M 5 1 -8 1\n" +
                "E 4\n" +
                "E 99\n" +
                "E 0\n" +
                "E 1\n" +
                "E 2\n";

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(tampered, restored);

            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int ducks));
            Assert.AreEqual(0, ducks);
            Assert.IsTrue(restored.IsHardUnlocked(AttractionId.BalloonThrow));
            Assert.IsFalse(restored.TryGetRecord(AttractionId.BasketballHoop, AttractionDifficulty.Easy, out _));
            Assert.IsTrue(restored.IsExplored(AttractionId.FerrisWheel));
            Assert.IsTrue(restored.IsExplored(AttractionId.BalloonThrow));
            Assert.IsTrue(restored.IsExplored(AttractionId.DuckFishing));
            Assert.IsFalse(restored.IsExplored((AttractionId)99));
            Assert.IsFalse(restored.IsExplored(AttractionId.None));
            Assert.AreEqual(3, restored.ExploredCount);
            Assert.IsFalse(restored.MapComplete);
            Assert.IsTrue(restored.CelebrationPlayed);
        }

        [Test]
        public void BasketballRecordAboveFairReference_IsKept()
        {
            var progress = new FairgroundProgress();
            int aboveReference = BasketballHoopBalance.FairTargetScore + 4;
            progress.RecordMatch(AttractionId.BasketballHoop, AttractionDifficulty.Easy, won: true, score: aboveReference);

            var restored = new FairgroundProgress();
            ProgressCodec.Decode(ProgressCodec.Encode(progress), restored);

            Assert.IsTrue(restored.TryGetRecord(AttractionId.BasketballHoop, AttractionDifficulty.Easy, out int score));
            Assert.AreEqual(aboveReference, score);
            Assert.Greater(score, 20);
            Assert.AreEqual(progress.FairPoints, restored.FairPoints);
        }

        static void VisitRemaining(FairgroundProgress progress)
        {
            AttractionDescriptor[] playable = AttractionCatalog.Playable;
            for (int i = 0; i < playable.Length; i++)
            {
                AttractionId id = playable[i].Id;
                if (progress.IsExplored(id))
                    continue;
                if (AttractionPlaces.IsRide(id))
                    progress.RecordRide(id);
                else
                    progress.RecordMatch(id, AttractionDifficulty.Easy, won: false, score: 1);
            }
        }
    }
}
