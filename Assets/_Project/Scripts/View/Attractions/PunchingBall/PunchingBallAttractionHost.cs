using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.PunchingBall;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// View Facade: owns ViewModel and observes punch pad events.
    /// </summary>
    public sealed class PunchingBallAttractionHost : MonoBehaviour
    {
        [SerializeField] PunchPadView punchPad;
        [SerializeField] PunchPowerMeterView powerMeter;
        [SerializeField] PunchScoreScreenView scoreScreen;
        [SerializeField] PunchStartButtonView startButton;
        [SerializeField] BoothHudView hud;

        const float RetractDelaySeconds = 1.2f;

        PunchingBallViewModel _viewModel;
        AttractionMatchControls _controls;
        PunchArmView _arm;
        bool _armed;
        AttractionDifficulty _shown = AttractionDifficulty.Easy;
        bool _primed;

        public AttractionId AttractionId => AttractionId.PunchingBall;
        public PunchingBallViewModel ViewModel => _viewModel;
        public AttractionInput Input => _controls != null ? _controls.Input : null;

        public void Configure(
            PunchPadView pad,
            PunchPowerMeterView meter,
            PunchScoreScreenView score,
            PunchStartButtonView start,
            BoothHudView hudView,
            PunchingBallViewModel viewModel)
        {
            punchPad = BoothWiring.Require(pad, "Punching ball", "a pad");
            powerMeter = meter;
            scoreScreen = score;
            startButton = BoothWiring.Require(start, "Punching ball", "a start button");
            hud = BoothWiring.Require(hudView, "Punching ball", "a HUD");
            _viewModel = BoothWiring.Require(viewModel, "Punching ball", "a match");
            startButton.Pressed += OnStartPressed;
            _arm = punchPad.GetComponentInParent<PunchArmView>();
            if (_arm != null)
                _arm.Extended += OnArmExtended;
            OpenMatch();
            MatchEndChoices.Retry = PressStart;
            MatchEndChoices.Leave = Leave;
            MatchEndChoices.PlayHard = PlayHard;
            MatchProgressWatch.Attach(this, AttractionId.PunchingBall, () => _viewModel.Phase, () => _viewModel.BestScore);
        }

        void Awake() => _controls = new AttractionMatchControls(RestartMatch);

        void Update()
        {
            _controls?.Tick();
            Preview();
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (startButton != null)
                startButton.Pressed -= OnStartPressed;
            if (_arm != null)
                _arm.Extended -= OnArmExtended;
            _controls?.Dispose();
            _controls = null;
        }

        void OpenMatch()
        {
            BoothHudBinding.Attach(hud, _viewModel, () => PunchingBallHud.Lines(_viewModel));
            Subscribe();
            _armed = false;
            powerMeter?.ResetMeter();
            scoreScreen?.Show(0);
            scoreScreen?.ShowBest(0);
            RefreshReadout();
            UpdatePadAvailability();
        }

        void Subscribe()
        {
            if (punchPad != null)
                punchPad.Punched += OnPunched;
        }

        void Unsubscribe()
        {
            if (punchPad != null)
                punchPad.Punched -= OnPunched;
        }

        void OnPunched(PunchPadView pad, float impactSpeed)
        {
            if (_viewModel == null)
                return;

            if (!_viewModel.TryRegisterPunch(impactSpeed))
                return;

            powerMeter?.SetPower(_viewModel.LastPunchPower, _viewModel.MaxScore);
            scoreScreen?.Show(_viewModel.LastPunchPower);
            scoreScreen?.ShowBest(_viewModel.BestScore);
            if (!_viewModel.IsPlaying)
                _armed = false;
            UpdatePadAvailability();
            if (!_armed)
                _arm?.Retract(RetractDelaySeconds);
        }

        void UpdatePadAvailability()
        {
            if (punchPad == null || _viewModel == null)
                return;

            // Punches only count once the arm is out in front.
            bool armReady = _arm == null || _arm.IsExtended;
            punchPad.SetAcceptingPunches(_armed && armReady && _viewModel.CanPunch);
            startButton?.SetArmed(_armed && _viewModel.IsPlaying);
        }

        public void PressStart()
        {
            if (_viewModel == null || _viewModel.IsPlaying || _viewModel.WaitingForArm)
                return;

            PrepareRound();
            punchPad?.ResetVisual();
            powerMeter?.ResetMeter();
            scoreScreen?.Show(0);
            scoreScreen?.ShowBest(0);
            RefreshReadout();
            _viewModel.BeginArmWait();
            _armed = true;
            if (_arm == null)
                _viewModel.ArmIsOut();
            else
                _arm.Deploy();

            UpdatePadAvailability();
        }

        void OnArmExtended()
        {
            if (_viewModel != null && _viewModel.WaitingForArm)
                _viewModel.ArmIsOut();

            UpdatePadAvailability();
        }

        void OnStartPressed() => PressStart();

        public void RestartMatch()
        {
            if (_viewModel == null)
                return;

            // An open round is dropped. It is not stored as a loss.
            // Restart opens a playable round, even when the previous arm was retracting.
            _armed = true;
            _arm?.Deploy();
            if (!_viewModel.IsPlaying && !_viewModel.WaitingForArm)
                PrepareRound();

            _viewModel.Restart();
            punchPad?.ResetVisual();
            powerMeter?.ResetMeter();
            scoreScreen?.Show(0);
            scoreScreen?.ShowBest(0);
            RefreshReadout();
            UpdatePadAvailability();
        }

        void PrepareRound()
        {
            AttractionDifficulty mode = RoundStart.Lock();
            _viewModel.LoadProfile(mode);
            _shown = mode;
            _primed = true;
            RefreshReadout();
        }

        void Preview()
        {
            if (_viewModel == null || _viewModel.Phase != MatchPhase.NotStarted || _viewModel.WaitingForArm)
                return;

            AttractionDifficulty mode = _shown;
            if (RoundStart.TryPreview(out AttractionDifficulty selected))
                mode = selected;

            if (_primed && mode == _shown)
                return;

            _viewModel.LoadProfile(mode);
            _shown = mode;
            _primed = true;
            RefreshReadout();
        }

        void RefreshReadout()
        {
            if (_viewModel == null)
                return;

            scoreScreen?.ShowTarget(_viewModel.WinScoreThreshold);
        }

        void PlayHard()
        {
            if (FairgroundVisit.TryReceive(out FairgroundVisitState visit) && visit != null)
                visit.SetDifficulty(AttractionDifficulty.Hard);

            PressStart();
        }

        void Leave()
        {
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            AttractionExit.ReturnToFairground(visit);
        }
    }
}
