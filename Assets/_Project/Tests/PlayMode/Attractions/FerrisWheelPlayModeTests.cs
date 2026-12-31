using System.Collections;
using CesiumForUnity;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions.FerrisWheel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View;
using Fairground.View.Attractions;
using Fairground.View.Attractions.FerrisWheel;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.FerrisWheel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class FerrisWheelPlayModeTests
    {
        readonly ProgressSaveGuard _save = new ProgressSaveGuard();

        [SetUp]
        public void SetUp() => _save.Capture();

        [TearDown]
        public void TearDown()
        {
            _save.Restore();
            FairgroundVisit.Close();
            ActivePhotorealisticCity.ReleaseCurrent();
        }

        [UnityTest]
        public IEnumerator SceneLoad_DoesNotMeanTheCityIsAvailable()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.FerrisWheel.SceneName);
            var city = AttractionSceneTestHelper.Require<ActivePhotorealisticCity>();
            var guide = AttractionSceneTestHelper.Require<LondonLandmarkGuide>();
            var eyes = Camera.main;
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(
                city.gameObject,
                "Londres",
                () => null,
                city.GetComponent<CesiumCameraManager>(),
                eyes,
                ride: true);

            yield return null;
            yield return null;
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);
            Assert.IsFalse(city.Available);
            Assert.IsFalse(city.MeshVisible);
            if (guide.PlacesTab != null)
                Assert.IsFalse(guide.PlacesTab.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator FullLap_RecordsAVisitOnlyWhenTheCityIsAvailable()
        {
            Camera eyes = MainCamera();
            var visit = new FairgroundVisitState();
            FairgroundVisit.Deliver(visit);

            var hostObject = new GameObject("Londres");
            var city = hostObject.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(hostObject, "Londres", () => null, null, eyes, ride: true);

            var rideObject = new GameObject("FerrisWheelGame");
            var rig = rideObject.AddComponent<FerrisWheelRigView>();
            var wheel = new GameObject("Wheel");
            wheel.transform.SetParent(rideObject.transform, false);
            rig.Configure(wheel.transform, new[] { wheel.transform });
            rig.PassengerOnBoard = true;
            var host = rideObject.AddComponent<FerrisWheelAttractionHost>();
            host.Configure(rig, 1, new FerrisWheelViewModel(360f));

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null && host.ViewModel.CircuitComplete,
                3f,
                "The fast test lap did not complete.");
            yield return null;
            Assert.IsFalse(city.Available);
            Assert.IsFalse(visit.Progress.IsExplored(AttractionId.FerrisWheel));

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "LondonVisitMesh";
            mesh.transform.position = eyes.transform.position + eyes.transform.forward * 2f;
            city.AcceptTile(city.LoadGeneration, null, mesh);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => city.Available,
                2f,
                "The held London tile did not become available.");
            yield return AttractionSceneTestHelper.WaitUntil(
                () => visit.Progress.IsExplored(AttractionId.FerrisWheel),
                2f,
                "A full lap with an available city did not record the visit.");
            Assert.AreEqual(1, visit.Progress.ExploredCount);
            visit.Progress.RecordRide(AttractionId.FerrisWheel);
            Assert.AreEqual(1, visit.Progress.ExploredCount);

            Object.Destroy(mesh);
            Object.Destroy(rideObject);
            Object.Destroy(hostObject);
            if (_camera != null)
                Object.Destroy(_camera);
        }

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
                yield return GazeInput.LookAndPress(guide.PlaceHit("westminster"));
                Assert.IsTrue(guide.ReadingOpen);
                yield return GazeInput.LookAndPress(guide.ReadingCard.GetComponentInChildren<HudSignPanel>().transform);
                Assert.IsFalse(guide.ReadingOpen);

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

        GameObject _camera;

        Camera MainCamera()
        {
            Camera current = Camera.main;
            if (current != null)
                current.tag = "Untagged";

            _camera = new GameObject("FerrisVisitCamera");
            _camera.tag = "MainCamera";
            Camera camera = _camera.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1.6f, -2f);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            return camera;
        }
    }
}
