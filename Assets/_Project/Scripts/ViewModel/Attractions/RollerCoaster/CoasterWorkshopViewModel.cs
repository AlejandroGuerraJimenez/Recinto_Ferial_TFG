using System;
using Fairground.Model.Attractions.RollerCoaster;

namespace Fairground.ViewModel.Attractions.RollerCoaster
{
    /// <summary>
    /// Workshop session: the track editor, local store, simulation and status notice.
    /// Placement, mesh and input stay on the view. Track rules stay on <see cref="TrackEditor"/>.
    /// </summary>
    public sealed class CoasterWorkshopViewModel
    {
        readonly TrackStore _store;

        public CoasterWorkshopViewModel(TrackStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Editor = new TrackEditor();
            _store.Load(Editor);
            Rate = 1f;
        }

        public TrackEditor Editor { get; }
        public TrackStore Store => _store;
        public CoasterRide Ride { get; set; }
        public bool Paused { get; set; }
        public float Rate { get; set; }
        public int Issue { get; set; }
        public string Notice { get; set; } = "";
        public string EditorError => Editor.Error;
        public string StoreError => _store.Error;

        public enum Replacement { Demo, Clear }
        public Replacement? Pending { get; private set; }
        double _requestedAt;

        public void CancelReplacement()
        {
            if (!Pending.HasValue) return;
            Pending = null;
            Notice = "";
        }

        public bool RequestReplacement(Replacement action, double now)
        {
            if (Editor.Points.Count == 0)
                return action == Replacement.Demo && Demo();
            if (Pending != action || now - _requestedAt >= 6)
            {
                Pending = action;
                _requestedAt = now;
                Notice = action == Replacement.Demo
                    ? "Repite Demo para sustituir la vía · B/Esc cancela"
                    : "Repite Limpiar para borrar la vía · B/Esc cancela";
                return false;
            }
            if (now - _requestedAt < 0.4) return false;
            CancelReplacement();
            return action == Replacement.Demo ? Demo() : Clear();
        }

        public bool ExpireReplacement(double now)
        {
            if (!Pending.HasValue || now - _requestedAt < 6) return false;
            CancelReplacement();
            return true;
        }

        public TrackGeometry Build() => Editor.Build();

        public bool Save() => _store.Save(Editor);

        /// <summary>
        /// Stops the ride and, when asked, writes the design. The empty-store message stays off the board.
        /// </summary>
        public TrackGeometry Commit(bool save)
        {
            Ride = null;
            Paused = false;
            Issue = 0;
            Notice = "";
            if (save)
                Save();
            if (_store.Error != "No hay un diseño guardado.")
                Notice = _store.Error;
            return Editor.Build();
        }

        public bool TryToggleSimulation()
        {
            if (!Editor.Build().Valid)
            {
                Notice = "Corrige el recorrido antes de simular";
                return false;
            }

            if (Ride == null || Ride.Finished)
            {
                Ride = new CoasterRide(Editor.Build());
                Paused = false;
            }
            else
                Paused = !Paused;

            return true;
        }

        public void StopSimulation()
        {
            Ride = null;
        }

        public void CycleRate()
        {
            Rate = Rate >= 2f ? 0.5f : Rate * 2f;
        }

        public bool ToggleClosed()
        {
            return Editor.Closed ? Editor.Reopen() : Editor.Close();
        }

        public void NextIssue()
        {
            Issue = (Issue + 1) % Math.Max(1, Editor.Build().Issues.Count);
        }

        public bool Undo() => Editor.Undo();

        public bool Redo() => Editor.Redo();

        public bool Demo() => Editor.Demo();

        public bool Clear() => Editor.Clear();
    }
}
