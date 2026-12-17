using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.BasketballHoop;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.BasketballHoop;
using Fairground.ViewModel.Attractions.BasketballHoop;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class BasketballHoopPlayModeTests
    {
        /// <summary>Scene loaded: the machine waits. START swings the gate up, offers a ball and begins the round.</summary>
        static IEnumerator StartRound(BasketballHoopAttractionHost controller)
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "BasketballHoop ViewModel was not created.");

            if (!controller.ViewModel.IsPlaying)
                controller.PressStart();

            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel.IsPlaying,
                3f,
                "BasketballHoop ViewModel did not enter Playing.");
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_WaitsForStartWithTheGateShut()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            var spawner = AttractionSceneTestHelper.Require<BallMagazineView>();
            var gate = AttractionSceneTestHelper.Require<BallGateView>();
            yield return null;

            BasketballHoopViewModel vm = controller.ViewModel;
            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.IsFalse(vm.CanThrow);
            Assert.IsNull(spawner.CurrentBall);
            Assert.AreEqual(4, spawner.Count);
            Assert.AreEqual(BasketballHoopLayout.RampBallLocals().Length, spawner.Count);
            Assert.IsFalse(gate.IsOpen);

            controller.PressStart();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.IsTrue(gate.IsOpen);
            Assert.IsNotNull(spawner.CurrentBall);
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_ThrownBallsAreNotBroughtBack()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(controller);

            var spawner = AttractionSceneTestHelper.Require<BallMagazineView>();
            for (int i = 0; i < spawner.Count; i++)
            {
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => spawner.CurrentBall != null,
                    3f,
                    "Ball " + i + " was not offered.");

                spawner.LaunchCurrentBall(Vector3.forward * 2f);
                yield return null;
            }

            yield return new WaitForSeconds(1.5f);

            Assert.IsNull(spawner.CurrentBall, "A thrown ball came back during the round.");
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_LoadsAndStartsPlaying()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(controller);

            BasketballHoopViewModel vm = controller.ViewModel;
            Assert.AreEqual(AttractionId.BasketballHoop, controller.AttractionId);
            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.Greater(vm.SecondsLeft, 0);
            Assert.AreEqual(0, vm.Score);
            Assert.IsTrue(vm.CanThrow);
            Assert.IsNotNull(Object.FindAnyObjectByType<BallMagazineView>());
            Assert.IsNotNull(Object.FindAnyObjectByType<BoothHudView>());
            Assert.IsNotNull(Object.FindAnyObjectByType<BasketDetectorView>());
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_ThrowRegistersAndCanScoreOnce()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(controller);

            var spawner = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null,
                3f,
                "Ball spawner did not provide a ball.");

            BasketballHoopViewModel vm = controller.ViewModel;
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            BasketballBallView ball = (BasketballBallView)spawner.CurrentBall;

            // Moving a stock ball changes which ball the magazine selects. Launch first.
            spawner.LaunchCurrentBall(Vector3.down * 4f);
            Assert.IsTrue(ball.IsThrown);
            Assert.AreNotSame(ball, spawner.CurrentBall);
            Assert.IsTrue(vm.CanThrow);

            // Let the actual rim trigger score the descending ball.
            var body = ball.GetComponent<Rigidbody>();
            body.position = detector.transform.position + Vector3.up * 0.35f;
            Physics.SyncTransforms();

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.Score > 0,
                2f,
                "Basket did not update the score.");

            int score = vm.Score;
            Assert.IsFalse(detector.TryRegisterScoreFrom(ball));
            Assert.AreEqual(score, vm.Score);
            Assert.IsTrue(vm.CanThrow);
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_RestartRestoresMatch()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(controller);

            var spawner = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null,
                3f,
                "Ball spawner did not provide a ball.");

            BasketballHoopViewModel vm = controller.ViewModel;
            BasketballBallView ball = (BasketballBallView)spawner.CurrentBall;
            spawner.LaunchCurrentBall(Vector3.forward * 8f);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != ball,
                2f,
                "Throw did not release the ball before restart.");

            controller.RestartMatch();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.AreEqual(BasketballHoopBalance.RoundSeconds, vm.SecondsLeft);
            Assert.AreEqual(0, vm.Score);
            Assert.IsTrue(vm.CanThrow);
        }
    }
}
