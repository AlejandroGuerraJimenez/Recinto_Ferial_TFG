using System.Collections;
using System.Collections.Generic;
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
        [Test]
        public void ReleaseIgnoresBackswingAndSeparatesShortAndLongThrows()
        {
            var go = new GameObject("Release samples");
            try
            {
                var release = go.AddComponent<HeldThrowRelease>();
                release.AddSample(0, Vector3.forward);
                for (int i = 0; i <= 8; i++)
                    release.AddSample(.12f + i * .01f, Vector3.forward * (.01f * i));
                Assert.That(release.RecentVelocity().z, Is.EqualTo(1f).Within(.001f));
                for (int i = 0; i <= 8; i++)
                    release.AddSample(.5f + i * .01f, Vector3.forward * (.03f * i));
                Assert.That(release.RecentVelocity().z, Is.EqualTo(3f).Within(.001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void OnlyCompleteDownwardPassesThroughTheOpeningScore()
        {
            var down = Vector3.down * 4;
            var path = new BasketDetectorView.Passage();
            path.Begin(Vector3.up * .18f, down);
            Assert.IsFalse(path.Advance(Vector3.down * .02f));
            Assert.IsFalse(path.Advance(Vector3.up * .08f), "Rim bounce");
            Assert.IsFalse(path.Advance(Vector3.down * .16f));
            path = default;
            path.Begin(new Vector3(.2f, .18f, 0), down);
            Assert.IsFalse(path.Advance(new Vector3(.2f, -.15f, 0)), "Side entry");
            path = default;
            path.Begin(Vector3.down * .2f, -down);
            Assert.IsFalse(path.Advance(Vector3.up * .15f));
            path.Begin(Vector3.up * .18f, down);
            Assert.IsFalse(path.Advance(Vector3.down * .15f), "Reverse then return");
            path = default;
            path.Begin(Vector3.up * .18f, down);
            Assert.IsTrue(path.Advance(Vector3.down * .15f));
            Assert.IsFalse(path.Advance(Vector3.down * .25f));
        }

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
            Assert.Less(gate.Amount, 0.01f);
            BasketballBallView[] stock = Object.FindObjectsByType<BasketballBallView>();
            Assert.AreEqual(4, stock.Length);
            AssertHeld(stock);

            controller.PressStart();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.IsTrue(gate.IsOpen);
            Assert.IsNotNull(spawner.CurrentBall);
            if (gate.Amount < 0.9f)
                AssertHeld(stock);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => gate.Amount >= 0.9f && Grabbable(spawner.CurrentBall),
                3f,
                "The open gate did not hand back a grabbable ball.");
        }

        [UnityTest]
        public IEnumerator BasketballHoopScene_ReplenishesAShotAndScoresItOnce()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);

            var controller = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(controller);

            var spawner = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null && !spawner.CurrentBall.GetComponent<Rigidbody>().isKinematic,
                3f, "The gate never released the balls.");

            var stock = new BasketballBallView[spawner.Count];
            var seen = new HashSet<BasketballBallView>();
            Assert.AreEqual(4, stock.Length);
            int launches = 0;
            for (int batch = 0; batch < 3; batch++)
            {
                for (int i = 0; i < stock.Length; i++)
                {
                    stock[i] = (BasketballBallView)spawner.CurrentBall;
                    Assert.IsNotNull(stock[i]);
                    Assert.IsFalse(stock[i].AlreadyScored, "The parked ball still remembered a basket.");
                    Assert.IsFalse(stock[i].GetComponent<Rigidbody>().isKinematic);
                    Assert.IsTrue(Grabbable(stock[i]), "A returned ball must be grabbable.");
                    if (batch == 0)
                        seen.Add(stock[i]);
                    else
                        Assert.IsTrue(seen.Contains(stock[i]), "The magazine built a new ball.");

                    spawner.LaunchCurrentBall(Vector3.down);
                    launches++;
                    Assert.IsTrue(stock[i].IsThrown);
                    Assert.IsTrue(stock[i].TryMarkScored());
                    Assert.IsFalse(stock[i].TryMarkScored(), "The same shot scored twice.");
                }

                Assert.IsNull(spawner.CurrentBall);
                foreach (BasketballBallView thrown in stock)
                    thrown.LeavePlay();
                yield return null;
            }

            Assert.AreEqual(12, launches);
            Assert.AreEqual(4, seen.Count);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null,
                3f,
                "The magazine did not replenish a ball.");

            BasketballHoopViewModel vm = controller.ViewModel;
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            BasketballBallView ball = (BasketballBallView)spawner.CurrentBall;
            spawner.LaunchCurrentBall(Vector3.down * 4f);
            var shot = ball.GetComponent<Rigidbody>();
            shot.position = detector.transform.position + Vector3.up * 0.35f;
            Physics.SyncTransforms();

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.Score > 0,
                2f,
                "The replenished ball did not score.");

            int score = vm.Score;
            Assert.AreEqual(2, score);
            Assert.IsFalse(detector.TryRegisterScoreFrom(ball));
            Assert.AreEqual(score, vm.Score);
            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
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
        public IEnumerator ReversePassAndReturnDoNotScore()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(() => magazine.CurrentBall != null, 3f, "No ball");
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            var body = magazine.CurrentBall.GetComponent<Rigidbody>();
            magazine.LaunchCurrentBall(Vector3.up * 3.2f);
            body.position = detector.transform.position - Vector3.up * .32f;
            Physics.SyncTransforms();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => body.position.y > detector.transform.position.y + .05f, 1f, "Ball did not cross upwards");
            yield return AttractionSceneTestHelper.WaitUntil(
                () => body.position.y < detector.transform.position.y - .15f, 1f, "Ball did not fall back");
            Assert.AreEqual(0, host.ViewModel.Score);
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

        static void AssertHeld(BasketballBallView[] balls)
        {
            for (int i = 0; i < balls.Length; i++)
            {
                Assert.IsTrue(balls[i].GetComponent<Rigidbody>().isKinematic, "A ball moved while the gate was shut.");
                Assert.IsFalse(Grabbable(balls[i]), "A ball could be grabbed while the gate was shut.");
            }
        }

        static bool Grabbable(ThrownPropView ball)
        {
            if (ball == null)
                return false;

            var grab = ball.GetComponent("XRGrabInteractable") as Behaviour;
            return grab != null && grab.isActiveAndEnabled;
        }
    }
}
