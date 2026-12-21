using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.View.Attractions.BalloonThrow.Factories;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.BalloonThrow;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Hosts the dart match: targets, mines, the shared throw session, the HUD and the START cap.
    /// The machine waits for START: the darts stay inside it, behind their hatches, until a round begins.
    /// START starts a round (and a new one once the last is over); it is ignored while one is on.
    /// </summary>
    public sealed class BalloonThrowAttractionHost : MonoBehaviour
    {
        [SerializeField] BalloonTargetView[] balloons;
        [SerializeField] BombTargetView[] bombs;
        IBallSource ballSpawner;
        [SerializeField] BoothHudView hud;
        [SerializeField] BalloonThrowMachineView machine;

        BalloonThrowViewModel _viewModel;
        ThrownMatchSession _match;
        readonly BalloonTargetFactory _balloonFactory = new BalloonTargetFactory();
        Transform _balloonRoot;
        FairgroundVisitState _visit;
        readonly BoothMatchSession _session = new BoothMatchSession();
        StartButtonView _startButton;

        public AttractionId AttractionId => AttractionId.BalloonThrow;
        public BalloonThrowViewModel ViewModel => _viewModel;
        public AttractionInput Input => _match != null ? _match.Input : null;

        /// <summary>The START cap, for the desktop shortcut. Null when the machine has none.</summary>
        public StartButtonView StartButton => _startButton;

        public void Configure(
            BalloonTargetView[] balloonTargets,
            BombTargetView[] bombTargets,
            IBallSource spawner,
            BoothHudView hudView,
            BalloonThrowMachineView machineView,
            BalloonThrowViewModel viewModel)
        {
            balloons = BoothWiring.RequireAny(balloonTargets, "Balloon throw", "balloons");
            bombs = BoothWiring.RequireAny(bombTargets, "Balloon throw", "bombs");
            ballSpawner = BoothWiring.Require(spawner, "Balloon throw", "a ball spawner");
            hud = BoothWiring.Require(hudView, "Balloon throw", "a HUD");
            machine = BoothWiring.Require(machineView, "Balloon throw", "a machine");
            _viewModel = BoothWiring.Require(viewModel, "Balloon throw", "a match");
            _startButton = machine.StartButton;
            if (_startButton != null)
                _startButton.Pressed += OnStartPressed;

            OpenMatch();
            _session.Bind(this, AttractionId.BalloonThrow, () => _viewModel.Phase, () => _viewModel.Score, PressStart, Leave, PlayHard);
        }

        public void Receive(FairgroundVisitState visit) => _visit = visit;

        void Awake()
        {
            _match = new ThrownMatchSession(RestartMatch);
            _match.Bind();
        }

        void Update()
        {
            // After a script reload in Play mode this object survives but its session is gone. Stop the game and press Play again.
            if (_match == null)
                return;

            _match.Tick();
            Preview();
            if (machine != null && _viewModel != null)
                machine.SetRunning(_viewModel.IsPlaying);
            ApplyMotion();
        }

        void OnDestroy()
        {
            UnsubscribeBalloons();
            UnsubscribeBombs();
            if (_startButton != null)
                _startButton.Pressed -= OnStartPressed;

            _match?.Dispose();
        }

        void OpenMatch()
        {
            CaptureTargetRoot();
            SubscribeBalloons();
            SubscribeBombs();

            // Waiting for START: no round is on, the hatches are shut and no dart is out.
            _match.Open(
                _viewModel,
                ballSpawner,
                hud,
                () => BalloonThrowHud.Lines(_viewModel),
                _viewModel.TryRegisterThrow,
                _viewModel.TryResolveThrow,
                () => _viewModel.CanThrow,
                startNow: false);
        }

        void SubscribeBalloons()
        {
            if (balloons == null)
                return;

            foreach (var balloon in balloons)
                if (balloon != null)
                    balloon.Popped += OnBalloonPopped;
        }

        void UnsubscribeBalloons()
        {
            if (balloons == null)
                return;

            foreach (var balloon in balloons)
                if (balloon != null)
                    balloon.Popped -= OnBalloonPopped;
        }

        void OnBalloonPopped(BalloonTargetView balloon)
        {
            _match.ApplyAndRefresh(_viewModel.TryRegisterPop);
            machine.Flash();
        }

        void SubscribeBombs()
        {
            if (bombs == null)
                return;

            foreach (var bomb in bombs)
                if (bomb != null)
                    bomb.Exploded += OnBombExploded;
        }

        void UnsubscribeBombs()
        {
            if (bombs == null)
                return;

            foreach (var bomb in bombs)
                if (bomb != null)
                    bomb.Exploded -= OnBombExploded;
        }

        void OnBombExploded(BombTargetView bomb)
        {
            _match.ApplyAndRefresh(_viewModel.TryRegisterBomb);
            machine.Flash();
        }

        void OnStartPressed() => PressStart();

        /// <summary>START: a new round once this one is over. Ignored while a round is on.</summary>
        public void PressStart()
        {
            if (_viewModel == null || _viewModel.IsPlaying)
                return;

            RestartMatch();
        }

        void PrepareRound()
        {
            _session.PrepareRound(_viewModel.LoadProfile);
            if (ballSpawner is DartRackView rack)
                rack.Offer(_viewModel.ConfiguredThrows);
        }

        void Preview()
        {
            if (_viewModel == null)
                return;

            if (!_session.TryPreview(_viewModel.Phase, _viewModel.LoadProfile))
                return;

            if (ballSpawner is DartRackView rack)
                rack.Offer(_viewModel.ConfiguredThrows);
        }

        void ApplyMotion()
        {
            if (balloons == null || _viewModel == null)
                return;

            BalloonDrift[] drifts = BalloonMotionDrifts.For(balloons);
            bool move = _viewModel.IsPlaying && _viewModel.TargetsMove;
            for (int i = 0; i < drifts.Length; i++)
            {
                BalloonDrift drift = drifts[i];
                if (drift == null)
                    continue;

                drift.Configure(move, BalloonThrowBalance.HardDriftMeters, i);
            }
        }

        /// <summary>
        /// Caches the BalloonDrift row created with the current balloon array.
        /// Lives next to ApplyMotion so the host structure stays with architecture.
        /// </summary>
        static class BalloonMotionDrifts
        {
            static BalloonTargetView[] _balloons;
            static BalloonDrift[] _drifts;

            public static BalloonDrift[] For(BalloonTargetView[] balloons)
            {
                if (_drifts != null && _balloons == balloons && _drifts.Length == balloons.Length && StillAlive())
                    return _drifts;

                _balloons = balloons;
                _drifts = new BalloonDrift[balloons.Length];
                for (int i = 0; i < balloons.Length; i++)
                {
                    BalloonTargetView balloon = balloons[i];
                    if (balloon == null)
                        continue;

                    BalloonDrift drift = balloon.GetComponent<BalloonDrift>();
                    if (drift == null)
                        drift = balloon.gameObject.AddComponent<BalloonDrift>();
                    _drifts[i] = drift;
                }

                return _drifts;
            }

            static bool StillAlive()
            {
                for (int i = 0; i < _drifts.Length; i++)
                {
                    BalloonTargetView balloon = _balloons[i];
                    if (balloon == null)
                    {
                        if (_drifts[i] != null)
                            return false;
                        continue;
                    }

                    if (_drifts[i] == null)
                        return false;
                }

                return true;
            }
        }

        void PlayHard() => BoothMatchSession.PlayHard(PressStart);

        void Leave() => BoothMatchSession.Leave();

        public void RestartMatch()
        {
            if (_viewModel == null)
                return;

            if (!_viewModel.IsPlaying)
                PrepareRound();

            UnsubscribeBalloons();
            UnsubscribeBombs();
            _match.Restart(RebuildBalloons);
            RearmBombs();
            SubscribeBalloons();
            SubscribeBombs();
        }

        void RearmBombs()
        {
            if (bombs == null)
                return;

            for (int i = 0; i < bombs.Length; i++)
                if (bombs[i] != null)
                    bombs[i].Rearm();
        }

        void RebuildBalloons()
        {
            if (CanRearm(balloons, _viewModel.BalloonCount))
            {
                for (var i = 0; i < balloons.Length; i++)
                    balloons[i].Rearm();

                return;
            }

            if (_balloonRoot != null)
                Destroy(_balloonRoot.gameObject);

            balloons = _balloonFactory.CreateRow(_viewModel.BalloonCount);
            CaptureTargetRoot();
            AttractionPlacement.TryApply(_visit, _balloonRoot);
        }

        static bool CanRearm(BalloonTargetView[] targets, int count)
        {
            if (targets == null || targets.Length != count)
                return false;

            for (var i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null)
                    return false;
            }

            return true;
        }

        void CaptureTargetRoot()
        {
            if (balloons == null || balloons.Length == 0 || balloons[0] == null)
                return;

            _balloonRoot = balloons[0].transform.parent;
        }
    }
}
