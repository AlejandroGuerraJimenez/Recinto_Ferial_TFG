using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.View.Attractions.DuckFishing.Factories;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.DuckFishing;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// View Facade: owns ViewModel and observes hook/duck events.
    /// </summary>
    public sealed class DuckFishingAttractionHost : MonoBehaviour
    {
        [SerializeField] DuckTargetView[] ducks;
        [SerializeField] FishingRodView rod;
        [SerializeField] BoothHudView hud;
        [SerializeField] Transform pond;
        [SerializeField] DuckPen pen;

        DuckFishingViewModel _viewModel;
        AttractionMatchControls _controls;
        StartButtonView _startButton;
        AttractionDifficulty _shown = AttractionDifficulty.Easy;
        bool _primed;
        readonly DuckTargetFactory _duckFactory = new DuckTargetFactory();
        Transform _duckRoot;

        public AttractionId AttractionId => AttractionId.DuckFishing;
        public DuckFishingViewModel ViewModel => _viewModel;
        public AttractionInput Input => _controls != null ? _controls.Input : null;
        public StartButtonView StartButton => _startButton;

        public void Configure(
            DuckTargetView[] duckTargets,
            FishingRodView fishingRod,
            BoothHudView hudView,
            Transform pondRoot,
            DuckPen duckPen,
            DuckFishingViewModel viewModel)
        {
            ducks = BoothWiring.RequireAny(duckTargets, "Duck fishing", "ducks");
            rod = BoothWiring.Require(fishingRod, "Duck fishing", "a rod");
            hud = BoothWiring.Require(hudView, "Duck fishing", "a HUD");
            pond = BoothWiring.Require(pondRoot, "Duck fishing", "a pond");
            pen = BoothWiring.Require(duckPen, "Duck fishing", "a pen");
            _viewModel = BoothWiring.Require(viewModel, "Duck fishing", "a match");
            _startButton = EnsureStartButton();
            if (_startButton != null)
                _startButton.Pressed += OnStartPressed;

            OpenMatch();
            MatchEndChoices.Retry = PressStart;
            MatchEndChoices.Leave = Leave;
            MatchEndChoices.PlayHard = PlayHard;
            MatchProgressWatch.Attach(this, AttractionId.DuckFishing, () => _viewModel.Phase, () => _viewModel.Score);
        }

        void Awake() => _controls = new AttractionMatchControls(RestartMatch, headsetTriggers: true);

        void Update()
        {
            if (_controls == null)
                return;

            _controls.Tick();
            Preview();
            if (_viewModel != null && _viewModel.IsPlaying)
                _viewModel.Tick(Time.deltaTime);

            Cruise();
            UpdateHookAvailability();
            if (_controls.Input.PlayPressed)
                rod?.Hook?.TryStartDip();
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (_startButton != null)
                _startButton.Pressed -= OnStartPressed;

            _controls?.Dispose();
            _controls = null;
        }

        void OpenMatch()
        {
            CaptureTargetRoot();
            BoothHudBinding.Attach(hud, _viewModel, () => DuckFishingHud.Lines(_viewModel));
            Subscribe();
            UpdateHookAvailability();
        }

        StartButtonView EnsureStartButton()
        {
            DuckFishingMachineView machine = pond != null
                ? pond.GetComponentInParent<DuckFishingMachineView>()
                : null;
            if (machine != null && machine.StartButton != null)
                return machine.StartButton;

            if (machine == null)
                return null;

            return machine.EnsureStartButton();
        }

        void Subscribe()
        {
            if (rod?.Hook != null)
            {
                rod.Hook.DuckCaught += OnDuckCaught;
                rod.Hook.DuckSettled += OnDuckSettled;
            }
        }

        void Unsubscribe()
        {
            if (rod?.Hook == null)
                return;

            rod.Hook.DuckCaught -= OnDuckCaught;
            rod.Hook.DuckSettled -= OnDuckSettled;
        }

        void OnDuckCaught(DuckTargetView duck) => ApplyAndRefresh(_viewModel.TryRegisterCatch);

        void OnDuckSettled(DuckTargetView duck) => pen?.Place(duck);

        void ApplyAndRefresh(System.Func<bool> action)
        {
            if (_viewModel == null)
                return;

            if (action())
                UpdateHookAvailability();
        }

        void UpdateHookAvailability()
        {
            if (rod?.Hook == null || _viewModel == null)
                return;

            rod.Hook.SetEnabled(_viewModel.CanFish);
        }

        void OnStartPressed() => PressStart();

        public void PressStart()
        {
            if (_viewModel == null || _viewModel.IsPlaying)
                return;

            RestartMatch();
        }

        public void RestartMatch()
        {
            if (_viewModel == null)
                return;

            if (!_viewModel.IsPlaying)
                PrepareRound();

            Unsubscribe();
            _viewModel.Restart();
            pen?.Clear();
            RebuildDucks();
            Subscribe();
            UpdateHookAvailability();
        }

        void RebuildDucks()
        {
            if (CanRearm(ducks, _viewModel.DuckCount))
            {
                for (var i = 0; i < ducks.Length; i++)
                    ducks[i].Rearm();

                return;
            }

            if (_duckRoot != null)
                Destroy(_duckRoot.gameObject);

            Transform pondRoot = pond != null ? pond : transform;
            ducks = _duckFactory.CreateRing(pondRoot, _viewModel.DuckCount);
            CaptureTargetRoot();
        }

        static bool CanRearm(DuckTargetView[] targets, int count)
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

        void PrepareRound()
        {
            AttractionDifficulty mode = RoundStart.Lock();
            _viewModel.LoadProfile(mode);
            _shown = mode;
            _primed = true;
        }

        void Preview()
        {
            if (_viewModel == null || _viewModel.Phase != MatchPhase.NotStarted)
                return;

            AttractionDifficulty mode = _shown;
            if (RoundStart.TryPreview(out AttractionDifficulty selected))
                mode = selected;

            if (_primed && mode == _shown)
                return;

            _viewModel.LoadProfile(mode);
            _shown = mode;
            _primed = true;
        }

        void Cruise()
        {
            if (ducks == null || _viewModel == null)
                return;

            bool moving = _viewModel.IsPlaying;
            float speed = DuckFishingMachineLayout.PathSpeed * _viewModel.SpeedScale;
            for (int i = 0; i < ducks.Length; i++)
            {
                if (ducks[i] != null)
                    ducks[i].SetCruise(moving, speed);
            }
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

        void CaptureTargetRoot()
        {
            if (ducks == null || ducks.Length == 0 || ducks[0] == null)
                return;

            _duckRoot = ducks[0].transform.parent;
        }
    }
}
