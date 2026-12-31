using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.BasketballHoop;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Hosts the hoop match: the rim, the shared throw session, the HUD and the START cap.
    /// The machine waits with its mesh gate shut; START opens the gate and the round begins.
    /// </summary>
    public sealed class BasketballHoopAttractionHost : MonoBehaviour
    {
        [SerializeField] BasketDetectorView hoop;
        IBallSource ballSpawner;
        [SerializeField] BoothHudView hud;
        [SerializeField] BasketballMachineView machine;

        /// <summary>Flip with the detector diagnostic. Release Quest stays quiet.</summary>
        const bool DiagnoseShots = false;

        BasketballHoopViewModel _viewModel;
        ThrownMatchSession _match;
        readonly BoothMatchSession _session = new BoothMatchSession();
        StartButtonView _startButton;

        public AttractionId AttractionId => AttractionId.BasketballHoop;
        public BasketballHoopViewModel ViewModel => _viewModel;
        public AttractionInput Input => _match != null ? _match.Input : null;

        /// <summary>The START cap, for the desktop shortcut. Null when the machine has none.</summary>
        public StartButtonView StartButton => _startButton;

        public void Configure(
            BasketDetectorView hoopDetector,
            IBallSource spawner,
            BoothHudView hudView,
            BasketballMachineView machineView,
            BasketballHoopViewModel viewModel)
        {
            hoop = BoothWiring.Require(hoopDetector, "Basketball hoop", "a hoop");
            ballSpawner = BoothWiring.Require(spawner, "Basketball hoop", "a ball spawner");
            hud = BoothWiring.Require(hudView, "Basketball hoop", "a HUD");
            machine = BoothWiring.Require(machineView, "Basketball hoop", "a machine");
            _viewModel = BoothWiring.Require(viewModel, "Basketball hoop", "a match");
            _startButton = machine.StartButton;
            if (_startButton != null)
                _startButton.Pressed += OnStartPressed;

            if (ballSpawner is BallMagazineView magazine)
                hoop.Follow(magazine);

            OpenMatch();
            MatchProgressWatch.Attach(this, AttractionId.BasketballHoop, () => _viewModel.Phase, () => _viewModel.Score);
        }

        void Awake()
        {
            _match = new ThrownMatchSession(RestartMatch);
            _match.Bind();
        }

        void Update()
        {
            if (ExitPrompt.BlocksPlay)
                return;
            _match?.Tick();
            Preview();
            if (_viewModel == null || !_viewModel.IsPlaying)
                return;

            _viewModel.Tick(Time.deltaTime);
            if (!_viewModel.IsPlaying)
                EndRound();
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (_startButton != null)
                _startButton.Pressed -= OnStartPressed;

            _match?.Dispose();
        }

        void OpenMatch()
        {
            Subscribe();

            // Waiting for START: the clock is stopped, no ball is offered and the gate is shut.
            _match.Open(
                _viewModel,
                ballSpawner,
                hud,
                () => BasketballHoopHud.Lines(_viewModel),
                _viewModel.TryRegisterThrow,
                _viewModel.TryResolveThrow,
                () => _viewModel.CanThrow,
                startNow: false);
            machine.SetRunning(false, snap: true);
        }

        void Subscribe()
        {
            if (hoop != null)
                hoop.Scored += OnBasket;
        }

        void Unsubscribe()
        {
            if (hoop != null)
                hoop.Scored -= OnBasket;
        }

        void OnBasket(BasketballBallView ball)
        {
            bool playing = _viewModel != null && _viewModel.IsPlaying;
            bool legal = ball == null || PlayAreaGuard.AllowsReleasedAction(ball.ThrowFromValidPose);
            bool accepted = playing && legal && _match.ApplyAndRefresh(_viewModel.TryRegisterBasket);
            LogBasket(ball, accepted);
            if (accepted)
                FairFeedback.Play(FairCue.Basket, 0.2f);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        void LogBasket(BasketballBallView ball, bool accepted)
        {
            if (!DiagnoseShots)
                return;

            int shot = ball != null ? ball.ShotId : 0;
            string phase = _viewModel != null ? _viewModel.Phase.ToString() : "none";
            int score = _viewModel != null ? _viewModel.Score : -1;
            Debug.Log(
                BasketballHoopBoothLayout.LogTag
                + " shot=" + shot
                + " score-event=" + accepted
                + " round=" + phase
                + " score=" + score);
        }

        void OnStartPressed() => PressStart();

        /// <summary>
        /// START: opens the gate and starts the round. Ignored while a round is on;
        /// after the time is up it starts a new one.
        /// </summary>
        public void PressStart()
        {
            if (_viewModel == null || _viewModel.IsPlaying)
                return;

            BeginRound();
        }

        void BeginRound()
        {
            if (!_viewModel.IsPlaying)
                PrepareRound();

            _match.Restart(null);
            machine.SetRunning(true);
        }

        void PrepareRound()
        {
            _session.PrepareRound(_viewModel.LoadProfile);
        }

        void Preview()
        {
            if (_viewModel == null)
                return;

            _session.TryPreview(_viewModel.Phase, _viewModel.LoadProfile);
        }

        void EndRound()
        {
            ballSpawner?.SetSpawningEnabled(false);
            machine.SetRunning(false);
        }

        /// <summary>Restart key: a fresh round straight away, gate open.</summary>
        public void RestartMatch()
        {
            if (_viewModel == null)
                return;

            BeginRound();
        }
    }
}
