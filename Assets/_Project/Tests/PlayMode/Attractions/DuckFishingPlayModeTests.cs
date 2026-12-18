using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions.DuckFishing;
using Fairground.ViewModel.Attractions.DuckFishing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class DuckFishingPlayModeTests
    {
        readonly ProgressSaveGuard _save = new ProgressSaveGuard();

        [SetUp]
        public void SetUp() => _save.Capture();

        [TearDown]
        public void TearDown()
        {
            _save.Restore();
            FairgroundVisit.Close();
        }

        [UnityTest]
        public IEnumerator DuckFishingScene_LoadsAndStartsPlaying()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            Assert.AreEqual(MatchPhase.NotStarted, host.ViewModel.Phase);
            int before = host.ViewModel.SecondsLeft;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(before, host.ViewModel.SecondsLeft, "The clock ran before START.");
            Assert.IsNotNull(host.StartButton, "The duck booth has no START cap.");

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "DuckFishing ViewModel did not enter Playing.");

            DuckFishingViewModel viewModel = host.ViewModel;
            Assert.AreEqual(AttractionId.DuckFishing, host.AttractionId);
            Assert.AreEqual(MatchPhase.Playing, viewModel.Phase);
            Assert.Greater(viewModel.SecondsLeft, 0);
            Assert.AreEqual(DuckFishingBalance.DuckCount, viewModel.DuckCount);
            Assert.Greater(Object.FindObjectsByType<DuckTargetView>().Length, 0);
            Assert.IsNotNull(
                AttractionSceneTestHelper.Require<DuckFishingMachineView>(),
                "The duck booth with its tank was not built.");
        }

        [UnityTest]
        public IEnumerator DuckFishingScene_CatchScoresAndRestartRestores()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "DuckFishing ViewModel did not enter Playing.");

            DuckFishingViewModel viewModel = host.ViewModel;
            var duck = AttractionSceneTestHelper.Require<DuckTargetView>();
            var hook = AttractionSceneTestHelper.Require<FishingHookView>();

            Assert.IsTrue(hook.TryStartDip());
            Assert.IsTrue(hook.TryCatch(duck));

            yield return AttractionSceneTestHelper.WaitUntil(
                () => viewModel.Score == 1 && viewModel.DucksCaught == 1,
                2f,
                "Duck catch did not update the ViewModel.");

            host.RestartMatch();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, viewModel.Phase);
            Assert.AreEqual(DuckFishingBalance.RoundSeconds, viewModel.SecondsLeft);
            Assert.AreEqual(0, viewModel.Score);
            Assert.AreEqual(0, viewModel.DucksCaught);
        }

        [UnityTest]
        public IEnumerator DuckFishing_LockedModeSurvivesAPanelChange_AndTheNextRoundUsesTheNewOne()
        {
            var visit = new FairgroundVisitState();
            visit.Remember(
                new DetectedPlane(
                    "floor",
                    PlanePose.Identity,
                    System.Array.Empty<PlanePoint>(),
                    PlaneSemanticClassification.Floor,
                    PlaneAlignmentKind.HorizontalUp),
                AttractionId.DuckFishing,
                AttractionDifficulty.Easy);
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            FairgroundVisit.Deliver(visit);
            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The round did not start.");

            Assert.AreEqual(1f, host.ViewModel.SpeedScale);
            visit.SetDifficulty(AttractionDifficulty.Hard);
            Assert.AreEqual(AttractionDifficulty.Easy, visit.LockedDifficulty);
            Assert.AreEqual(1f, host.ViewModel.SpeedScale);

            Assert.IsTrue(host.ViewModel.TryRegisterCatch());
            host.RestartMatch();
            yield return null;
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.IsFalse(visit.Progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out _));

            while (host.ViewModel.IsPlaying)
                host.ViewModel.TryRegisterCatch();

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Phase == MatchPhase.Won,
                3f,
                "Clearing the pond did not win.");
            yield return null;

            Assert.IsTrue(visit.Progress.IsHardUnlocked(AttractionId.DuckFishing));
            visit.SetDifficulty(AttractionDifficulty.Hard);
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The hard round did not start.");

            Assert.AreEqual(1.5f, host.ViewModel.SpeedScale);
            Assert.LessOrEqual(host.ViewModel.SecondsLeft, DuckFishingBalance.HardRoundSeconds);
            FairgroundVisit.Close();
        }
    }
}
