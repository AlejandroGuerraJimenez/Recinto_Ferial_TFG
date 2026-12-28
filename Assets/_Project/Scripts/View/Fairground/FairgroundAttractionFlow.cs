using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.View.Attractions;
using Fairground.ViewModel;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Keeps parcels on the surface the user confirmed. The wheel loads when aimed.
    /// The other attractions load once the user confirms Entrar. They start on easy.
    /// The roller-coaster workshop opens from the upright shelf beside the map.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    [AddComponentMenu("Fairground/Fairground Attraction Flow")]
    public sealed class FairgroundAttractionFlow : MonoBehaviour
    {
        [SerializeField] PlaneSelectionView planeSelection;

        readonly FairgroundParcelPads _parcels = new FairgroundParcelPads();
        readonly CoasterShelfEntrance _shelf = new CoasterShelfEntrance();
        DetectedPlane? _locked;
        FairgroundVisitState _visit;
        bool _transition;
        bool _workshopHeld;
        AudioSource _music;

        void OnEnable()
        {
            if (planeSelection == null)
            {
                Debug.LogWarning("[Fairground] FairgroundAttractionFlow is missing the serialized PlaneSelectionView.");
                return;
            }

            planeSelection.PlaneSelected += HandlePlaneSelected;
            planeSelection.LockedConfirm += HandleEnter;
            planeSelection.OnRestarted += HandleRestarted;
            EnsureVisit();
            FairgroundProgressStore.LoadInto(_visit.Progress);
            if (ActivePhotorealisticCity.Current != null)
                Debug.LogWarning("[Fairground] A city is still loaded on the map.");
            else
                Debug.Log("[Fairground] Map clear");
            _ = RestoreParcelMenu();
        }

        void OnDisable()
        {
            if (_music) _music.Stop();
            if (planeSelection != null)
            {
                planeSelection.PlaneSelected -= HandlePlaneSelected;
                planeSelection.LockedConfirm -= HandleEnter;
                planeSelection.OnRestarted -= HandleRestarted;
            }

            _parcels.Hide();
            _shelf.Hide();
        }

        void LateUpdate()
        {
            bool held = QuestSelect.PrimaryHeld(false);
            bool openWorkshop = _workshopHeld && !held;
            bool blocked = ExitPrompt.BlocksPlay || ProgressResetControl.BlocksMap || AttractionExit.IsBusy;
            _workshopHeld = held && _locked.HasValue && !blocked && !_transition;
            if (planeSelection == null || _transition || blocked)
                return;

            if (!_locked.HasValue)
            {
                _parcels.Hide();
                _shelf.Hide();
                return;
            }

            if (openWorkshop && _shelf.Visible)
            {
                _ = EnterWorkshop();
                return;
            }
            Ray? aim = null;
            if (planeSelection.TryGetAim(out var ray))
                aim = ray;

            bool began = _parcels.Show(planeSelection.LockedSurface, aim, _visit != null ? _visit.Progress : null);
            planeSelection.CoverLockedSurface();
            if (_parcels.TryBoardSize(out float width, out float depth))
                _shelf.Attach(_parcels.Root, width, depth);
            _shelf.Present(aim);
            if (began && _visit != null)
                FairgroundProgressStore.Save(_visit.Progress);
        }

        void HandlePlaneSelected(DetectedPlane plane)
        {
            if (!_music)
            {
                _music = gameObject.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.loop = true;
                _music.volume = 0.13f;
                _music.clip = Resources.Load<AudioClip>("FeriaAudio/Map");
            }
            if (_music.clip && !_music.isPlaying) _music.Play();
            _locked = plane;
            _parcels.PinTo(planeSelection.LockedSurface);
            planeSelection.CoverLockedSurface();
            EnsureVisit().Remember(plane);
            FairgroundVisit.Deliver(_visit);
        }

        void HandleEnter()
        {
            if (_transition) return;

            if (AttractionExit.IsBusy)
                return;

            if (ActivePhotorealisticCity.Current != null)
            {
                ActivePhotorealisticCity.ReleaseCurrent();
                PlaneDetectionStatusView.Transition("La ciudad anterior se ha cerrado. Vuelve a seleccionar la atracción.", 4f);
                return;
            }

            if (TryAimedShelf(out bool shelfConfirmed) && shelfConfirmed && _locked.HasValue)
            {
                _ = EnterWorkshop();
                return;
            }

            AttractionId aimed = AttractionId.None;
            bool confirmed = false;
            bool hit = TryAimedParcel(out aimed, out confirmed);
            if (!ParcelEntry.TryChoose(_locked.HasValue && hit, aimed, confirmed, out AttractionId chosen))
                return;

            var visit = EnsureVisit();
            AttractionDifficulty mode = chosen == AttractionId.FerrisWheel
                ? AttractionDifficulty.None
                : AttractionDifficulty.Easy;
            visit.Remember(_locked.Value, chosen, mode);
            FairgroundVisit.Deliver(visit);
            if (!AttractionExit.TryEnter(AttractionScenes.GetSceneName(chosen)))
                return;
        }

        async Awaitable EnterWorkshop()
        {
            _transition = true;
            PlaneDetectionStatusView.Transition("Preparando el taller…", 5f);
            var visit = EnsureVisit();
            visit.Remember(_locked.Value);
            FairgroundVisit.Deliver(visit);
            using var timeout = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            timeout.CancelAfter(5000);
            await WorkshopAnchor.Save(visit, timeout.Token);
            if (!this) return;
            if (!_locked.HasValue || !AttractionExit.TryEnter(AttractionScenes.RollerCoaster)) _transition = false;
        }

        async Awaitable RestoreParcelMenu()
        {
            if (!FairgroundVisit.TryReceive(out var visit) || !visit.SelectedPlane.HasValue)
                return;

            _visit = visit;
            if (visit.ReturningFromWorkshop && !WorkshopAnchor.Desktop)
            {
                visit.ReturningFromWorkshop = false;
                using var timeout = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
                timeout.CancelAfter(5000);
                var anchor = await WorkshopAnchor.Load(visit, timeout.Token);
                if (!this || _locked.HasValue) return;
                if (anchor && planeSelection.TryRestore(WorkshopAnchor.At(visit.SelectedPlane.Value,
                        WorkshopAnchor.Resolve(anchor, visit)))) return;
                WorkshopAnchor.Release(visit);
                planeSelection.TryRestore(visit.SelectedPlane.Value);
                return;
            }
            visit.ReturningFromWorkshop = false;
            planeSelection.TryRestore(visit.SelectedPlane.Value);
        }

        void HandleRestarted()
        {
            if (_music) _music.Stop();
            WorkshopAnchor.Release(_visit);
            _locked = null;
            _parcels.Release();
            _shelf.Hide();
        }

        bool TryAimedParcel(out AttractionId attractionId, out bool confirmed)
        {
            attractionId = AttractionId.None;
            confirmed = false;
            return planeSelection != null
                && planeSelection.TryGetAim(out var ray)
                && _parcels.TryPick(ray, out attractionId, out confirmed);
        }

        bool TryAimedShelf(out bool confirmed)
        {
            confirmed = false;
            return planeSelection != null
                && planeSelection.TryGetAim(out var ray)
                && _shelf.TryPick(ray, out _, out confirmed);
        }

        FairgroundVisitState EnsureVisit()
        {
            if (_visit == null && !FairgroundVisit.TryReceive(out _visit))
                _visit = new FairgroundVisitState();

            return _visit;
        }
    }
}
