using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.DuckFishing;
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
        readonly BoothMatchSession _session = new BoothMatchSession();
        StartButtonView _startButton;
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
            AssignDuckSlots();
            MatchProgressWatch.Attach(this, AttractionId.DuckFishing, () => _viewModel.Phase, () => _viewModel.Score);
        }

        void Awake() => _controls = new AttractionMatchControls(RestartMatch, headsetTriggers: true);

        void Update()
        {
            if (_controls == null || ExitPrompt.BlocksPlay)
                return;

            _controls.Tick();
            Preview();
            if (_viewModel != null && _viewModel.IsPlaying)
                _viewModel.Tick(Time.deltaTime);

            Cruise();
            UpdateHookAvailability();
            if (_controls.Input.PlayPressed && !QuestUiAim.PointsAtSign(24f)
                && !ActivePhotorealisticCity.RecoveryOpen)
                rod?.Hook?.TryStartDip();
        }

        void LateUpdate()
        {
            if (_controls == null || ExitPrompt.BlocksPlay)
                return;

            SeparatePond();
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

        void OnDuckCaught(DuckTargetView duck)
        {
            if (!PlayAreaGuard.AllowsScore())
                return;

            ApplyAndRefresh(_viewModel.TryRegisterCatch);
        }

        void OnDuckSettled(DuckTargetView duck) => pen?.Place(duck);

        void ApplyAndRefresh(System.Func<bool> action)
        {
            if (_viewModel == null)
                return;

            if (action())
            {
                FairFeedback.Play(FairCue.Catch, 0.18f);
                UpdateHookAvailability();
            }
        }

        void UpdateHookAvailability()
        {
            if (rod?.Hook == null || _viewModel == null)
                return;

            rod.Hook.SetEnabled(_viewModel.CanFish && PlayAreaGuard.AllowsScore());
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
            rod?.Hook?.ResetCast();
            pen?.Clear();
            RebuildDucks();
            _viewModel.Restart();
            Subscribe();
            UpdateHookAvailability();
            Cruise();
        }

        void RebuildDucks()
        {
            if (CanRearm(ducks, _viewModel.DuckCount))
            {
                for (var i = 0; i < ducks.Length; i++)
                {
                    ducks[i].AssignSlot(i, ducks.Length);
                    ducks[i].Rearm();
                }

                return;
            }

            if (_duckRoot != null)
                Destroy(_duckRoot.gameObject);

            Transform pondRoot = pond != null ? pond : transform;
            ducks = _duckFactory.CreateRing(pondRoot, _viewModel.DuckCount);
            CaptureTargetRoot();
            AssignDuckSlots();
        }

        void AssignDuckSlots()
        {
            if (ducks == null)
                return;

            for (var i = 0; i < ducks.Length; i++)
            {
                if (ducks[i] != null)
                    ducks[i].AssignSlot(i, ducks.Length);
            }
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
            _session.PrepareRound(_viewModel.LoadProfile);
        }

        void Preview()
        {
            if (_viewModel == null)
                return;

            _session.TryPreview(_viewModel.Phase, _viewModel.LoadProfile);
        }

        void Cruise()
        {
            if (ducks == null || _viewModel == null)
                return;

            bool moving = _viewModel.IsPlaying;
            DuckMotionProfile profile = _viewModel.Motion;
            for (int i = 0; i < ducks.Length; i++)
            {
                if (ducks[i] != null)
                    ducks[i].SetCruise(moving, profile);
            }
        }

        /// <summary>
        /// Eases remaining ducks apart if a pair closes in. Caught ducks stay on the hook.
        /// </summary>
        void SeparatePond()
        {
            if (ducks == null || _viewModel == null || !_viewModel.IsPlaying)
                return;

            int count = ducks.Length;
            var caught = new bool[count];
            var x = new float[count];
            var z = new float[count];
            var radius = new float[count];
            var angle = new float[count];
            int live = 0;
            for (int i = 0; i < count; i++)
            {
                DuckTargetView duck = ducks[i];
                if (duck == null || duck.IsCaught)
                {
                    caught[i] = true;
                    continue;
                }

                Vector3 local = duck.transform.localPosition;
                x[i] = local.x;
                z[i] = local.z;
                radius[i] = Mathf.Sqrt(local.x * local.x + local.z * local.z);
                angle[i] = Mathf.Atan2(local.z, local.x);
                live++;
            }

            if (live < 2)
                return;

            DuckOrbit.Separate(count, caught, x, z, radius, angle);
            for (int i = 0; i < count; i++)
            {
                if (ducks[i] != null && !ducks[i].IsCaught)
                    ducks[i].ApplyPlanarCorrection(x[i], z[i]);
            }
        }

        void CaptureTargetRoot()
        {
            if (ducks == null || ducks.Length == 0 || ducks[0] == null)
                return;

            _duckRoot = ducks[0].transform.parent;
        }
    }
}
