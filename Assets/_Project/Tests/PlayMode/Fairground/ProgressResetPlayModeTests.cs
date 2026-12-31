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
            {
                _floor.SetActive(false);
                Object.Destroy(_floor);
            }
            if (_camera != null)
            {
                _camera.SetActive(false);
                Object.Destroy(_camera);
            }
        }

        [TestCase(AttractionId.DuckFishing)]
        [TestCase(AttractionId.BasketballHoop)]
        [TestCase(AttractionId.BalloonThrow)]
        [TestCase(AttractionId.PunchingBall)]
        public void EnterButtonReceivesRayThroughHoverBridge(AttractionId id)
        {
            PlaceMap(won: false);
            var pad = System.Array.Find(_floor.GetComponentsInChildren<ParcelPad>(), p => p.AttractionId == id);
            Assert.IsNotNull(pad);
            _camera.transform.position = pad.transform.position + new Vector3(0f, 1.4f, -1f);
            pad.SetHovered(true, false);
            var button = pad.GetComponentInChildren<EntryButton>();
            var bridge = pad.GetComponentInChildren<HoverBridge>();
            Assert.IsNotNull(button);
            Assert.IsNotNull(bridge);
            Physics.SyncTransforms();
            var origin = button.transform.position - button.transform.forward;
            var ray = new Ray(origin, button.transform.forward);
            Assert.IsTrue(bridge.GetComponent<BoxCollider>().Raycast(ray, out _, 1f));
            Assert.IsTrue(_pads.TryPick(ray, out var picked, out bool confirmed));
            Assert.AreEqual(id, picked);
            Assert.IsTrue(confirmed, "The hover volume intercepted the button.");
        }

        [UnityTest]
        public IEnumerator ExitDialog_GazeCanCancelAndMapActionsAreBlocked()
        {
            PlaceMap(won: true);
            _camera.transform.position = new Vector3(0f, 4f, -4f);
            ExitPrompt.ToggleQuit();
            try
            {
                yield return null;
                var cancel = Object.FindAnyObjectByType<ExitPrompt>().transform.Find("Cancel");
                var direction = cancel.position - _camera.transform.position;
                _camera.transform.rotation = Quaternion.LookRotation(direction);
                yield return null;
                Physics.SyncTransforms();
                Assert.IsTrue(QuestUiAim.HitsAny(cancel, 3f));
                yield return GazeInput.LookAndPress(cancel);
                Assert.IsFalse(ExitPrompt.IsOpen);

                _camera.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                ExitPrompt.ToggleQuit();
                yield return Press("Reiniciar");
                Assert.IsTrue(ExitPrompt.IsOpen);
                Assert.IsFalse(Named("ResetCard").activeSelf);
            }
            finally
            {
                if (ExitPrompt.IsOpen) ExitPrompt.ToggleQuit();
            }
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
            var button = System.Array.Find(Object.FindObjectsByType<BoxCollider>(), c => c.name == plate);
            Assert.IsNotNull(button, $"Missing active button: {plate}");
            Transform target = button.transform;
            var caption = target.GetComponentInChildren<TextMeshPro>();
            Assert.IsNotNull(caption);
            if (plate == "Reiniciar") Assert.AreEqual("Borrar progreso", caption.text);
            Assert.Less(Vector3.Distance(caption.transform.position, target.position), .06f);
            Assert.Greater(button.bounds.size.x, .08f);
            Camera camera = Camera.main;
            camera.transform.position = target.position - target.forward * 0.45f;
            yield return GazeInput.LookAndPress(target);
        }
    }
}
