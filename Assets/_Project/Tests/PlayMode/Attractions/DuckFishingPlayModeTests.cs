using System;
using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions.DuckFishing;
using Fairground.View.Attractions;
using Fairground.ViewModel.Attractions.DuckFishing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class DuckFishingPlayModeTests
    {
        readonly ProgressSaveGuard _save = new ProgressSaveGuard();

        [SetUp]
        public void SetUp() => _save.Capture();

        [TearDown]
        public void TearDown()
        {
            _save.Restore();
            FairgroundVisit.Close();
        }

        [UnityTest]
        public IEnumerator DuckFishingScene_LoadsAndStartsPlaying()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            Assert.AreEqual(MatchPhase.NotStarted, host.ViewModel.Phase);
            Assert.AreEqual("Pulsa INICIO", DuckFishingHud.Status(host.ViewModel));
            bool hudShowsStart = false;
            foreach (var label in host.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
            {
                if (label != null && label.text.IndexOf("INICIO", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    hudShowsStart = true;
            }

            if (!hudShowsStart)
            {
                var hud = UnityEngine.Object.FindAnyObjectByType<BoothHudView>();
                if (hud != null)
                {
                    foreach (var label in hud.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                    {
                        if (label != null && label.text.IndexOf("INICIO", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            hudShowsStart = true;
                    }
                }
            }

            Assert.IsTrue(hudShowsStart, "The duck scoreboard hid the start line.");
            int before = host.ViewModel.SecondsLeft;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(before, host.ViewModel.SecondsLeft, "The clock ran before START.");
            Assert.IsNotNull(host.StartButton, "The duck booth has no START cap.");

            var button = host.StartButton.transform;
            Assert.AreEqual(DuckFishingMachineLayout.StartSeat, button.localPosition);
            Assert.IsNotNull(button.parent.Find("StartBezel"));
            // World bounds include the rotation of the booth on the map.
            var size = button.GetComponentInChildren<MeshRenderer>().localBounds.size;
            Assert.That(size.x, Is.EqualTo(0.174f).Within(0.002f));
            Assert.That(size.y, Is.EqualTo(0.043f).Within(0.002f));
            var tip = AttractionSceneTestHelper.Require<StartPokeTip>();
            tip.transform.position = button.position + button.up * 0.04f;
            yield return new WaitForFixedUpdate();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "DuckFishing ViewModel did not enter Playing.");

            DuckFishingViewModel viewModel = host.ViewModel;
            Assert.AreEqual(AttractionId.DuckFishing, host.AttractionId);
            Assert.AreEqual(MatchPhase.Playing, viewModel.Phase);
            Assert.Greater(viewModel.SecondsLeft, 0);
            int remaining = viewModel.SecondsLeft;
            ExitPrompt.ToggleLeave(null);
            try
            {
                Assert.IsTrue(ExitPrompt.IsOpen);
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(remaining, viewModel.SecondsLeft);
            }
            finally
            {
                if (ExitPrompt.IsOpen) ExitPrompt.ToggleLeave(null);
            }
            yield return AttractionSceneTestHelper.WaitUntil(
                () => viewModel.SecondsLeft < remaining, 2f, "Clock did not resume after cancelling.");
            Assert.AreEqual(DuckFishingBalance.DuckCount, viewModel.DuckCount);
            Assert.Greater(UnityEngine.Object.FindObjectsByType<DuckTargetView>().Length, 0);
            Assert.IsNotNull(
                AttractionSceneTestHelper.Require<DuckFishingMachineView>(),
                "The duck booth with its tank was not built.");
        }

        [UnityTest]
        public IEnumerator EmptyDipLowersAndReturnsWithoutScoring()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(() => host.ViewModel != null, 3f, "No rod");
            host.PressStart();
            var rod = AttractionSceneTestHelper.Require<FishingRodView>();
            rod.transform.position += Vector3.up * 10;
            var hook = rod.Hook;
            float rest = hook.transform.localPosition.y;
            Assert.IsTrue(hook.TryStartDip());
            yield return new WaitForSeconds(.23f);
            Assert.Less(hook.transform.localPosition.y, rest - .05f);
            yield return new WaitForSeconds(.62f);
            Assert.AreEqual(rest, hook.transform.localPosition.y, .005f);
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.IsTrue(hook.CanStartDip);
        }

        [UnityTest]
        public IEnumerator DuckFishingScene_CatchScoresAndRestartRestores()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "DuckFishing ViewModel did not enter Playing.");

            DuckFishingViewModel viewModel = host.ViewModel;
            var duck = AttractionSceneTestHelper.Require<DuckTargetView>();
            var hook = AttractionSceneTestHelper.Require<FishingHookView>();

            Assert.IsTrue(hook.TryStartDip());
            Assert.IsTrue(hook.TryCatch(duck));

            yield return AttractionSceneTestHelper.WaitUntil(
                () => viewModel.Score == 1 && viewModel.DucksCaught == 1,
                2f,
                "Duck catch did not update the ViewModel.");

            host.RestartMatch();
            yield return null;

            Assert.AreEqual(MatchPhase.Playing, viewModel.Phase);
            Assert.AreEqual(DuckFishingBalance.RoundSeconds, viewModel.SecondsLeft);
            Assert.AreEqual(0, viewModel.Score);
            Assert.AreEqual(0, viewModel.DucksCaught);
        }

        [UnityTest]
        public IEnumerator DuckFishing_LockedModeSurvivesAPanelChange_AndTheNextRoundUsesTheNewOne()
        {
            var visit = new FairgroundVisitState();
            visit.Remember(
                new DetectedPlane(
                    "floor",
                    PlanePose.Identity,
                    System.Array.Empty<PlanePoint>(),
                    PlaneSemanticClassification.Floor,
                    PlaneAlignmentKind.HorizontalUp),
                AttractionId.DuckFishing,
                AttractionDifficulty.Easy);
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            FairgroundVisit.Deliver(visit);
            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The round did not start.");

            Assert.AreEqual(1f, host.ViewModel.SpeedScale);
            visit.SetDifficulty(AttractionDifficulty.Hard);
            Assert.AreEqual(AttractionDifficulty.Easy, visit.LockedDifficulty);
            Assert.AreEqual(1f, host.ViewModel.SpeedScale);

            Assert.IsTrue(host.ViewModel.TryRegisterCatch());
            host.RestartMatch();
            yield return null;
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.IsFalse(visit.Progress.TryGetRecord(AttractionId.DuckFishing, AttractionDifficulty.Easy, out _));

            var hook = AttractionSceneTestHelper.Require<FishingHookView>();
            var ducks = UnityEngine.Object.FindObjectsByType<DuckTargetView>();
            Assert.AreEqual(6, ducks.Length);
            foreach (var target in ducks)
            {
                yield return AttractionSceneTestHelper.WaitUntil(() => hook.CanStartDip, 2f, "Hook did not return");
                Assert.IsTrue(hook.TryStartDip());
                Assert.IsTrue(hook.TryCatch(target));
            }

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Phase == MatchPhase.Won,
                3f,
                "Clearing the pond did not win.");
            yield return null;

            Assert.IsTrue(visit.Progress.IsHardUnlocked(AttractionId.DuckFishing));
            visit.SetDifficulty(AttractionDifficulty.Hard);
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The hard round did not start.");

            Assert.AreEqual(1.5f, host.ViewModel.SpeedScale);
            Assert.AreEqual(0, host.ViewModel.DucksCaught);
            Assert.IsFalse(hook.IsReeling);
            foreach (var target in ducks) Assert.IsFalse(target.IsCaught);
            Assert.Greater(host.ViewModel.SecondsLeft, 28);
            Assert.LessOrEqual(host.ViewModel.SecondsLeft, DuckFishingBalance.HardRoundSeconds);
            AssertEvenPondRing(SortedDucks());
            FairgroundVisit.Close();
        }

        [UnityTest]
        public IEnumerator DuckFishing_RearmRestoresSixtyDegreeSlots_AfterStaggeredCapturesAndRestarts()
        {
            var visit = new FairgroundVisitState();
            visit.Remember(
                new DetectedPlane(
                    "floor",
                    PlanePose.Identity,
                    System.Array.Empty<PlanePoint>(),
                    PlaneSemanticClassification.Floor,
                    PlaneAlignmentKind.HorizontalUp),
                AttractionId.DuckFishing,
                AttractionDifficulty.Easy);
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            FairgroundVisit.Deliver(visit);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The easy round did not start.");

            Assert.AreEqual(1f, host.ViewModel.SpeedScale);
            Assert.Greater(host.ViewModel.SecondsLeft, DuckFishingBalance.RoundSeconds - 2);
            DuckTargetView[] ducks = SortedDucks();
            Assert.AreEqual(DuckFishingBalance.DuckCount, ducks.Length);
            AssertEvenPondRing(ducks);
            Assert.AreEqual(0f, ducks[0].RadialAmplitude);

            var hook = AttractionSceneTestHelper.Require<FishingHookView>();
            yield return CatchDuck(hook, ducks[4]);
            yield return new WaitForSeconds(0.35f);
            yield return CatchDuck(hook, ducks[1]);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(2, host.ViewModel.DucksCaught);
            Assert.AreEqual(2, host.ViewModel.Score);

            host.RestartMatch();
            Assert.AreEqual(MatchPhase.Playing, host.ViewModel.Phase);
            Assert.AreEqual(0, host.ViewModel.DucksCaught);
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.AreEqual(DuckFishingBalance.RoundSeconds, host.ViewModel.SecondsLeft);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);

            yield return CatchDuck(hook, ducks[2]);
            host.ViewModel.Tick(DuckFishingBalance.RoundSeconds);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Phase == MatchPhase.Lost,
                2f,
                "The partial round did not expire.");

            host.PressStart();
            Assert.IsTrue(host.ViewModel.IsPlaying);
            Assert.AreEqual(0, host.ViewModel.Score);
            Assert.AreEqual(DuckFishingBalance.RoundSeconds, host.ViewModel.SecondsLeft);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);

            for (int i = ducks.Length - 1; i >= 0; i--)
                yield return CatchDuck(hook, ducks[i]);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Phase == MatchPhase.Won,
                3f,
                "Clearing the pond did not win.");
            Assert.AreEqual(DuckFishingBalance.DuckCount, host.ViewModel.Score);
            Assert.IsTrue(visit.Progress.IsHardUnlocked(AttractionId.DuckFishing));

            visit.SetDifficulty(AttractionDifficulty.Hard);
            host.PressStart();
            Assert.IsTrue(host.ViewModel.IsPlaying, "The hard round did not start.");
            Assert.AreEqual(1.5f, host.ViewModel.SpeedScale);
            Assert.AreEqual(DuckFishingBalance.HardRoundSeconds, host.ViewModel.SecondsLeft);
            Assert.AreEqual(0, host.ViewModel.DucksCaught);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);
            Assert.Greater(ducks[0].RadialAmplitude, 0f);
            Assert.Greater(ducks[1].RadialAmplitude, 0f);
            Assert.AreNotEqual(ducks[0].RadialAmplitude, ducks[1].RadialAmplitude);
            Assert.IsFalse(ducks[0].Motion.IsEasyCircle);

            yield return new WaitForSeconds(0.8f);
            float evenRadius = PlanarRadius(ducks[0]);
            float oddRadius = PlanarRadius(ducks[1]);
            Assert.Greater(Mathf.Abs(evenRadius - oddRadius), 0.02f, "Hard ducks did not sway apart radially.");
            Assert.Less(MaxReach(ducks), DuckFishingMachineLayout.TankRadius);
            Assert.Greater(MinPlanarSeparation(ducks), 0.45f, "Hard ducks bunched after the round started.");

            yield return CatchWithoutJerk(hook, ducks, 5);
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(MinPlanarSeparation(LiveDucks(ducks)), 0.45f, "The pond bunched after a catch.");
            yield return CatchDuck(hook, ducks[0]);
            host.RestartMatch();
            Assert.AreEqual(1.5f, host.ViewModel.SpeedScale);
            Assert.AreEqual(0, host.ViewModel.DucksCaught);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);

            host.ViewModel.Tick(DuckFishingBalance.HardRoundSeconds);
            yield return AttractionSceneTestHelper.WaitUntil(
                () => !host.ViewModel.IsPlaying,
                2f,
                "The hard round did not end.");

            visit.SetDifficulty(AttractionDifficulty.Easy);
            host.PressStart();
            Assert.IsTrue(host.ViewModel.IsPlaying, "The easy round did not return.");
            Assert.AreEqual(1f, host.ViewModel.SpeedScale);
            Assert.AreEqual(DuckFishingBalance.RoundSeconds, host.ViewModel.SecondsLeft);
            Assert.AreEqual(0f, ducks[0].RadialAmplitude);
            Assert.IsTrue(ducks[0].Motion.IsEasyCircle);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);
            FairgroundVisit.Close();
        }

        [UnityTest]
        public IEnumerator DuckFishing_HardCatchAndRoundChange_DoNotClusterRemainingDucks()
        {
            var visit = new FairgroundVisitState();
            visit.Remember(
                new DetectedPlane(
                    "floor",
                    PlanePose.Identity,
                    System.Array.Empty<PlanePoint>(),
                    PlaneSemanticClassification.Floor,
                    PlaneAlignmentKind.HorizontalUp),
                AttractionId.DuckFishing,
                AttractionDifficulty.Easy);
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.DuckFishing.SceneName);
            FairgroundVisit.Deliver(visit);

            var host = AttractionSceneTestHelper.Require<DuckFishingAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel != null,
                3f,
                "DuckFishing ViewModel was not created.");

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.IsPlaying,
                3f,
                "The easy round did not start.");

            var hook = AttractionSceneTestHelper.Require<FishingHookView>();
            DuckTargetView[] ducks = SortedDucks();
            for (int i = 0; i < ducks.Length; i++)
                yield return CatchDuck(hook, ducks[i]);

            yield return AttractionSceneTestHelper.WaitUntil(
                () => host.ViewModel.Phase == MatchPhase.Won,
                3f,
                "Clearing the pond did not win.");

            visit.SetDifficulty(AttractionDifficulty.Hard);
            host.PressStart();
            Assert.IsTrue(host.ViewModel.IsPlaying, "The hard round did not start.");

            ducks = SortedDucks();
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);
            yield return new WaitForSeconds(1.1f);
            Assert.Greater(MinPlanarSeparation(ducks), 0.45f);
            Assert.Less(MaxReach(ducks), DuckFishingMachineLayout.TankRadius);

            yield return CatchWithoutJerk(hook, ducks, 2);
            yield return new WaitForSeconds(0.9f);
            DuckTargetView[] live = LiveDucks(ducks);
            Assert.AreEqual(5, live.Length);
            Assert.Greater(MinPlanarSeparation(live), 0.45f, "Remaining hard ducks clustered after a catch.");
            Assert.Less(MaxReach(live), DuckFishingMachineLayout.TankRadius);

            host.RestartMatch();
            Assert.AreEqual(1.5f, host.ViewModel.SpeedScale);
            AssertDucksRearmed(ducks);
            AssertEvenPondRing(ducks);
            Assert.AreEqual(0f, ducks[0].OrbitTime, 0.0001f);
            FairgroundVisit.Close();
        }

        static DuckTargetView[] SortedDucks()
        {
            DuckTargetView[] ducks = UnityEngine.Object.FindObjectsByType<DuckTargetView>();
            Array.Sort(ducks, (a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
            return ducks;
        }

        static IEnumerator CatchDuck(FishingHookView hook, DuckTargetView duck)
        {
            yield return AttractionSceneTestHelper.WaitUntil(() => hook.CanStartDip, 2f, "Hook did not return");
            Assert.IsTrue(hook.TryStartDip());
            Assert.IsTrue(hook.TryCatch(duck));
        }

        static IEnumerator CatchWithoutJerk(FishingHookView hook, DuckTargetView[] ducks, int index)
        {
            yield return AttractionSceneTestHelper.WaitUntil(() => hook.CanStartDip, 2f, "Hook did not return");
            Vector3[] beforeCatch = LocalPlanar(ducks);
            Assert.IsTrue(hook.TryStartDip());
            Assert.IsTrue(hook.TryCatch(ducks[index]));
            yield return null;
            AssertRemainingDidNotJump(ducks, beforeCatch, index);
        }

        static void AssertDucksRearmed(DuckTargetView[] ducks)
        {
            AssertDucksCatchable(ducks);
            for (int i = 0; i < ducks.Length; i++)
                Assert.AreEqual(0f, ducks[i].OrbitTime, 0.0001f);
        }

        static void AssertDucksCatchable(DuckTargetView[] ducks)
        {
            Assert.AreEqual(DuckFishingBalance.DuckCount, ducks.Length);
            for (int i = 0; i < ducks.Length; i++)
            {
                Assert.AreEqual(i, ducks[i].SlotIndex);
                Assert.IsFalse(ducks[i].IsCaught);
                Collider ring = ducks[i].GetComponentInChildren<Collider>();
                Assert.IsNotNull(ring);
                Assert.IsTrue(ring.enabled, "The ring trigger stayed off after rearm.");
            }
        }

        static void AssertEvenPondRing(DuckTargetView[] ducks)
        {
            var angles = new float[ducks.Length];
            for (int i = 0; i < ducks.Length; i++)
            {
                Vector3 local = ducks[i].transform.localPosition;
                float radius = Mathf.Sqrt(local.x * local.x + local.z * local.z);
                Assert.AreEqual(DuckFishingMachineLayout.PathRadius, radius, 0.02f);
                angles[i] = Mathf.Atan2(local.z, local.x) * Mathf.Rad2Deg;
            }

            for (int i = 0; i < ducks.Length; i++)
            {
                float delta = Mathf.DeltaAngle(angles[i], angles[(i + 1) % ducks.Length]);
                Assert.AreEqual(60f, delta, 2.5f, "Ducks were not reset to 60 degree slots.");
            }
        }

        static float PlanarRadius(DuckTargetView duck)
        {
            Vector3 local = duck.transform.localPosition;
            return Mathf.Sqrt(local.x * local.x + local.z * local.z);
        }

        static float MaxReach(DuckTargetView[] ducks)
        {
            float max = 0f;
            for (int i = 0; i < ducks.Length; i++)
            {
                max = Mathf.Max(max, PlanarRadius(ducks[i]));
                Vector3 ring = ducks[i].transform.parent.InverseTransformPoint(ducks[i].RingPosition);
                max = Mathf.Max(max, Mathf.Sqrt(ring.x * ring.x + ring.z * ring.z));
            }

            return max;
        }

        static float MinPlanarSeparation(DuckTargetView[] ducks)
        {
            float min = 9f;
            for (int i = 0; i < ducks.Length; i++)
            {
                Vector3 a = ducks[i].transform.localPosition;
                for (int j = i + 1; j < ducks.Length; j++)
                {
                    Vector3 b = ducks[j].transform.localPosition;
                    float dx = a.x - b.x;
                    float dz = a.z - b.z;
                    min = Mathf.Min(min, Mathf.Sqrt(dx * dx + dz * dz));
                }
            }

            return min;
        }

        static DuckTargetView[] LiveDucks(DuckTargetView[] ducks)
        {
            int count = 0;
            for (int i = 0; i < ducks.Length; i++)
            {
                if (!ducks[i].IsCaught)
                    count++;
            }

            var live = new DuckTargetView[count];
            int n = 0;
            for (int i = 0; i < ducks.Length; i++)
            {
                if (!ducks[i].IsCaught)
                    live[n++] = ducks[i];
            }

            return live;
        }

        static Vector3[] LocalPlanar(DuckTargetView[] ducks)
        {
            var positions = new Vector3[ducks.Length];
            for (int i = 0; i < ducks.Length; i++)
                positions[i] = ducks[i].transform.localPosition;
            return positions;
        }

        static void AssertRemainingDidNotJump(DuckTargetView[] ducks, Vector3[] before, int caughtIndex)
        {
            for (int i = 0; i < ducks.Length; i++)
            {
                if (i == caughtIndex || ducks[i].IsCaught)
                    continue;

                Vector3 now = ducks[i].transform.localPosition;
                float dx = now.x - before[i].x;
                float dz = now.z - before[i].z;
                float jump = Mathf.Sqrt(dx * dx + dz * dz);
                Assert.Less(jump, 0.12f, "Catching a duck jerked duck " + i);
            }
        }
    }
}
