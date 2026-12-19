using System;
using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions;
using Fairground.Tests.PlayMode.Support;
using Fairground.View;
using Fairground.View.Attractions;
using Fairground.View.Attractions.BalloonThrow;
using Fairground.View.Attractions.BasketballHoop;
using Fairground.View.Attractions.DuckFishing;
using Fairground.View.Attractions.PunchingBall;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions;
using Fairground.ViewModel.Attractions.BalloonThrow;
using Fairground.ViewModel.Attractions.BasketballHoop;
using Fairground.ViewModel.Attractions.DuckFishing;
using Fairground.ViewModel.Attractions.PunchingBall;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    /// <summary>
    /// Easy win, then the banner button, then a hard round that ignores the panel.
    /// </summary>
    public sealed class DifficultyRoundPlayModeTests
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
        public IEnumerator BalloonThrow_PlayHardButton_LocksTheRound_ThenReturnsToEasy()
        {
            BalloonThrowAttractionHost host = null;
            yield return Open<BalloonThrowAttractionHost>(AttractionCatalog.BalloonThrow.SceneName, AttractionId.BalloonThrow, h => host = h);
            BalloonThrowViewModel vm = host.ViewModel;

            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.AreEqual(0, vm.Score);

            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(BalloonThrowBalance.StartingThrows, vm.ConfiguredThrows);
            Assert.IsFalse(vm.TargetsMove);
            for (int i = 0; i < BalloonThrowBalance.BalloonCount; i++)
                Assert.IsTrue(vm.TryRegisterPop());

            yield return OfferHard();
            yield return Playing(() => vm.IsPlaying);
            yield return PanelShows(AttractionId.BalloonThrow, AttractionDifficulty.Hard, "Sin jugar");
            Assert.AreEqual(BalloonThrowBalance.HardThrows, vm.ConfiguredThrows);
            Assert.IsTrue(vm.TargetsMove);

            yield return PanelRefusesToFlip(AttractionId.BalloonThrow, AttractionDifficulty.Hard);
            Assert.IsTrue(vm.TargetsMove);
            Assert.IsTrue(vm.TryRegisterPop());
            host.RestartMatch();
            yield return null;
            Assert.AreEqual(0, vm.Score);
            Assert.IsFalse(Record(AttractionId.BalloonThrow, AttractionDifficulty.Hard));

            Assert.IsTrue(vm.TryRegisterPop());
            while (vm.IsPlaying && vm.TryRegisterThrow())
                vm.TryResolveThrow();

            yield return Finished(() => vm.IsPlaying, () => vm.Phase);
            Assert.AreEqual(BalloonThrowBalance.PointsPerBalloon, Read(AttractionId.BalloonThrow, AttractionDifficulty.Hard));
            Assert.AreEqual(BalloonThrowBalance.FairReference, Read(AttractionId.BalloonThrow, AttractionDifficulty.Easy));

            yield return BackToEasy();
            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(BalloonThrowBalance.StartingThrows, vm.ConfiguredThrows);
            Assert.IsFalse(vm.TargetsMove);
        }

        [UnityTest]
        public IEnumerator DuckFishing_PlayHardButton_LocksTheRound_ThenReturnsToEasy()
        {
            DuckFishingAttractionHost host = null;
            yield return Open<DuckFishingAttractionHost>(AttractionCatalog.DuckFishing.SceneName, AttractionId.DuckFishing, h => host = h);
            DuckFishingViewModel vm = host.ViewModel;

            int before = vm.SecondsLeft;
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.AreEqual(before, vm.SecondsLeft);

            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(1f, vm.SpeedScale);
            for (int i = 0; i < DuckFishingBalance.DuckCount; i++)
                Assert.IsTrue(vm.TryRegisterCatch());

            yield return OfferHard();
            yield return Playing(() => vm.IsPlaying);
            yield return PanelShows(AttractionId.DuckFishing, AttractionDifficulty.Hard, "Sin jugar");
            Assert.AreEqual(1.5f, vm.SpeedScale);
            Assert.LessOrEqual(vm.SecondsLeft, DuckFishingBalance.HardRoundSeconds);

            yield return PanelRefusesToFlip(AttractionId.DuckFishing, AttractionDifficulty.Hard);
            Assert.AreEqual(1.5f, vm.SpeedScale);
            Assert.IsTrue(vm.TryRegisterCatch());
            host.RestartMatch();
            yield return null;
            Assert.AreEqual(0, vm.Score);
            Assert.IsFalse(Record(AttractionId.DuckFishing, AttractionDifficulty.Hard));

            for (int i = 0; i < 4; i++)
                Assert.IsTrue(vm.TryRegisterCatch());
            vm.Tick(DuckFishingBalance.HardRoundSeconds);
            yield return Finished(() => vm.IsPlaying, () => vm.Phase);
            Assert.AreEqual(4, Read(AttractionId.DuckFishing, AttractionDifficulty.Hard));
            Assert.AreEqual(DuckFishingBalance.DuckCount, Read(AttractionId.DuckFishing, AttractionDifficulty.Easy));

            yield return BackToEasy();
            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(1f, vm.SpeedScale);
            Assert.Greater(vm.SecondsLeft, DuckFishingBalance.HardRoundSeconds);
        }

        [UnityTest]
        public IEnumerator PunchingBall_PlayHardButton_LocksTheRound_ThenReturnsToEasy()
        {
            PunchingBallAttractionHost host = null;
            yield return Open<PunchingBallAttractionHost>(AttractionCatalog.PunchingBall.SceneName, AttractionId.PunchingBall, h => host = h);
            PunchingBallViewModel vm = host.ViewModel;

            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.AreEqual(PunchingBallBalance.StartingPunches, vm.PunchesRemaining);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.IsFalse(vm.CanPunch);

            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.IsPlaying && vm.CanPunch,
                5f,
                "The arm did not open the easy round.");
            Assert.AreEqual(PunchingBallBalance.WinScoreThreshold, vm.WinScoreThreshold);
            // The pad also notifies the host to retract the arm after a win.
            var pad = AttractionSceneTestHelper.Require<PunchPadView>();
            Assert.IsTrue(pad.TryApplyImpact(PunchingBallBalance.MaxImpactSpeed));

            yield return OfferHard();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.IsPlaying && vm.CanPunch,
                5f,
                "The arm did not open the hard round.");
            yield return PanelShows(AttractionId.PunchingBall, AttractionDifficulty.Hard, "Sin jugar");
            Assert.AreEqual(PunchingBallBalance.HardWinScoreThreshold, vm.WinScoreThreshold);
            Assert.AreEqual(PunchingBallBalance.HardStartingPunches, vm.PunchesRemaining);

            yield return PanelRefusesToFlip(AttractionId.PunchingBall, AttractionDifficulty.Hard);
            Assert.AreEqual(PunchingBallBalance.HardWinScoreThreshold, vm.WinScoreThreshold);
            const float weak = 1.5f; // Above the pad threshold, well below a winning hit.
            yield return AttractionSceneTestHelper.WaitUntil(() => pad.CanAcceptPunch, 3f, "Hard pad did not arm.");
            Assert.IsTrue(pad.TryApplyImpact(weak));
            host.RestartMatch();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.IsPlaying && vm.CanPunch,
                5f,
                "Restart did not leave a punch available.");
            Assert.AreEqual(0, vm.BestScore);
            Assert.IsFalse(Record(AttractionId.PunchingBall, AttractionDifficulty.Hard));

            int punches = vm.PunchesRemaining;
            for (int i = 0; i < punches; i++)
            {
                yield return AttractionSceneTestHelper.WaitUntil(() => pad.CanAcceptPunch, 3f, "Restarted pad did not arm.");
                Assert.IsTrue(pad.TryApplyImpact(weak));
            }

            yield return Finished(() => vm.IsPlaying, () => vm.Phase);
            Assert.Greater(Read(AttractionId.PunchingBall, AttractionDifficulty.Hard), 0);
            Assert.Less(Read(AttractionId.PunchingBall, AttractionDifficulty.Hard), PunchingBallBalance.HardWinScoreThreshold);
            Assert.AreEqual(PunchingBallBalance.MaxScore, Read(AttractionId.PunchingBall, AttractionDifficulty.Easy));

            yield return BackToEasy();
            host.PressStart();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => vm.IsPlaying && vm.CanPunch,
                5f,
                "The easy round did not open again.");
            Assert.AreEqual(PunchingBallBalance.WinScoreThreshold, vm.WinScoreThreshold);
            Assert.AreEqual(PunchingBallBalance.StartingPunches, vm.PunchesRemaining);
        }

        [UnityTest]
        public IEnumerator BasketballHoop_PlayHardButton_LocksTheRound_ThenReturnsToEasy()
        {
            BasketballHoopAttractionHost host = null;
            yield return Open<BasketballHoopAttractionHost>(AttractionCatalog.BasketballHoop.SceneName, AttractionId.BasketballHoop, h => host = h);
            BasketballHoopViewModel vm = host.ViewModel;

            int before = vm.SecondsLeft;
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(MatchPhase.NotStarted, vm.Phase);
            Assert.AreEqual(before, vm.SecondsLeft);

            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(BasketballHoopBalance.EasyBasketsToWin, vm.BasketsToWin);
            for (int i = 0; i < BasketballHoopBalance.EasyBasketsToWin; i++)
                Assert.IsTrue(vm.TryRegisterBasket());
            vm.Tick(BasketballHoopBalance.RoundSeconds);

            yield return OfferHard();
            yield return Playing(() => vm.IsPlaying);
            yield return PanelShows(AttractionId.BasketballHoop, AttractionDifficulty.Hard, "Sin jugar");
            Assert.AreEqual(BasketballHoopBalance.HardBasketsToWin, vm.BasketsToWin);

            yield return PanelRefusesToFlip(AttractionId.BasketballHoop, AttractionDifficulty.Hard);
            Assert.AreEqual(BasketballHoopBalance.HardBasketsToWin, vm.BasketsToWin);
            Assert.IsTrue(vm.TryRegisterBasket());
            host.RestartMatch();
            yield return null;
            Assert.AreEqual(0, vm.Score);
            Assert.IsFalse(Record(AttractionId.BasketballHoop, AttractionDifficulty.Hard));

            Assert.IsTrue(vm.TryRegisterBasket());
            vm.Tick(BasketballHoopBalance.RoundSeconds);
            yield return Finished(() => vm.IsPlaying, () => vm.Phase);
            Assert.AreEqual(BasketballHoopBalance.PointsPerBasket, Read(AttractionId.BasketballHoop, AttractionDifficulty.Hard));
            Assert.AreEqual(
                BasketballHoopBalance.EasyBasketsToWin * BasketballHoopBalance.PointsPerBasket,
                Read(AttractionId.BasketballHoop, AttractionDifficulty.Easy));

            yield return BackToEasy();
            host.PressStart();
            yield return Playing(() => vm.IsPlaying);
            Assert.AreEqual(BasketballHoopBalance.EasyBasketsToWin, vm.BasketsToWin);
        }

        static IEnumerator Open<THost>(string scene, AttractionId id, Action<THost> take)
            where THost : UnityEngine.Object
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(scene);
            var visit = new FairgroundVisitState();
            visit.Remember(Floor(), id, AttractionDifficulty.Easy);
            FairgroundVisit.Deliver(visit);
            THost host = AttractionSceneTestHelper.Require<THost>();
            take(host);
            yield return null;
        }

        static IEnumerator Playing(Func<bool> isPlaying)
        {
            yield return AttractionSceneTestHelper.WaitUntil(isPlaying, 3f, "The round did not start.");
        }

        static IEnumerator Finished(Func<bool> isPlaying, Func<MatchPhase> phase)
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () => !isPlaying() && (phase() == MatchPhase.Won || phase() == MatchPhase.Lost),
                3f,
                "The round did not finish.");
            yield return null;
        }

        static IEnumerator OfferHard()
        {
            yield return AttractionSceneTestHelper.WaitUntil(
                () =>
                {
                    GameObject button = GameObject.Find("Jugar en difícil");
                    return button != null && button.activeInHierarchy;
                },
                3f,
                "The result card did not offer hard mode.");

            yield return GazeInput.LookAndPress(GameObject.Find("Jugar en difícil").transform);
        }

        static IEnumerator PanelShows(AttractionId id, AttractionDifficulty mode, string record)
        {
            string rule = AttractionBrief.Rule(id, mode);
            string title = mode == AttractionDifficulty.Hard ? "Difícil" : "Fácil";
            yield return AttractionSceneTestHelper.WaitUntil(
                () =>
                {
                    TextMeshPro label = PanelLabel();
                    return label != null
                           && label.text.Contains(title)
                           && label.text.Contains(rule)
                           && label.text.Contains(record)
                           && label.text.Contains("En juego");
                },
                3f,
                "The panel did not show the locked mode.");
        }

        static IEnumerator PanelRefusesToFlip(AttractionId id, AttractionDifficulty locked)
        {
            HudSignPanel sign = AttractionSceneTestHelper.Require<AttractionDifficultyPanel>().GetComponentInChildren<HudSignPanel>();
            Assert.IsNotNull(sign, "The difficulty sign is missing.");
            yield return GazeInput.LookAndPress(sign.transform);
            TextMeshPro label = PanelLabel();
            Assert.IsNotNull(label);
            Assert.IsTrue(label.text.Contains(locked == AttractionDifficulty.Hard ? "Difícil" : "Fácil"));
            Assert.IsTrue(label.text.Contains("En juego"));
            Assert.IsTrue(label.text.Contains(AttractionBrief.Rule(id, locked)));
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            Assert.AreEqual(locked, visit.LockedDifficulty);
        }

        static IEnumerator BackToEasy()
        {
            yield return null;
            HudSignPanel sign = AttractionSceneTestHelper.Require<AttractionDifficultyPanel>().GetComponentInChildren<HudSignPanel>();
            Assert.IsNotNull(sign, "The difficulty sign is missing.");
            yield return GazeInput.LookAndPress(sign.transform);
            yield return AttractionSceneTestHelper.WaitUntil(
                () =>
                {
                    TextMeshPro label = PanelLabel();
                    return label != null && label.text.Contains("Fácil") && !label.text.Contains("En juego");
                },
                3f,
                "The panel did not return to easy.");
        }

        static TextMeshPro PanelLabel()
        {
            AttractionDifficultyPanel panel = UnityEngine.Object.FindAnyObjectByType<AttractionDifficultyPanel>();
            return panel != null ? panel.GetComponentInChildren<TextMeshPro>() : null;
        }

        static bool Record(AttractionId id, AttractionDifficulty mode)
        {
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            return visit != null && visit.Progress.TryGetRecord(id, mode, out _);
        }

        static int Read(AttractionId id, AttractionDifficulty mode)
        {
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            Assert.IsTrue(visit.Progress.TryGetRecord(id, mode, out int score));
            return score;
        }

        static DetectedPlane Floor()
        {
            return new DetectedPlane(
                "floor",
                PlanePose.Identity,
                System.Array.Empty<PlanePoint>(),
                PlaneSemanticClassification.Floor,
                PlaneAlignmentKind.HorizontalUp);
        }
    }
}
