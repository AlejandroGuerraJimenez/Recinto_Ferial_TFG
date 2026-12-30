using System.Collections;
using CesiumForUnity;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions.FerrisWheel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.FerrisWheel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class FerrisWheelPlayModeTests
    {
        [UnityTest]
        public IEnumerator GuideCanReopenAndBothPanelsFollowTheCabin()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.FerrisWheel.SceneName);
            var guide = AttractionSceneTestHelper.Require<LondonLandmarkGuide>();
            var city = AttractionSceneTestHelper.Require<ActivePhotorealisticCity>();
            var eyes = Camera.main;
            var cabin = new GameObject("GuideTestCabin");
            GameObject mesh = null;
            try
            {
                // The ferris scene may not have a live tileset. Hold the London
                // request and feed a visible tile so Lugares can appear.
                city.HoldForTest = true;
                city.AssumeNetwork(true);
                ActivePhotorealisticCity.Open(
                    city.gameObject,
                    "Londres",
                    () => null,
                    city.GetComponent<CesiumCameraManager>(),
                    eyes,
                    ride: true);

                mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.name = "LondonGuideMesh";
                mesh.transform.position = eyes.transform.position + eyes.transform.forward * 2f;
                city.AcceptTile(city.LoadGeneration, null, mesh);
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => city.MeshVisible,
                    2f,
                    "The held London tile did not become visible.");
                yield return AttractionSceneTestHelper.WaitUntil(
                    () => guide.PlacesTab != null && guide.PlacesTab.gameObject.activeInHierarchy,
                    2f,
                    "Lugares did not appear after the London mesh.");

                var tab = guide.PlacesTab;
                tab.position = eyes.transform.position + 40 * Vector3.up;
                LondonLandmarkGuide.FollowCabin(cabin.transform);
                var reading = cabin.transform.Find("LandmarkReading");
                Assert.AreSame(cabin.transform, tab.parent);
                Assert.IsNotNull(reading);
                Assert.Less(Vector3.Distance(eyes.transform.position, tab.position), 1.2f);
                Assert.Less(Vector3.Distance(eyes.transform.position, reading.position), 1.2f);
                Assert.IsNotNull(guide.PlacesHit);
                Assert.IsNotNull(guide.PlaceHit("westminster"));
                Assert.IsNotNull(cabin.transform.Find("Lugares"));
                for (int i = 0; i < 2; i++)
                {
                    yield return GazeInput.LookAndPress(guide.PlacesHit);
                    Assert.IsTrue(guide.LabelsHidden);
                    yield return GazeInput.LookAndPress(guide.PlacesHit);
                    Assert.IsFalse(guide.LabelsHidden);
                }

                yield return GazeInput.LookAndPress(guide.PlaceHit("thames-westminster"));
                Assert.IsTrue(guide.ReadingOpen);
            }
            finally
            {
                if (mesh != null)
                    Object.Destroy(mesh);
                Object.Destroy(cabin);
            }
        }

        [UnityTest]
        public IEnumerator FerrisWheelScene_SpinsAndKeepsCabinsUpright()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.FerrisWheel.SceneName);

            var controller = AttractionSceneTestHelper.Require<FerrisWheelAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null && controller.ViewModel.IsRiding,
                3f,
                "FerrisWheel ViewModel did not enter Riding.");

            var rig = AttractionSceneTestHelper.Require<FerrisWheelRigView>();
            Assert.AreEqual(AttractionId.FerrisWheel, controller.AttractionId);
            Assert.AreEqual(FerrisWheelPhase.Riding, controller.ViewModel.Phase);
            Assert.AreEqual(FerrisWheelSiteLayout.CabinCount, rig.CabinCount);
            Assert.IsNotNull(rig.Wheel);
            Assert.IsNotNull(rig.GetCabin(0).Find(FerrisWheelTicketBooth.SeatName), "Every pod needs a seat for the rider.");
            Assert.IsNotNull(Object.FindAnyObjectByType<FerrisWheelTicketBooth>(), "The ticket booth is missing.");
            GameObject floor = GameObject.Find("WalkFloor");
            Assert.IsNotNull(floor, "The platform walk floor is missing.");
            Assert.AreEqual(LayerMask.NameToLayer("Ignore Raycast"), floor.layer);

            float startAngle = controller.ViewModel.AngleDegrees;
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel.AngleDegrees > startAngle + 8f,
                3f,
                "Ferris wheel angle did not advance.");

            float wheelZ = rig.Wheel.localEulerAngles.z;
            float delta = Mathf.DeltaAngle(controller.ViewModel.AngleDegrees, wheelZ);
            Assert.Less(Mathf.Abs(delta), 1f);
            Assert.Greater(Vector3.Dot(rig.GetCabin(0).up, Vector3.up), 0.98f);
        }
    }
}
