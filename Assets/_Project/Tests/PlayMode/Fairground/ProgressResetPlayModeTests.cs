using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model;
using Fairground.Tests.PlayMode.Support;
using Fairground.View;
using Fairground.ViewModel;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Fairground
{
    /// <summary>
    /// Cancel and confirm go through the map plates. The placed floor stays.
    /// </summary>
    public sealed class ProgressResetPlayModeTests
    {
        readonly ProgressSaveGuard _save = new ProgressSaveGuard();
        GameObject _floor;
        GameObject _camera;
        FairgroundParcelPads _pads;

        [SetUp]
        public void SetUp() => _save.Capture();

        [TearDown]
        public void TearDown()
        {
            _save.Restore();
            FairgroundVisit.Close();
            if (_floor != null)
                Object.Destroy(_floor);
            if (_camera != null)
                Object.Destroy(_camera);
        }

        [UnityTest]
        public IEnumerator Cancel_KeepsRecordsUnlocksAndThePlacedMap()
        {
            FairgroundVisitState visit = PlaceMap(won: true);
            AssertMeters("1/5", "40/400");
            Assert.IsTrue(Visited(AttractionId.DuckFishing).activeSelf);

            yield return Press("Reiniciar");
            GameObject card = GameObject.Find("ResetCard");
            Assert.IsTrue(card.activeInHierarchy);
            Assert.IsTrue(Mentions(card, "récords"));

            yield return Press("Cancelar");
            Assert.IsFalse(Named("ResetCard").activeSelf);
            Refresh(visit);
            AssertMeters("1/5", "40/400");
            Assert.IsTrue(Visited(AttractionId.DuckFishing).activeSelf);
            Assert.IsTrue(visit.Progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsNotNull(GameObject.Find("WorldMap"));
            Assert.AreEqual("floor", visit.SelectedPlane?.Id);

            var restored = new FairgroundProgress();
            FairgroundProgressStore.LoadInto(restored);
            Assert.IsTrue(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out int score));
            Assert.AreEqual(6, score);
            Assert.IsTrue(restored.IsHardUnlocked(AttractionId.DuckFishing));
        }

        [UnityTest]
        public IEnumerator Confirm_ClearsMetersLocksAndSummary_AndKeepsTheMap()
        {
            FairgroundVisitState visit = PlaceMap(won: true);
            yield return Press("Reiniciar");
            yield return Press("Confirmar");
            Refresh(visit);

            AssertMeters("0/5", "0/400");
            Assert.IsFalse(Visited(AttractionId.DuckFishing).activeSelf);
            Assert.IsFalse(visit.Progress.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.AreEqual(0, visit.Progress.ExploredCount);
            Assert.IsNotNull(GameObject.Find("WorldMap"));
            Assert.IsNotNull(_floor);
            Assert.AreEqual("floor", visit.SelectedPlane?.Id);

            Aim(AttractionId.DuckFishing, visit);
            string card = Popup(AttractionId.DuckFishing);
            StringAssert.Contains("Sin jugar", card);
            StringAssert.Contains(EntryCardText.HardLocked, card);

            var restored = new FairgroundProgress();
            FairgroundProgressStore.LoadInto(restored);
            Assert.AreEqual(0, restored.ExploredCount);
            Assert.AreEqual(0, restored.FairPoints);
            Assert.IsFalse(restored.IsHardUnlocked(AttractionId.DuckFishing));
            Assert.IsFalse(restored.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out _));
        }

        FairgroundVisitState PlaceMap(bool won)
        {
            Camera current = Camera.main;
            if (current != null)
                current.tag = "Untagged";

            _camera = new GameObject("MapCamera");
            _camera.tag = "MainCamera";
            _camera.AddComponent<Camera>();

            _floor = new GameObject("Floor");
            var surface = _floor.AddComponent<PlaneSurfaceVisual>();
            var floor = new DetectedPlane(
                "floor",
                PlanePose.Identity,
                System.Array.Empty<PlanePoint>(),
                PlaneSemanticClassification.Floor,
                PlaneAlignmentKind.HorizontalUp);
            surface.ApplySnapshot(floor, false, default);

            var visit = new FairgroundVisitState();
            visit.Remember(floor, AttractionId.DuckFishing, AttractionDifficulty.Easy);
            if (won)
                visit.Progress.RecordMatch(AttractionId.DuckFishing, AttractionDifficulty.Easy, true, 6);

            FairgroundProgressStore.Save(visit.Progress);
            FairgroundVisit.Deliver(visit);

            _pads = new FairgroundParcelPads();
            _pads.Show(surface, null, visit.Progress);
            return visit;
        }

        void Refresh(FairgroundVisitState visit)
        {
            _pads.Show(_floor.GetComponent<PlaneSurfaceVisual>(), null, visit.Progress);
        }

        void Aim(AttractionId id, FairgroundVisitState visit)
        {
            Transform pad = GameObject.Find(AttractionCatalog.DisplayName(id)).transform;
            var ray = new Ray(pad.position + Vector3.up * 2f, Vector3.down);
            _pads.Show(_floor.GetComponent<PlaneSurfaceVisual>(), ray, visit.Progress);
        }

        static bool Mentions(GameObject card, string words)
        {
            TextMeshPro[] lines = card.GetComponentsInChildren<TextMeshPro>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].text != null && lines[i].text.Contains(words))
                    return true;
            }

            return false;
        }

        static void AssertMeters(string explored, string points)
        {
            string exploration = GameObject.Find("Exploracion").GetComponentInChildren<TextMeshPro>().text;
            string competition = GameObject.Find("Competicion").GetComponentInChildren<TextMeshPro>().text;
            StringAssert.Contains(explored, exploration);
            StringAssert.Contains(points, competition);
        }

        static GameObject Visited(AttractionId id)
        {
            Transform pad = GameObject.Find(AttractionCatalog.DisplayName(id)).transform;
            return pad.Find("Visited").gameObject;
        }

        static string Popup(AttractionId id)
        {
            Transform pad = GameObject.Find(AttractionCatalog.DisplayName(id)).transform;
            Transform popup = pad.GetComponentInChildren<TextMeshPro>(true).transform;
            TextMeshPro[] texts = pad.GetComponentsInChildren<TextMeshPro>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == "Body")
                    return texts[i].text;
            }

            Assert.Fail("The entry card has no body.");
            return popup.name;
        }

        static GameObject Named(string name)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == name)
                    return all[i].gameObject;
            }

            return null;
        }

        static IEnumerator Press(string plate)
        {
            // The caption and its clickable plate share a name.
            var button = System.Array.Find(Object.FindObjectsByType<BoxCollider>(), c => c.name == plate);
            Assert.IsNotNull(button, $"Missing active button: {plate}");
            Transform target = button.transform;
            Camera camera = Camera.main;
            camera.transform.position = target.position + target.up * 0.4f;
            yield return GazeInput.LookAndPress(target);
        }
    }
}
