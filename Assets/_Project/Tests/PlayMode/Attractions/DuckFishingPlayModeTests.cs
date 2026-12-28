using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions.DuckFishing;
using Fairground.View.Attractions;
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
            Assert.AreEqual("Pulsa INICIO", DuckFishingHud.Status(host.ViewModel));
            int before = host.ViewModel.SecondsLeft;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(before, host.ViewModel.SecondsLeft, "The clock ran before START.");
            Assert.IsNotNull(host.StartButton, "The duck booth has no START cap.");

            var button = host.StartButton.transform;
            Assert.AreEqual(DuckFishingMachineLayout.StartSeat, button.localPosition);
            Assert.IsNotNull(button.parent.Find("StartBezel"));
            // World bounds include the rotation of the booth on the map.
            var size = button.GetComponentInChildren<MeshRenderer>().localBounds.size;
            Assert.That(size.x, Is.EqualTo(0.174f).Within(0.002f));
            Assert.That(size.y, Is.EqualTo(0.043f).Within(0.002f));
            var tip = AttractionSceneTestHelper.Require<StartPokeTip>();
            tip.transform.position = button.position + button.up * 0.04f;
            yield return new WaitForFixedUpdate();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "DuckFishing ViewModel did not enter Playing.");

            DuckFishingViewModel viewModel = host.ViewModel;
            Assert.AreEqual(AttractionId.DuckFishing, host.AttractionId);
            Assert.AreEqual(MatchPhase.Playing, viewModel.Phase);
            Assert.Greater(viewModel.SecondsLeft, 0);
            int remaining = viewModel.SecondsLeft;
            ExitPrompt.ToggleLeave(null);
            try
            {
                Assert.IsTrue(ExitPrompt.IsOpen);
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(remaining, viewModel.SecondsLeft);
            }
            finally
            {
                if (ExitPrompt.IsOpen) ExitPrompt.ToggleLeave(null);
            }
            yield return AttractionSceneTestHelper.WaitUntil(
                () => viewModel.SecondsLeft < remaining, 2f, "Clock did not resume after cancelling.");
            Assert.AreEqual(DuckFishingBalance.DuckCount, viewModel.DuckCount);
            Assert.Greater(Object.FindObjectsByType<DuckTargetView>().Length, 0);
            Assert.IsNotNull(
                AttractionSceneTestHelper.Require<DuckFishingMachineView>(),
                "The duck booth with its tank was not built.");
        }

        [UnityTest]
        public IEnumerator EmptyDipLowersAndReturnsWithoutScoring()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel != null, 3f, "No rod");
            host.PressStart();
            var rod = AttractionSceneTestHelper.Require<FishingRodView>();
            rod.transform.position += Vector3.up * 10;
            var hook = rod.Hook;
            float rest = hook.transform.localPosition.y;
            Assert.IsTrue(hook.TryStartDip());
            yield return new WaitForSeconds(.23f);
            Assert.Less(hook.transform.localPosition.y, rest - .05f);
            yield return new WaitForSeconds(.62f);
            Assert.AreEqual(rest, hook.transform.localPosition.y, .005f);
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.IsTrue(hook.CanStartDip);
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

            var hook = AttractionSceneTestHelper.Require<FishingHookView>();
            var ducks = Object.FindObjectsByType<DuckTargetView>();
            Assert.AreEqual(6, ducks.Length);
            foreach (var target in ducks)
            {
                yield return AttractionSceneTestHelper.WaitUntil(() => hook.CanStartDip, 2f, "Hook did not return");
                Assert.IsTrue(hook.TryStartDip());
                Assert.IsTrue(hook.TryCatch(target));
            }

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
            Assert.AreEqual(0, host.ViewModel.DucksCaught);
            Assert.IsFalse(hook.IsReeling);
            foreach (var target in ducks) Assert.IsFalse(target.IsCaught);
            Assert.Greater(host.ViewModel.SecondsLeft, 28);
            Assert.LessOrEqual(host.ViewModel.SecondsLeft, DuckFishingBalance.HardRoundSeconds);
            FairgroundVisit.Close();
        }
    }
}
