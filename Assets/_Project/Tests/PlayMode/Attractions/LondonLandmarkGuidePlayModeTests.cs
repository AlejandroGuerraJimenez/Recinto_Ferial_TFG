using System.Collections;
using CesiumForUnity;
using Fairground.Core.Attractions;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions;
using Fairground.View.Attractions.FerrisWheel;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    /// <summary>
    /// London guide against a held city. Cesium is not asked to download.
    /// SlowAfterSeconds only warns of delay; these tests drive mesh, fault and retry.
    /// </summary>
    public sealed class LondonLandmarkGuidePlayModeTests
    {
        GameObject _camera;
        GameObject _host;
        GameObject _xr;
        GameObject _mesh;

        [TearDown]
        public void TearDown()
        {
            ActivePhotorealisticCity.ReleaseCurrent();
            if (_mesh != null)
                Object.Destroy(_mesh);
            if (_host != null)
                Object.Destroy(_host);
            if (_xr != null)
                Object.Destroy(_xr);
            if (_camera != null)
                Object.Destroy(_camera);
        }

        [UnityTest]
        public IEnumerator SlowLoad_HidesLettersAndKeepsRetry()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();

            yield return null;
            AssertGuideConcealed(guide);
            Assert.IsFalse(city.MeshVisible);

            city.AssumeElapsed(CityRecovery.SlowAfterSeconds + 1f);
            yield return ShownCard();
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);
            Assert.IsFalse(city.Available);
            Assert.AreEqual(CityFault.Slow, city.Fault);
            StringAssert.Contains("tarda", city.transform.Find("CityRecovery").GetComponentInChildren<TextMeshPro>().text);
            Assert.IsTrue(city.transform.Find("CityRecovery/Reintentar").gameObject.activeSelf);
            Assert.IsTrue(city.transform.Find("CityRecovery/Volver al mapa").gameObject.activeSelf);
            Assert.IsFalse(city.transform.Find("CityRecovery/Jugar sin ciudad").gameObject.activeSelf);
            AssertGuideConcealed(guide);
        }

        [UnityTest]
        public IEnumerator Failure_HidesLetters_RetryRestoresGuide()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Londres");
            ActivePhotorealisticCity.Open(_host, "Londres", () => null, null, eyes, ride: true);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            city.AssumeNetwork(true);
            LondonLandmarkGuide guide = AttachGuide(eyes);

            yield return ShownCard();
            Assert.AreEqual(CityFault.TilesetFailed, city.Fault);
            Assert.AreEqual(CityPhase.Failed, city.Phase);
            Assert.IsFalse(city.Available);
            StringAssert.Contains("no se ha podido cargar", city.transform.Find("CityRecovery").GetComponentInChildren<TextMeshPro>().text);
            Assert.IsTrue(city.transform.Find("CityRecovery/Reintentar").gameObject.activeSelf);
            AssertGuideConcealed(guide);

            city.HoldForTest = true;
            city.Retry();
            yield return null;
            Assert.IsTrue(city.LoadBusy);
            Assert.IsFalse(city.MeshVisible);
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);
            AssertGuideConcealed(guide);

            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);
            Assert.IsTrue(city.MeshVisible);
            Assert.IsTrue(city.Available);
            Assert.AreEqual(CityPhase.Available, city.Phase);
            Assert.AreEqual(CityFault.None, city.Fault);
            Assert.IsTrue(guide.PlacesTab.gameObject.activeInHierarchy);
            Assert.IsNotNull(guide.PlaceHit("westminster"));
            Assert.IsTrue(guide.PlaceHit("westminster").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator AvailableCity_ShowsHudPanels_WithoutDuplicateColliders()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);

            Assert.AreEqual(3, guide.PlacesTab.GetComponentsInChildren<BoxCollider>(true).Length);
            Assert.IsNotNull(guide.PlacesTab.GetComponentInChildren<HudSignPanel>(true));
            Assert.IsNotNull(guide.PlaceHit("westminster"));
            Assert.IsNotNull(guide.PlaceHit("thames-westminster"));
            Transform reading = guide.ReadingCard;
            Assert.IsNotNull(reading);
            Assert.AreEqual(1, reading.GetComponentsInChildren<BoxCollider>(true).Length);
            Assert.IsNotNull(reading.GetComponentInChildren<HudSignPanel>(true));

            Transform westminster = guide.transform.Find("westminster");
            Assert.IsNotNull(westminster);
            Assert.IsNull(westminster.GetComponentInChildren<HudSignPanel>(true));
            Assert.IsNull(westminster.GetComponentInChildren<TextMeshPro>(true));
            Assert.AreEqual(0, westminster.GetComponentsInChildren<BoxCollider>(true).Length);
        }

        [UnityTest]
        public IEnumerator LostCity_ClosesReading_AndKeepsHiddenPlacesOnRecovery()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);

            LondonLandmarkGuide.FollowCabin(_xr.transform);
            yield return null;
            yield return GazeInput.LookAndPress(guide.PlaceHit("westminster"));
            Assert.IsTrue(guide.ReadingOpen);
            yield return GazeInput.LookAndPress(guide.ReadingCard.GetComponentInChildren<HudSignPanel>().transform);
            Assert.IsFalse(guide.ReadingOpen);

            guide.OpenReadingForTest();
            Assert.IsTrue(guide.ReadingOpen);

            city.HoldForTest = true;
            city.Retry();
            yield return null;
            yield return null;
            Assert.IsFalse(city.MeshVisible);
            Assert.IsFalse(city.Available);
            Assert.IsFalse(guide.ReadingOpen);
            AssertGuideConcealed(guide);

            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);
            Assert.IsTrue(guide.PlaceHit("westminster").gameObject.activeInHierarchy);
            Assert.IsTrue(guide.PlacesTab.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator CabinTab_StaysHiddenUntilTheCityMesh()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            yield return null;
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);
            Assert.IsFalse(city.Available);
            AssertGuideConcealed(guide);

            LondonLandmarkGuide.FollowCabin(_xr.transform);
            yield return null;
            AssertGuideConcealed(guide);
            Assert.IsFalse(guide.PlacesTab.gameObject.activeInHierarchy);
            Assert.IsFalse(guide.PlaceHit("westminster").gameObject.activeInHierarchy);

            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);
            Assert.IsTrue(city.Available);
            Assert.IsTrue(guide.PlacesTab.gameObject.activeInHierarchy);
            Assert.IsTrue(guide.PlaceHit("westminster").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator CabinRow_OpensAndClosesAReading()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);

            LondonLandmarkGuide.FollowCabin(_xr.transform);
            yield return null;
            Transform row = guide.PlaceHit("westminster");
            Assert.IsNotNull(row);
            Assert.IsTrue(row.gameObject.activeInHierarchy);

            yield return GazeInput.LookAndPress(row);
            Assert.IsTrue(guide.ReadingOpen, "The cabin row did not open the Westminster reading.");
            AssertReadingPhoto(guide, "Landmarks/westminster");
            yield return GazeInput.LookAndPress(guide.ReadingCard.GetComponentInChildren<HudSignPanel>().transform);
            Assert.IsFalse(guide.ReadingOpen, "The reading card did not close.");

            yield return GazeInput.LookAndPress(guide.PlacesHit);
            Assert.IsFalse(guide.PlacesOpen, "Lugares did not hide the place rows.");
            Assert.IsFalse(guide.PlaceHit("westminster").gameObject.activeInHierarchy);
            yield return GazeInput.LookAndPress(guide.PlacesHit);
            Assert.IsTrue(guide.PlacesOpen, "Lugares did not restore the place rows.");
            Assert.IsTrue(guide.PlaceHit("westminster").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator ReadingCard_ShowsThePlacePhotoWithoutAnExtraCollider()
        {
            Camera eyes = OpenHeldLondon();
            LondonLandmarkGuide guide = AttachGuide(eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            yield return ShowMesh(city, eyes);
            yield return GuideReady(guide);

            LondonLandmarkGuide.FollowCabin(_xr.transform);
            yield return null;
            yield return GazeInput.LookAndPress(guide.PlaceHit("thames-westminster"));
            Assert.IsTrue(guide.ReadingOpen, "The cabin row did not open the Thames reading.");
            Assert.AreEqual(1, guide.ReadingCard.GetComponentsInChildren<BoxCollider>(true).Length);
            AssertReadingPhoto(guide, "Landmarks/thames-westminster");
        }

        static void AssertReadingPhoto(LondonLandmarkGuide guide, string resource)
        {
            Assert.IsNotNull(guide.ReadingPhoto);
            Assert.IsTrue(guide.ReadingPhoto.gameObject.activeInHierarchy);
            var renderer = guide.ReadingPhoto.GetComponent<MeshRenderer>();
            Assert.IsNotNull(renderer);
            Assert.IsNotNull(renderer.sharedMaterial);
            Texture expected = Resources.Load<Texture2D>(resource);
            Assert.IsNotNull(expected, resource);
            Texture shown = renderer.sharedMaterial.HasProperty("_BaseMap")
                ? renderer.sharedMaterial.GetTexture("_BaseMap")
                : renderer.sharedMaterial.mainTexture;
            Assert.AreEqual(expected, shown);
        }

        Camera OpenHeldLondon()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Londres");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(
                _host,
                "Londres",
                () => null,
                _host.GetComponent<CesiumCameraManager>(),
                eyes,
                ride: true);
            return eyes;
        }

        LondonLandmarkGuide AttachGuide(Camera eyes)
        {
            _xr = new GameObject("GuideXr");
            eyes.transform.SetParent(_xr.transform, true);
            LondonLandmarkGuide.Attach(
                _host.transform,
                _xr,
                FerrisWheelSiteLayout.Longitude,
                FerrisWheelSiteLayout.Latitude,
                FerrisWheelSiteLayout.HubHeightMeters,
                _host.GetComponent<ActivePhotorealisticCity>());
            return _host.GetComponentInChildren<LondonLandmarkGuide>();
        }

        IEnumerator ShowMesh(ActivePhotorealisticCity city, Camera eyes)
        {
            if (_mesh != null)
                Object.Destroy(_mesh);

            _mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _mesh.name = "LondonTestMesh";
            _mesh.transform.position = eyes.transform.position + eyes.transform.forward * 2f;
            city.AcceptTile(city.LoadGeneration, null, _mesh);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => city.MeshVisible,
                2f,
                "The held London tile did not become visible.");
        }

        static IEnumerator GuideReady(LondonLandmarkGuide guide)
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () => guide.PlacesTab != null && guide.PlacesTab.gameObject.activeInHierarchy,
                2f,
                "The London guide did not appear after the city mesh.");
        }

        static IEnumerator ShownCard()
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () =>
                {
                    GameObject card = GameObject.Find("CityRecovery");
                    return card != null && card.activeInHierarchy;
                },
                3f,
                "The city card did not appear.");
        }

        static void AssertGuideConcealed(LondonLandmarkGuide guide)
        {
            AssertLandmarksConcealed(guide);
            if (guide.PlacesTab != null)
            {
                Assert.IsFalse(guide.PlacesTab.gameObject.activeInHierarchy);
                foreach (BoxCollider box in guide.PlacesTab.GetComponentsInChildren<BoxCollider>(true))
                    Assert.IsFalse(box.enabled && box.gameObject.activeInHierarchy, box.name);
            }
        }

        static void AssertLandmarksConcealed(LondonLandmarkGuide guide)
        {
            Assert.IsFalse(guide.ReadingOpen);
            if (guide.ReadingCard != null)
            {
                Assert.IsFalse(guide.ReadingCard.gameObject.activeInHierarchy);
                foreach (TextMeshPro label in guide.ReadingCard.GetComponentsInChildren<TextMeshPro>(true))
                    Assert.IsFalse(label.gameObject.activeInHierarchy, label.text);
            }

            foreach (TextMeshPro label in guide.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (guide.PlacesTab != null && label.transform.IsChildOf(guide.PlacesTab))
                    continue;
                Assert.IsFalse(label.gameObject.activeInHierarchy, label.text);
            }

            foreach (BoxCollider box in guide.GetComponentsInChildren<BoxCollider>(true))
            {
                if (guide.PlacesTab != null && box.transform.IsChildOf(guide.PlacesTab))
                    continue;
                Assert.IsFalse(box.enabled && box.gameObject.activeInHierarchy, box.name);
            }
        }

        Camera MainCamera()
        {
            Camera current = Camera.main;
            if (current != null)
                current.tag = "Untagged";

            _camera = new GameObject("LondonGuideCamera");
            _camera.tag = "MainCamera";
            Camera camera = _camera.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1.6f, -2f);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            return camera;
        }
    }
}
