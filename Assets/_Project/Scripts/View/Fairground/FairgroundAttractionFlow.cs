using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.View.Attractions;
using Fairground.ViewModel;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Keeps parcels on the confirmed flat surface. The wheel loads when aimed.
    /// The other attractions load once the user confirms Entrar. They start on easy.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    [AddComponentMenu("Fairground/Fairground Attraction Flow")]
    public sealed class FairgroundAttractionFlow : MonoBehaviour
    {
        [SerializeField] PlaneSelectionView planeSelection;

        readonly FairgroundParcelPads _parcels = new FairgroundParcelPads();
        DetectedPlane? _locked;
        FairgroundVisitState _visit;

        void OnEnable()
        {
            if (planeSelection == null)
                return;

            planeSelection.PlaneSelected += HandlePlaneSelected;
            planeSelection.LockedConfirm += HandleEnter;
            planeSelection.OnRestarted += HandleRestarted;
            EnsureVisit();
            FairgroundProgressStore.LoadInto(_visit.Progress);
            if (ActivePhotorealisticCity.Current != null)
                Debug.LogWarning("[Fairground] A city is still loaded on the map.");
            else
                Debug.Log("[Fairground] Map clear");
            RestoreParcelMenu();
        }

        void OnDisable()
        {
            if (planeSelection != null)
            {
                planeSelection.PlaneSelected -= HandlePlaneSelected;
                planeSelection.LockedConfirm -= HandleEnter;
                planeSelection.OnRestarted -= HandleRestarted;
            }

            _parcels.Hide();
        }

        void LateUpdate()
        {
            if (planeSelection == null)
                return;

            Ray? aim = null;
            if (planeSelection.TryGetAim(out var ray))
                aim = ray;

            bool began = _parcels.Show(planeSelection.Proposal, aim, _visit != null ? _visit.Progress : null);
            if (began && _visit != null)
                FairgroundProgressStore.Save(_visit.Progress);
        }

        void HandlePlaneSelected(DetectedPlane plane)
        {
            _locked = plane;
            _parcels.PinTo(planeSelection.LockedSurface != null ? planeSelection.LockedSurface : planeSelection.Proposal);
            EnsureVisit().Remember(plane);
            FairgroundVisit.Deliver(_visit);
        }

        void HandleEnter()
        {
            AttractionId aimed = AttractionId.None;
            bool confirmed = false;
            bool hit = TryAimedParcel(out aimed, out confirmed);
            if (!ParcelEntry.TryChoose(_locked.HasValue && hit, aimed, confirmed, out AttractionId chosen))
                return;

            if (AttractionExit.IsBusy)
                return;

            if (ActivePhotorealisticCity.Current != null)
            {
                ActivePhotorealisticCity.ReleaseCurrent();
                return;
            }

            var visit = EnsureVisit();
            AttractionDifficulty mode = chosen == AttractionId.FerrisWheel
                ? AttractionDifficulty.None
                : AttractionDifficulty.Easy;
            visit.Remember(_locked.Value, chosen, mode);
            FairgroundVisit.Deliver(visit);
            if (!AttractionExit.TryEnter(AttractionScenes.GetSceneName(chosen)))
                return;
        }

        void RestoreParcelMenu()
        {
            if (!FairgroundVisit.TryReceive(out var visit) || !visit.SelectedPlane.HasValue)
                return;

            _visit = visit;
            planeSelection.TryRestore(visit.SelectedPlane.Value);
        }

        void HandleRestarted()
        {
            _locked = null;
            _parcels.Release();
        }

        bool TryAimedParcel(out AttractionId attractionId, out bool confirmed)
        {
            attractionId = AttractionId.None;
            confirmed = false;
            return planeSelection != null
                && planeSelection.TryGetAim(out var ray)
                && _parcels.TryPick(ray, out attractionId, out confirmed);
        }

        FairgroundVisitState EnsureVisit()
        {
            if (_visit == null && !FairgroundVisit.TryReceive(out _visit))
                _visit = new FairgroundVisitState();

            return _visit;
        }
    }
}
