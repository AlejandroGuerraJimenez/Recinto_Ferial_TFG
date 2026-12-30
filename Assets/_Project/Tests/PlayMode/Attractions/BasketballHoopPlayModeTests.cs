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
        public void FastSwingLongerThanNinetyCentimetresStillThrows()
        {
            var go = new GameObject("Fast swing");
            try
            {
                var release = go.AddComponent<HeldThrowRelease>();
                for (int i = 0; i <= 10; i++)
                    release.AddSample(i * .01f, Vector3.forward * (.12f * i));
                Assert.That(release.RecentVelocity().z, Is.EqualTo(12f).Within(.05f));
                Assert.That(release.BasketballVelocity().z, Is.EqualTo(12f).Within(.05f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void LateGripAfterARealSwingStillThrowsForward()
        {
            var go = new GameObject("Late grip");
            try
            {
                var release = go.AddComponent<HeldThrowRelease>();
                for (int i = 0; i <= 8; i++)
                    release.AddSample(i * .01f, Vector3.forward * (.04f * i));
                Vector3 held = Vector3.forward * .32f;
                for (int i = 1; i <= 12; i++)
                    release.AddSample(.08f + i * .01f, held);
                Assert.Less(release.RecentVelocity().magnitude, .4f);
                Assert.That(release.BasketballVelocity().z, Is.GreaterThan(2f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TrackingJumpDropsTheBasketball()
        {
            var go = new GameObject("Tracking jump");
            try
            {
                var release = go.AddComponent<HeldThrowRelease>();
                for (int i = 0; i <= 6; i++)
                    release.AddSample(i * .01f, Vector3.forward * (.03f * i));
                release.AddSample(.07f, Vector3.forward * 1.4f);
                Assert.AreEqual(Vector3.zero, release.BasketballVelocity());
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void OnlyCompleteDownwardPassesThroughTheOpeningScore()
        {
            var path = new BasketDetectorView.Passage();
            path.Begin(Vector3.up * .18f);
            Assert.IsFalse(path.Advance(Vector3.down * .02f));
            Assert.IsFalse(path.Advance(Vector3.up * .08f), "Rim bounce");
            Assert.IsTrue(path.Advance(Vector3.down * .16f), "A bounce that then drops through scores.");
            path = default;
            path.Begin(new Vector3(.2f, .18f, 0));
            Assert.IsFalse(path.Advance(new Vector3(.2f, -.15f, 0)), "Side entry");
            path = default;
            path.Begin(Vector3.down * .2f);
            Assert.IsFalse(path.Advance(Vector3.up * .15f));
            Assert.IsFalse(path.Advance(Vector3.down * .15f), "Reverse then return");
            path = default;
            path.Begin(new Vector3(.22f, -.20f, 0));
            Assert.IsFalse(path.Advance(new Vector3(.22f, .18f, 0)), "Rise outside the hoop");
            Assert.IsTrue(path.Advance(Vector3.down * .15f), "A later downward centre pass still scores.");
            path = default;
            path.Begin(Vector3.up * .18f);
            Assert.IsTrue(path.Advance(Vector3.down * .15f), "One step may cross the plane and the confirm height.");
            Assert.IsFalse(path.Advance(Vector3.down * .25f));
            path = default;
            path.Begin(Vector3.up * .04f);
            Assert.IsTrue(path.Advance(Vector3.down * .15f), "A centre just above the plane that drops through scores.");
            path = default;
            path.Begin(new Vector3(0f, .06f, .10f));
            Assert.IsTrue(path.Advance(new Vector3(0f, -.16f, .02f)), "A backboard rebound that enters low still scores.");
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

        /// <summary>
        /// Regression for the V2 Quest miss: a real oblique shot, scored only by the detector.
        /// Hypothesis on the old trigger path: Check ran only inside BasketTrigger, Begin rebuilt the
        /// previous point from velocity, and enteredAbove required that reconstructed y to sit at least
        /// one ball radius above the plane. A Quest arc reaches the ring near the top of its flight, so
        /// the first overlap can happen with a small vertical speed and a centre already close to the
        /// plane. The reconstructed previous y then stays below 0.105 m and the passage never arms,
        /// even though the ball later drops through the middle. Leaving the volume also dropped samples.
        /// This shot starts in front of the hoop with horizontal and downward speed and never calls
        /// TryRegisterScoreFrom. Crossing phase is shifted by fractions of a physics step.
        /// </summary>
        [UnityTest]
        public IEnumerator ObliqueShotWithHorizontalAndDownwardVelocityScores()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            float dt = Time.fixedDeltaTime;
            float[] laterals = { 0.20f, 0.45f, 0.70f };
            float[] phases = { 0f, 0.33f, 0.66f };
            int expected = 0;
            int shot = 0;
            for (int i = 0; i < laterals.Length; i++)
            {
                for (int p = 0; p < phases.Length; p++)
                {
                    yield return WaitForLiveBall(magazine);
                    BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
                    magazine.LaunchCurrentBall(Vector3.zero);
                    var body = ball.GetComponent<Rigidbody>();
                    float phase = phases[p] * dt;
                    Vector3 local = new Vector3(0f, 0.28f + 1.6f * phase, -0.42f);
                    Vector3 velocity = detector.transform.TransformDirection(new Vector3(laterals[i], -1.6f, 3.0f));
                    Place(body, detector.transform.TransformPoint(local), velocity);

                    int before = host.ViewModel.Score;
                    yield return AttractionSceneTestHelper.WaitUntil(
                        () => host.ViewModel.Score >= before + 2 || body.position.y < detector.transform.position.y - 0.35f,
                        2f,
                        "Oblique shot " + shot + " neither scored nor passed the hoop.");

                    Assert.AreEqual(
                        before + 2,
                        host.ViewModel.Score,
                        "Oblique regression shot " + shot
                        + " vx=" + laterals[i]
                        + " phase=" + phases[p]
                        + " did not add exactly 2. Old trigger sampling is the suspected V2 miss.");
                    expected += 2;
                    Assert.AreEqual(expected, host.ViewModel.Score);
                    Assert.IsFalse(detector.TryRegisterScoreFrom(ball), "The same oblique shot scored twice.");
                    ball.LeavePlay();
                    yield return null;
                    shot++;
                }
            }
        }

        [UnityTest]
        public IEnumerator VerticalDropThroughTheHoopScoresOnce()
        {
            yield return ScoreHoopShot(
                new Vector3(0f, 0.35f, 0f),
                new Vector3(0f, -4f, 0f),
                2,
                "Vertical drop did not score.");
        }

        [UnityTest]
        public IEnumerator FastPassThroughTheHoopScoresOnce()
        {
            yield return ScoreHoopShot(
                new Vector3(0f, 0.32f, 0f),
                new Vector3(0f, -18f, 0f),
                2,
                "A fast downward pass did not score.");
        }

        [UnityTest]
        public IEnumerator SideGrazeDoesNotScore()
        {
            yield return ScoreHoopShot(
                new Vector3(0.42f, 0.32f, 0f),
                new Vector3(0f, -4f, 0f),
                0,
                "A drop outside the ring scored.");
        }

        [UnityTest]
        public IEnumerator RimBounceOutDoesNotScore()
        {
            yield return ScoreHoopShot(
                new Vector3(0.23f, 0.30f, 0f),
                new Vector3(0.4f, -3.5f, 0f),
                0,
                "A rim bounce that stayed out scored.");
        }

        [UnityTest]
        public IEnumerator BackboardBounceThatEntersScores()
        {
            yield return ScoreHoopShot(
                new Vector3(0f, 0.22f, -0.18f),
                new Vector3(0f, 1.4f, 4.2f),
                2,
                "A backboard bounce that entered did not score.");
        }

        [UnityTest]
        public IEnumerator LowDropAfterBackboardHeightScores()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.zero);
            var body = ball.GetComponent<Rigidbody>();
            Place(
                body,
                detector.transform.TransformPoint(new Vector3(0f, 0.28f, 0.08f)),
                Vector3.zero);
            yield return new WaitForFixedUpdate();
            Place(
                body,
                detector.transform.TransformPoint(new Vector3(0f, 0.05f, 0.08f)),
                detector.transform.TransformDirection(new Vector3(0f, -2.2f, -0.4f)));

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Score >= 2,
                2f,
                "A ball that entered just above the rim after the board did not score.");
            Assert.AreEqual(2, host.ViewModel.Score);
        }

        [UnityTest]
        public IEnumerator RimBlocksABallAimedAtTheRing()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.zero);
            var body = ball.GetComponent<Rigidbody>();
            body.useGravity = false;
            Place(
                body,
                detector.transform.TransformPoint(new Vector3(0.42f, 0f, 0f)),
                detector.transform.TransformDirection(new Vector3(-5f, 0f, 0f)));

            yield return new WaitForSeconds(0.16f);

            Vector3 local = detector.transform.InverseTransformPoint(body.position);
            Assert.Greater(
                local.x,
                0.22f,
                "The ball passed through the rim. Local x=" + local.x.ToString("F3"));
            Assert.AreEqual(0, host.ViewModel.Score);
        }

        [UnityTest]
        public IEnumerator TwoBallsInTheAirCanEachScoreOnce()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView first = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.zero);
            yield return WaitForLiveBall(magazine);
            BasketballBallView second = (BasketballBallView)magazine.CurrentBall;
            Assert.AreNotSame(first, second);
            magazine.LaunchCurrentBall(Vector3.zero);

            Place(
                first.GetComponent<Rigidbody>(),
                detector.transform.TransformPoint(new Vector3(-0.04f, 0.34f, -0.03f)),
                detector.transform.TransformDirection(new Vector3(0f, -4f, 0f)));
            Place(
                second.GetComponent<Rigidbody>(),
                detector.transform.TransformPoint(new Vector3(0.04f, 0.38f, 0.03f)),
                detector.transform.TransformDirection(new Vector3(0f, -4f, 0f)));

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Score >= 4,
                2f,
                "Two balls through the hoop did not add 4.");
            Assert.AreEqual(4, host.ViewModel.Score);
            Assert.IsTrue(first.AlreadyScored);
            Assert.IsTrue(second.AlreadyScored);
            Assert.IsFalse(detector.TryRegisterScoreFrom(first));
            Assert.IsFalse(detector.TryRegisterScoreFrom(second));
            Assert.AreEqual(4, host.ViewModel.Score);
        }

        [UnityTest]
        public IEnumerator ThrownBallCanBeHeldAndThrownAgain()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.down);
            Assert.IsTrue(ball.IsThrown);
            Assert.IsTrue(ball.TryMarkScored());

            ball.BeginHold();
            Assert.IsFalse(ball.IsThrown, "A grabbed ball must forget the previous shot.");
            Assert.IsFalse(ball.AlreadyScored);
            Assert.IsTrue(Grabbable(ball), "A reused ball must be grabbable again.");

            ball.Launch(Vector3.forward * 4f);
            Assert.IsTrue(ball.IsThrown);
            Assert.That(ball.GetComponent<Rigidbody>().linearVelocity.z, Is.EqualTo(4f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator RecycledBallCanScoreOnTheNextShot()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.zero);
            Place(
                ball.GetComponent<Rigidbody>(),
                detector.transform.TransformPoint(new Vector3(0f, 0.35f, 0f)),
                detector.transform.TransformDirection(new Vector3(0f, -4f, 0f)));
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Score >= 2,
                2f,
                "The first use of the ball did not score.");
            ball.LeavePlay();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => !ball.IsThrown && !ball.AlreadyScored && !ball.GetComponent<Rigidbody>().isKinematic,
                3f,
                "The scored ball was not recycled.");

            float recycleDeadline = Time.realtimeSinceStartup + 3f;
            while (magazine.CurrentBall != ball)
            {
                if (Time.realtimeSinceStartup > recycleDeadline)
                    Assert.Fail("The recycled ball was not offered again.");

                BasketballBallView other = magazine.CurrentBall as BasketballBallView;
                if (other != null)
                {
                    magazine.LaunchCurrentBall(Vector3.down * 8f);
                    other.LeavePlay();
                }

                yield return null;
            }

            Assert.IsFalse(ball.AlreadyScored);
            magazine.LaunchCurrentBall(Vector3.zero);
            Place(
                ball.GetComponent<Rigidbody>(),
                detector.transform.TransformPoint(new Vector3(0f, 0.35f, 0f)),
                detector.transform.TransformDirection(new Vector3(0f, -4f, 0f)));
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Score >= 4,
                2f,
                "The recycled ball did not score on the next shot.");
            Assert.AreEqual(4, host.ViewModel.Score);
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

        static IEnumerator WaitForLiveBall(BallMagazineView magazine)
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () => magazine.CurrentBall != null && !magazine.CurrentBall.GetComponent<Rigidbody>().isKinematic,
                3f,
                "The gate never released a live ball.");
        }

        static void Place(Rigidbody body, Vector3 worldPosition, Vector3 worldVelocity)
        {
            body.position = worldPosition;
            body.linearVelocity = worldVelocity;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        IEnumerator ScoreHoopShot(Vector3 localPosition, Vector3 localVelocity, int expectedScore, string failure)
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return StartRound(host);
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            yield return WaitForLiveBall(magazine);

            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.zero);
            var body = ball.GetComponent<Rigidbody>();
            Place(
                body,
                detector.transform.TransformPoint(localPosition),
                detector.transform.TransformDirection(localVelocity));

            if (expectedScore > 0)
            {
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => host.ViewModel.Score >= expectedScore,
                    2f,
                    failure);
            }
            else
            {
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => body.position.y < detector.transform.position.y - 0.28f,
                    2f,
                    failure + " The ball never dropped past the ring.");
                yield return new WaitForSeconds(0.15f);
            }

            Assert.AreEqual(expectedScore, host.ViewModel.Score, failure);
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
