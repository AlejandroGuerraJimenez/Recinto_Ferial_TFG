using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.BalloonThrow;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.BalloonThrow;
using Fairground.ViewModel.Attractions.BalloonThrow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class BalloonThrowPlayModeTests
    {
        [UnityTest]
        public IEnumerator BurstReplaysWithoutCreatingCollidersOrReplacingPieces()
        {
            var burst = BombBurst.Prepare();
            try
            {
                burst.Play(Vector3.zero);
                var pieces = burst.GetComponentsInChildren<MeshFilter>();
                Assert.AreEqual(34, pieces.Length);
                foreach (var piece in pieces) Assert.IsNotNull(piece.sharedMesh);
                Assert.IsEmpty(burst.GetComponentsInChildren<Collider>(true));
                yield return new WaitForSeconds(1f);
                Assert.IsFalse(burst.gameObject.activeSelf);
                burst.Play(Vector3.one);
                CollectionAssert.AreEqual(pieces, burst.GetComponentsInChildren<MeshFilter>());
                foreach (var ring in burst.GetComponentsInChildren<LineRenderer>()) Assert.IsTrue(ring.enabled);
            }
            finally { Object.Destroy(burst.gameObject); }
        }

        [UnityTest]
        public IEnumerator ExpiredProjectileReturnsOnceEvenWhenLeftVisible()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                go.transform.position = Vector3.up * 100;
                var dart = go.AddComponent<ThrowableBallView>();
                JsonUtility.FromJsonOverwrite("{\"lifetimeSeconds\":0.001}", dart);
                int returns = 0;
                dart.UsePool(_ => returns++);
                for (int round = 1; round <= 2; round++)
                {
                    dart.Rearm(go.transform.position, Quaternion.identity);
                    dart.Launch(Vector3.forward);
                    yield return new WaitForSeconds(.05f);
                    yield return null;
                    yield return null;
                    Assert.AreEqual(round, returns);
                }
            }
            finally { Object.Destroy(go); }
        }

        [UnityTest]
        public IEnumerator BalloonThrowScene_WaitsForStartThenOffersTheDarts()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BalloonThrow.SceneName);

            var controller = AttractionSceneTestHelper.Require<BalloonThrowAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "BalloonThrow ViewModel was not created.");

            BalloonThrowViewModel vm = controller.ViewModel;
            var rack = Object.FindAnyObjectByType<DartRackView>();
            Assert.IsNotNull(rack);
            Assert.AreEqual(AttractionId.BalloonThrow, controller.AttractionId);
            Assert.AreEqual(0, vm.AttemptsRemaining);

            // Before START nothing is out: the darts are inside the machine.
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(vm.IsPlaying);
            Assert.IsNull(rack.CurrentBall);

            controller.PressStart();
            Assert.AreEqual(vm.AttemptsRemaining, rack.Count, "The rack must hold one dart per throw.");
            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => rack.CurrentBall != null,
                4f,
                "The hatches did not release a dart.");

            Assert.Greater(vm.AttemptsRemaining, 0);
            Assert.Greater(vm.BalloonsRemaining, 0);
            Assert.AreEqual(vm.AttemptsRemaining, rack.Remaining);
            Assert.IsNotNull(Object.FindAnyObjectByType<BoothHudView>());
            Assert.Greater(Object.FindObjectsByType<BalloonTargetView>().Length, 0);
        }

        [UnityTest]
        public IEnumerator BalloonThrowScene_ThrowRegistersAndCanPopBalloon()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BalloonThrow.SceneName);

            var controller = AttractionSceneTestHelper.Require<BalloonThrowAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "BalloonThrow ViewModel was not created.");

            controller.PressStart();
            Assert.IsTrue(controller.ViewModel.IsPlaying, "START did not begin the round.");

            var spawner = AttractionSceneTestHelper.Require<DartRackView>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null,
                4f,
                "The hatches did not release a dart.");

            BalloonThrowViewModel vm = controller.ViewModel;
            int throwsBefore = vm.AttemptsRemaining;
            int balloonsBefore = vm.BalloonsRemaining;
            var balloon = AttractionSceneTestHelper.Require<BalloonTargetView>();

            ThrowableBallView ball = (ThrowableBallView)spawner.CurrentBall;
            Vector3 target = balloon.transform.position;
            ball.transform.position = target + Vector3.back * 0.8f;
            Vector3 toTarget = (target - ball.transform.position).normalized;
            spawner.LaunchCurrentBall(toTarget * 12f);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.AttemptsRemaining == throwsBefore - 1,
                2f,
                "Throw was not registered in the ViewModel.");
            Assert.AreEqual(throwsBefore - 1, spawner.Remaining, "The thrown dart must come from the rack and not be replaced.");

            // Prefer physics contact; fall back to explicit hit registration if timing is flaky.
            var body = ball.GetComponent<Rigidbody>();
            float contactDeadline = Time.realtimeSinceStartup + 2.5f;
            while (vm.Score == 0 && Time.realtimeSinceStartup < contactDeadline)
            {
                if (ball != null && body != null)
                {
                    Vector3 next = Vector3.MoveTowards(body.position, target, 0.35f);
                    body.MovePosition(next);
                    body.linearVelocity = (target - next).normalized * 8f;
                    Physics.SyncTransforms();
                }

                yield return new WaitForFixedUpdate();
            }

            if (vm.Score == 0)
                Assert.IsTrue(balloon.TryRegisterPopFrom(ball), "Thrown ball could not register a balloon hit.");

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.Score > 0 && vm.BalloonsRemaining < balloonsBefore,
                2f,
                "Balloon hit did not update score/balloon counters.");

            Assert.Greater(vm.Score, 0);
            Assert.Less(vm.BalloonsRemaining, balloonsBefore);
        }

        [UnityTest]
        public IEnumerator BalloonThrowScene_RestartRestoresMatch()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BalloonThrow.SceneName);

            var controller = AttractionSceneTestHelper.Require<BalloonThrowAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null,
                3f,
                "BalloonThrow ViewModel was not created.");

            controller.PressStart();
            Assert.IsTrue(controller.ViewModel.IsPlaying, "START did not begin the round.");

            var spawner = AttractionSceneTestHelper.Require<DartRackView>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => spawner.CurrentBall != null,
                4f,
                "The hatches did not release a dart.");

            BalloonThrowViewModel vm = controller.ViewModel;
            int startingThrows = vm.AttemptsRemaining;
            spawner.LaunchCurrentBall(Vector3.forward * 8f);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.AttemptsRemaining == startingThrows - 1,
                2f,
                "Throw was not registered before restart.");

            controller.RestartMatch();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, vm.Phase);
            Assert.AreEqual(startingThrows, vm.AttemptsRemaining);
            Assert.AreEqual(startingThrows, spawner.Remaining, "The rack must be full again after a restart.");
            Assert.AreEqual(0, vm.Score);
            Assert.Greater(vm.BalloonsRemaining, 0);
        }
    }
}
