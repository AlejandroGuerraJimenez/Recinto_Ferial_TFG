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
    }
}
