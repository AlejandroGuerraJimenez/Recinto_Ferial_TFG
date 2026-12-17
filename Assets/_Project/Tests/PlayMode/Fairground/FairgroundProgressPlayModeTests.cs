using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Model;
using Fairground.View;
using Fairground.ViewModel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Fairground
{
    public sealed class FairgroundProgressPlayModeTests
    {
        [UnityTest]
        public IEnumerator Store_RestoresALossThenAWinWithoutAddingTheCityAgain()
        {
            PlayerPrefs.DeleteKey(FairgroundProgressStore.Key);

            var first = new FairgroundProgress();
            first.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, false, 1);
            FairgroundProgressStore.Save(first);

            var reopened = new FairgroundProgress();
            FairgroundProgressStore.LoadInto(reopened);
            Assert.AreEqual(1, reopened.ExploredCount);
            Assert.IsFalse(reopened.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsTrue(reopened.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int ducks));
            Assert.AreEqual(1, ducks);

            reopened.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, true, 6);
            FairgroundProgressStore.Save(reopened);

            var again = new FairgroundProgress();
            FairgroundProgressStore.LoadInto(again);
            Assert.IsTrue(again.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.AreEqual(1, again.ExploredCount);
            Assert.AreEqual(reopened.FairPoints, again.FairPoints);

            int points = again.FairPoints;
            again.RecordRide(AttractionId.FerrisWheel);
            Assert.AreEqual(points, again.FairPoints);
            Assert.AreEqual(2, again.ExploredCount);

            string wheel = EntryCardText.Body(AttractionId.FerrisWheel, again);
            StringAssert.Contains(EntryCardText.RideDone, wheel);
            StringAssert.DoesNotContain("Fácil", wheel);
            StringAssert.DoesNotContain("Difícil", wheel);

            string ducksCard = EntryCardText.Body(AttractionId.DuckFishing, again);
            StringAssert.Contains("Fácil  6", ducksCard);
            StringAssert.DoesNotContain(EntryCardText.HardLocked, ducksCard);

            PlayerPrefs.DeleteKey(FairgroundProgressStore.Key);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(FairgroundProgressStore.Key);
        }
    }
}
