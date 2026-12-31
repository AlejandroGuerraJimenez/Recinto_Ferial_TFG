using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.BalloonThrow;
using Fairground.View.Attractions.BasketballHoop;
using Fairground.View.Attractions.DuckFishing;
using Fairground.View.Attractions.PunchingBall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class PlayAreaCollisionPlayModeTests
    {
        [UnityTest]
        public IEnumerator StickLocomotionStopsAgainstASolid()
        {
            AttractionPhysicsLayers.ApplySceneMatrix();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "J05Wall";
            wall.transform.position = new Vector3(0f, 1f, 1.2f);
            wall.transform.localScale = new Vector3(2f, 2f, 0.2f);
            AttractionPhysicsLayers.MarkSolid(wall);

            try
            {
                Physics.SyncTransforms();
                Vector3 allowed = AttractionLocomotion.Resolve(
                    new Vector3(0f, 1.6f, 0f),
                    new Vector3(0f, 0f, 1.4f),
                    AttractionPhysicsLayers.LocomotionMask);
                Assert.Less(allowed.z, 1.1f, "The stick step walked through the solid.");
                Assert.Greater(allowed.z, 0.2f, "The stick step stopped too far from the solid.");
            }
            finally
            {
                Object.Destroy(wall);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator BalloonThrow_InvalidReleaseDoesNotScore()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BalloonThrow.SceneName);
            var host = AttractionSceneTestHelper.Require<BalloonThrowAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel != null, 3f, "ViewModel missing.");
            host.PressStart();

            var spawner = AttractionSceneTestHelper.Require<DartRackView>();
            yield return AttractionSceneTestHelper.WaitUntil(() => spawner.CurrentBall != null, 4f, "No dart.");
            var balloon = AttractionSceneTestHelper.Require<BalloonTargetView>();
            ThrowableBallView dart = (ThrowableBallView)spawner.CurrentBall;

            dart.Launch(Vector3.forward * 4f);
            Assert.IsTrue(dart.ThrowFromValidPose, "A rack launch in front of the machine must stay legal.");
            Assert.IsTrue(balloon.TryRegisterPopFrom(dart));

            balloon.Rearm();
            dart.Rearm(balloon.transform.position, Quaternion.identity);
            dart.Launch(Vector3.forward);
            Assert.IsFalse(dart.ThrowFromValidPose, "A dart released on the targets must be illegal.");
            Assert.IsFalse(balloon.TryRegisterPopFrom(dart));
        }

        [UnityTest]
        public IEnumerator BasketballHoop_RampLaunchKeepsCanastaScoring()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel != null, 3f, "ViewModel missing.");
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel.IsPlaying, 3f, "Round did not start.");

            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(() => magazine.CurrentBall != null, 3f, "No ball");
            var detector = AttractionSceneTestHelper.Require<BasketDetectorView>();
            BasketballBallView ball = (BasketballBallView)magazine.CurrentBall;
            magazine.LaunchCurrentBall(Vector3.down * 4f);
            Assert.IsTrue(ball.ThrowFromValidPose, "A magazine launch from the ramp must stay a legal shot.");

            var body = ball.GetComponent<Rigidbody>();
            body.position = detector.transform.position + Vector3.up * 0.35f;
            body.linearVelocity = Vector3.down * 4f;
            Physics.SyncTransforms();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel.Score > 0, 2f, "Legal ramp shot did not score.");
            Assert.IsFalse(detector.TryRegisterScoreFrom(ball));
        }

        [UnityTest]
        public IEnumerator BoothScenes_HaveSolidsAndAPlayAreaGuard()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            var duckMachine = AttractionSceneTestHelper.Require<DuckFishingMachineView>();
            Assert.Greater(duckMachine.GetComponentsInChildren<BoxCollider>().Length, 4);
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayAreaGuard>());

            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.PunchingBall.SceneName);
            var pad = AttractionSceneTestHelper.Require<PunchPadView>();
            Transform machine = pad.transform.parent;
            Assert.IsNotNull(machine);
            Assert.AreEqual("PunchMachine", machine.name);
            Assert.IsNotNull(machine.Find("Colliders"));
            Assert.Greater(machine.GetComponentsInChildren<BoxCollider>().Length, 3);
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayAreaGuard>());

            var fist = GameObject.Find("PunchFist");
            Assert.IsNotNull(fist);
            Assert.IsTrue(fist.GetComponent<Collider>().isTrigger, "The punch fist must stay a trigger so panel rays can pass.");
        }

        [UnityTest]
        public IEnumerator BasketballBalls_StayOnTheGrabMask()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.BasketballHoop.SceneName);
            var host = AttractionSceneTestHelper.Require<BasketballHoopAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel != null, 3f, "ViewModel missing.");
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel.IsPlaying, 3f, "Round did not start.");
            var magazine = AttractionSceneTestHelper.Require<BallMagazineView>();
            yield return AttractionSceneTestHelper.WaitUntil(() => magazine.CurrentBall != null, 3f, "No ball");
            var ball = (BasketballBallView)magazine.CurrentBall;
            Assert.AreEqual(AttractionPhysicsLayers.Throwable, ball.gameObject.layer);

            var casters = Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.SphereInteractionCaster>(
                FindObjectsInactive.Include);
            Assert.Greater(casters.Length, 0, "The XR rig needs a near caster to grab balls.");
            bool grabSeesBall = false;
            for (int i = 0; i < casters.Length; i++)
            {
                if ((casters[i].physicsLayerMask.value & (1 << ball.gameObject.layer)) != 0)
                    grabSeesBall = true;
            }

            Assert.IsTrue(grabSeesBall, "Near grab must include the throwable layer.");
        }
    }
}
