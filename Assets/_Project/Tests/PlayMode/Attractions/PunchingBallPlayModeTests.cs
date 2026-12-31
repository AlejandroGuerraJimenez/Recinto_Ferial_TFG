using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.PunchingBall;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.PunchingBall;
using Fairground.ViewModel.Attractions.PunchingBall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class PunchingBallPlayModeTests
    {
        [UnityTest]
        public IEnumerator PunchingBallScene_LoadsAndStartsPlaying()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.PunchingBall.SceneName);

            var controller = AttractionSceneTestHelper.Require<PunchingBallAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "PunchingBall ViewModel was not created.");

            Assert.AreEqual(MatchPhase.NotStarted, controller.ViewModel.Phase);
            Assert.IsFalse(controller.ViewModel.CanPunch);
            Assert.AreEqual(PunchingBallBalance.StartingPunches, controller.ViewModel.PunchesRemaining);
            Assert.AreEqual(PunchingBallBalance.WinScoreThreshold, controller.ViewModel.WinScoreThreshold);
            StringAssert.Contains("Pulsa INICIO", PunchingBallHud.Status(controller.ViewModel));

            controller.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel.IsPlaying && controller.ViewModel.CanPunch,
                3f,
                "PunchingBall ViewModel did not enter Playing.");

            PunchingBallViewModel vm = controller.ViewModel;
            Assert.AreEqual(AttractionId.PunchingBall, controller.AttractionId);
            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.Greater(vm.PunchesRemaining, 0);
            Assert.AreEqual(0, vm.BestScore);
            Assert.IsNotNull(Object.FindAnyObjectByType<PunchPadView>());
            Assert.IsNotNull(Object.FindAnyObjectByType<BoothHudView>());
        }

        [UnityTest]
        public IEnumerator PunchingBallScene_StrongPunch_WinsMatch()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.PunchingBall.SceneName);

            var controller = AttractionSceneTestHelper.Require<PunchingBallAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "PunchingBall ViewModel was not created.");

            var pad = AttractionSceneTestHelper.Require<PunchPadView>();
            PunchingBallViewModel vm = controller.ViewModel;
            controller.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.CanPunch && pad.CanAcceptPunch,
                3f,
                "PunchingBall ViewModel was not ready to punch.");
            int punchesBefore = vm.PunchesRemaining;

            yield return AttractionSceneTestHelper.WaitUntil(
                () => pad.CanAcceptPunch, 3f, "The arm did not deploy.");
            Assert.IsTrue(pad.TryApplyImpact(8f), "Strong impact should be accepted by the pad.");

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.PunchesRemaining == punchesBefore - 1,
                2f,
                "Punch was not registered in the ViewModel.");

            Assert.GreaterOrEqual(vm.BestScore, vm.WinScoreThreshold);
            Assert.AreEqual(MatchPhase.Won, vm.Phase);
            Assert.AreEqual("¡Fuerza!", PunchingBallHud.Status(vm));
        }

        [UnityTest]
        public IEnumerator PunchingBallScene_WeakPunches_CanLoseAndRestart()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.PunchingBall.SceneName);

            var controller = AttractionSceneTestHelper.Require<PunchingBallAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "PunchingBall ViewModel was not created.");

            var pad = AttractionSceneTestHelper.Require<PunchPadView>();
            PunchingBallViewModel vm = controller.ViewModel;
            controller.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.IsPlaying,
                3f,
                "PunchingBall ViewModel did not enter Playing.");

            while (vm.Phase == MatchPhase.Playing)
            {
                int punchesBefore = vm.PunchesRemaining;
                Assert.Greater(punchesBefore, 0, "Match still Playing but no punches remain.");
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => pad.CanAcceptPunch, 3f, "Pad did not become ready for the next punch.");
                Assert.IsTrue(pad.TryApplyImpact(1.5f), "Weak impact should still consume a punch.");

                yield return AttractionSceneTestHelper.WaitUntil(
                    () => vm.PunchesRemaining < punchesBefore || vm.Phase != MatchPhase.Playing,
                    2f,
                    "Pad/ViewModel did not react to weak punch.");
            }

            Assert.AreEqual(MatchPhase.Lost, vm.Phase);
            Assert.Less(vm.BestScore, vm.WinScoreThreshold);

            controller.RestartMatch();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.Greater(vm.PunchesRemaining, 0);
            Assert.AreEqual(0, vm.BestScore);
            Assert.IsTrue(vm.CanPunch);
        }
    }
}
