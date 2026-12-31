using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Tests.PlayMode.Support;
using Fairground.View;
using Fairground.View.Attractions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    /// <summary>
    /// City card, plain court and a held load. Cesium itself is not asked to download.
    /// </summary>
    public sealed class CityRecoveryPlayModeTests
    {
        GameObject _camera;
        GameObject _host;

        [Test]
        public void UnknownSceneDoesNotLockTheNextTransition()
        {
            MainCamera();
            var existing = Object.FindAnyObjectByType<PlaneDetectionStatusView>();
            Assert.IsFalse(AttractionExit.TryEnter("MissingFairgroundScene"));
            Assert.IsFalse(AttractionExit.IsBusy);
            var notice = Object.FindAnyObjectByType<PlaneDetectionStatusView>();
            Assert.IsNotNull(notice);
            StringAssert.Contains("volver a intentarlo", notice.GetComponentInChildren<TMPro.TextMeshPro>().text);
            if (existing == null) Object.Destroy(notice.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            ActivePhotorealisticCity.ReleaseCurrent();
            if (_host != null)
                Object.Destroy(_host);
            if (_camera != null)
                Object.Destroy(_camera);
        }

        [UnityTest]
        public IEnumerator Booth_PlayWithoutCity_LastsUntilTheNextVisit_LondonHasNoPlainCourt()
        {
            Camera eyes = MainCamera();
            int calls = 0;
            _host = new GameObject("Rio");
            ActivePhotorealisticCity.Open(_host, "Rio", () =>
            {
                calls++;
                return null;
            }, null, eyes);
            ActivePhotorealisticCity city = _host.GetComponent<ActivePhotorealisticCity>();
            city.AssumeNetwork(true);

            yield return Shown();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(CityFault.TilesetFailed, city.Fault);
            Assert.IsTrue(city.transform.Find("CityRecovery/Jugar sin ciudad").gameObject.activeSelf);
            Assert.IsTrue(city.transform.Find("CityRecovery/Reintentar").gameObject.activeSelf);
            Assert.IsTrue(city.transform.Find("CityRecovery/Volver al mapa").gameObject.activeSelf);

            yield return GazeInput.LookAndPress(city.transform.Find("CityRecovery/Reintentar"));
            Assert.AreEqual(2, calls);
            yield return Shown();
            Assert.AreEqual(CityFault.TilesetFailed, city.Fault);

            yield return GazeInput.LookAndPress(city.transform.Find("CityRecovery/Jugar sin ciudad"));
            Assert.IsTrue(city.PlayingPlain);
            // Fault and the recovery card are refreshed in LateUpdate.
            yield return null;
            Assert.IsNotNull(GameObject.Find("PlainCourt"));
            Assert.AreEqual(CityFault.None, city.Fault);
            Assert.IsFalse(city.transform.Find("CityRecovery").gameObject.activeSelf);

            var next = new GameObject("Next");
            ActivePhotorealisticCity.Open(next, "Sydney", () => null, null, eyes);
            Assert.IsFalse(next.GetComponent<ActivePhotorealisticCity>().PlayingPlain);
            yield return null; // Destroy removes the previous court at the end of the frame.
            Assert.IsNull(GameObject.Find("PlainCourt"));

            ActivePhotorealisticCity.ReleaseCurrent();
            Object.Destroy(next);
            Object.Destroy(_host);
            var london = new GameObject("London");
            _host = london;
            ActivePhotorealisticCity.Open(london, "Londres", () => null, null, eyes, ride: true);
            ActivePhotorealisticCity ride = london.GetComponent<ActivePhotorealisticCity>();
            ride.AssumeNetwork(true);
            yield return Shown();
            Assert.IsFalse(ride.transform.Find("CityRecovery/Jugar sin ciudad").gameObject.activeSelf);
            Assert.IsTrue(ride.transform.Find("CityRecovery/Reintentar").gameObject.activeSelf);
            Assert.IsTrue(ride.transform.Find("CityRecovery/Volver al mapa").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator LargeTileContinuesOnNextFrame()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Renderer budget");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(_host, "Rio", () => null, null, eyes);
            var tile = new GameObject("Large tile");
            tile.transform.SetParent(_host.transform);
            for (int i = 0; i < ActivePhotorealisticCity.RendererChecksPerFrame; ++i)
            {
                var part = new GameObject("Hidden");
                part.transform.SetParent(tile.transform);
                part.AddComponent<MeshRenderer>().enabled = false;
            }
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(tile.transform);
            cube.transform.position = eyes.transform.position + 2 * eyes.transform.forward;
            city.AcceptTile(city.LoadGeneration, null, tile);
            yield return null;
            Assert.IsFalse(city.MeshVisible);
            yield return null;
            Assert.IsTrue(city.MeshVisible);
        }

        [UnityTest]
        public IEnumerator TileBudgetDefersVisibleTileWithoutStarvingIt()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Booth");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(_host, "Rio", () => null, null, eyes);
            for (int i = 0; i < ActivePhotorealisticCity.TileChecksPerFrame; ++i)
            {
                var tile = new GameObject("Empty");
                tile.transform.SetParent(_host.transform);
                city.AcceptTile(city.LoadGeneration, null, tile);
            }
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(_host.transform);
            cube.transform.position = eyes.transform.position + 2 * eyes.transform.forward;
            city.AcceptTile(city.LoadGeneration, null, cube);
            yield return null;
            Assert.IsFalse(city.MeshVisible);
            yield return null;
            Assert.IsTrue(city.MeshVisible);
        }

        [UnityTest]
        public IEnumerator HeldLoad_IgnoresAStaleTile_AndAHeightMissDoesNotHideTheDelay()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Booth");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(_host, "Rio", () => null, null, eyes);

            Assert.IsTrue(city.LoadBusy);
            int generation = city.LoadGeneration;
            city.Retry();
            Assert.AreEqual(generation, city.LoadGeneration, "A second request started while the first was open.");

            var gap = new GameObject("MissingTile");
            city.AcceptTile(generation - 1, null, gap);
            city.NoteHeightMiss();
            city.AssumeElapsed(CityRecovery.SlowAfterSeconds + 1f);
            yield return null;
            Assert.IsFalse(city.MeshVisible);
            Assert.AreEqual(CityFault.Slow, city.Fault);
            Assert.Greater(city.HeightMisses, 0);
            StringAssert.Contains("tarda", city.transform.Find("CityRecovery").GetComponentInChildren<TMPro.TextMeshPro>().text);

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(_host.transform, false);
            city.AcceptTile(generation, null, mesh);
            city.NoteHeightMiss();
            yield return null;
            Assert.IsTrue(city.MeshVisible);
            Assert.AreEqual(CityFault.None, city.Fault);
            Assert.IsFalse(city.transform.Find("CityRecovery").gameObject.activeSelf);

            city.AssumeElapsed(30f);
            yield return null;
            Assert.AreEqual(CityFault.None, city.Fault, "A loaded city warned after the height sample missed.");

            int settled = city.LoadGeneration;
            ActivePhotorealisticCity.ReleaseCurrent();
            var other = new GameObject("Other");
            var next = other.AddComponent<ActivePhotorealisticCity>();
            next.HoldForTest = true;
            ActivePhotorealisticCity.Open(other, "Sydney", () => null, null, eyes);
            city.AcceptTile(settled, null, mesh);
            Assert.IsFalse(next.MeshVisible);
            Assert.IsFalse(next.Available);
            Object.Destroy(other);
            Object.Destroy(gap);
            Object.Destroy(mesh);
        }

        [UnityTest]
        public IEnumerator EmptyRenderer_DoesNotMakeTheCityAvailable()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("Empty tile");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(_host, "Londres", () => null, null, eyes, ride: true);

            var empty = new GameObject("EmptyRenderer");
            empty.transform.position = eyes.transform.position + 2f * eyes.transform.forward;
            empty.AddComponent<MeshRenderer>();
            city.AcceptTile(city.LoadGeneration, null, empty);
            yield return null;
            yield return null;
            Assert.IsFalse(city.MeshVisible);
            Assert.IsFalse(city.Available);
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = eyes.transform.position + 2f * eyes.transform.forward;
            city.AcceptTile(city.LoadGeneration, null, cube);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => city.Available,
                2f,
                "A usable cube mesh did not make the city available.");
            Assert.IsTrue(city.MeshVisible);
            Assert.AreEqual(CityPhase.Available, city.Phase);
            Object.Destroy(empty);
            Object.Destroy(cube);
        }

        [UnityTest]
        public IEnumerator CancelledRequest_IgnoresALateFailure()
        {
            Camera eyes = MainCamera();
            _host = new GameObject("London");
            var city = _host.AddComponent<ActivePhotorealisticCity>();
            city.HoldForTest = true;
            city.AssumeNetwork(true);
            ActivePhotorealisticCity.Open(_host, "Londres", () => null, null, eyes, ride: true);
            int first = city.LoadGeneration;
            city.AssumeElapsed(CityRecovery.SlowAfterSeconds + 1f);
            yield return Shown();
            city.Retry();
            int second = city.LoadGeneration;
            Assert.AreNotEqual(first, second);
            var stale = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stale.transform.position = eyes.transform.position + 2f * eyes.transform.forward;
            city.AcceptTile(first, null, stale);
            city.AcceptFailure(first, null);
            yield return null;
            yield return null;
            Assert.IsFalse(city.Available);
            Assert.AreEqual(CityPhase.WaitingForMesh, city.Phase);
            Assert.AreNotEqual(CityFault.TilesetFailed, city.Fault);
            Assert.IsTrue(city.LoadBusy);
            Object.Destroy(stale);
        }

        IEnumerator Shown()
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

        Camera MainCamera()
        {
            Camera current = Camera.main;
            if (current != null)
                current.tag = "Untagged";

            _camera = new GameObject("CityCamera");
            _camera.tag = "MainCamera";
            Camera camera = _camera.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1.6f, -2f);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            return camera;
        }
    }
}
