using Fairground.Core.Attractions;
using Fairground.Model;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.FerrisWheel;
using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// View facade: owns the ride ViewModel and pushes its angle into the rig.
    /// </summary>
    public sealed class FerrisWheelAttractionHost : MonoBehaviour
    {
        [SerializeField] FerrisWheelRigView rig;

        FerrisWheelViewModel _viewModel;
        AttractionInput _input;
        bool _rideNoted;

        public AttractionId AttractionId => AttractionId.FerrisWheel;
        public FerrisWheelViewModel ViewModel => _viewModel;
        public AttractionInput Input => _input;

        public void Configure(FerrisWheelRigView wheelRig, int cabins, FerrisWheelViewModel viewModel)
        {
            rig = wheelRig;
            _viewModel = viewModel;
            int built = rig != null ? rig.CabinCount : 0;
            if (built < 1)
                Debug.LogError("[FerrisWheel] The ride has no cabins.");
            else if (cabins != built)
                Debug.LogError(
                    "[FerrisWheel] Cabin count " + cabins + " does not match the wheel (" + built +
                    "). Cabins come from " + nameof(FerrisWheelSiteLayout) + ".");

            if (_viewModel == null)
                return;

            _viewModel.StartRide();
            rig?.ApplyAngle(_viewModel.AngleDegrees);
        }

        void Awake()
        {
            _input = new AttractionInput(restart: false, play: false);
            _input.Enable();
        }

        void Update()
        {
            if (_viewModel == null)
                return;

            _viewModel.Advance(Time.deltaTime, rig != null && rig.PassengerOnBoard);
            rig?.ApplyAngle(_viewModel.AngleDegrees);
            if (_rideNoted || !LondonRideVisit.ShouldRecord(_viewModel.CircuitComplete, CityAvailable()))
                return;

            _rideNoted = true;
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null)
                return;

            ProgressNotice notice = visit.Progress.RecordRide(AttractionId.FerrisWheel);
            FairgroundProgressStore.Save(visit.Progress);
            string sentence = ProgressNoticeText.From(notice);
            if (!string.IsNullOrEmpty(sentence))
                PlaneDetectionStatusView.Transition(sentence, 4f);
        }

        static bool CityAvailable()
        {
            ActivePhotorealisticCity city = ActivePhotorealisticCity.Current;
            return city != null && city.Available;
        }

        void OnDestroy()
        {
            _input?.Dispose();
            _input = null;
        }
    }
}
