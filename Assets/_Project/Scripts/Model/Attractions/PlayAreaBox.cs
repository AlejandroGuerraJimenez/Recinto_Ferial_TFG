namespace Fairground.Model.Attractions
{
    /// <summary>
    /// Axis-aligned volume in attraction-local metres. View converts world poses into this space.
    /// </summary>
    public readonly struct PlayAreaBox
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MinZ;
        public readonly float MaxX;
        public readonly float MaxY;
        public readonly float MaxZ;

        public PlayAreaBox(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            MinX = minX;
            MinY = minY;
            MinZ = minZ;
            MaxX = maxX;
            MaxY = maxY;
            MaxZ = maxZ;
        }

        public bool Contains(float x, float y, float z, float expand)
        {
            return x >= MinX - expand && x <= MaxX + expand
                && y >= MinY - expand && y <= MaxY + expand
                && z >= MinZ - expand && z <= MaxZ + expand;
        }
    }
}
