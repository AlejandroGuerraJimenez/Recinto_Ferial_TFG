namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Why the photorealistic city is not ready. A single missing tile is not one of these.
    /// </summary>
    public enum CityFault
    {
        None = 0,
        NoNetwork = 1,
        TilesetFailed = 2,
        Slow = 3,
    }

    /// <summary>
    /// City readiness after the attraction scene is already loaded.
    /// Finishing LoadScene is not one of these states and is not proof the city is visible.
    /// </summary>
    public enum CityPhase
    {
        Idle = 0,
        WaitingForMesh = 1,
        Available = 2,
        Failed = 3,
    }

    /// <summary>
    /// A city tile is usable only when it has a real mesh, not merely a renderer in view.
    /// </summary>
    public static class CityMeshRules
    {
        public const int MinimumVertices = 3;
        public const float MinimumBoundsMeters = 0.01f;

        public static bool IsUsable(int vertexCount, float boundsSizeX, float boundsSizeY, float boundsSizeZ)
        {
            if (vertexCount < MinimumVertices)
                return false;

            return boundsSizeX >= MinimumBoundsMeters
                || boundsSizeY >= MinimumBoundsMeters
                || boundsSizeZ >= MinimumBoundsMeters;
        }
    }

    /// <summary>
    /// A full cabin lap records London only after a usable city mesh was available.
    /// Boarding and the lap itself stay independent of landmark labels.
    /// </summary>
    public static class LondonRideVisit
    {
        public static bool ShouldRecord(bool circuitComplete, bool cityAvailable)
        {
            return circuitComplete && cityAvailable;
        }
    }

    /// <summary>
    /// What the player can do while the city is late or missing. The ride has no plain court.
    /// </summary>
    public static class CityRecovery
    {
        public const float SlowAfterSeconds = 12f;

        public static CityFault Classify(
            bool networkUp,
            bool tilesetFailed,
            bool ready,
            float elapsedSeconds)
        {
            if (!networkUp)
                return CityFault.NoNetwork;

            if (tilesetFailed)
                return CityFault.TilesetFailed;

            if (ready)
                return CityFault.None;

            if (elapsedSeconds >= SlowAfterSeconds)
                return CityFault.Slow;

            return CityFault.None;
        }

        public static bool OffersPlainCourt(bool ride) => !ride;

        public static string Message(CityFault fault)
        {
            switch (fault)
            {
                case CityFault.NoNetwork:
                    return "Sin red. La ciudad no puede descargarse.";
                case CityFault.TilesetFailed:
                    return "La ciudad no se ha podido cargar.";
                case CityFault.Slow:
                    return "La ciudad tarda en aparecer.";
                default:
                    return "";
            }
        }
    }

    /// <summary>
    /// One city request at a time. Leaving bumps the generation so a late callback is ignored.
    /// </summary>
    public sealed class CityRequestGate
    {
        int _generation;
        bool _busy;

        public int Generation => _generation;

        public bool Busy => _busy;

        public bool TryBegin()
        {
            if (_busy)
                return false;

            _busy = true;
            _generation++;
            return true;
        }

        public void Finish(int generation)
        {
            if (generation != _generation)
                return;

            _busy = false;
        }

        public bool IsCurrent(int generation) => generation == _generation && generation != 0;

        public void Cancel()
        {
            _generation++;
            _busy = false;
        }
    }

    /// <summary>
    /// What the loader has actually seen. A height miss is recorded and then ignored:
    /// it does not make the city ready and it does not turn into a tileset failure.
    /// </summary>
    public sealed class CityLoadSignals
    {
        public bool MeshVisible { get; private set; }

        public bool TilesetFailed { get; private set; }

        public int HeightMisses { get; private set; }

        public void Reset()
        {
            MeshVisible = false;
            TilesetFailed = false;
            HeightMisses = 0;
        }

        public void NoteMesh()
        {
            if (TilesetFailed)
                return;

            MeshVisible = true;
        }

        public void NoteTilesetFailed()
        {
            TilesetFailed = true;
            MeshVisible = false;
        }

        public void NoteHeightMiss() => HeightMisses++;

        public CityFault Fault(bool networkUp, float elapsedSeconds)
        {
            return CityRecovery.Classify(networkUp, TilesetFailed, MeshVisible, elapsedSeconds);
        }

        public CityPhase Phase(bool networkUp, float elapsedSeconds)
        {
            if (MeshVisible && !TilesetFailed)
                return CityPhase.Available;

            CityFault fault = Fault(networkUp, elapsedSeconds);
            if (fault == CityFault.NoNetwork || fault == CityFault.TilesetFailed)
                return CityPhase.Failed;

            return CityPhase.WaitingForMesh;
        }
    }
}
