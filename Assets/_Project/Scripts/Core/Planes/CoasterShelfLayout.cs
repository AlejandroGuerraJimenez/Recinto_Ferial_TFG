namespace Fairground.Core.Planes
{
    /// <summary>
    /// Upright shelf on the +Z edge of the world map. Local +Z of the shelf faces the map centre.
    /// </summary>
    public static class CoasterShelfLayout
    {
        public const float Gap = 0.04f;
        public const float MinWidth = 0.28f;
        public const float MaxWidth = 0.72f;
        public const float WidthFraction = 0.38f;
        public const float HeightRatio = 0.85f;
        public const float DepthRatio = 0.28f;

        public static void Fit(float mapWidth, float mapDepth, out float width, out float height, out float depth)
        {
            float shorter = mapWidth < mapDepth ? mapWidth : mapDepth;
            width = shorter * WidthFraction;
            if (width < MinWidth)
                width = MinWidth;
            if (width > MaxWidth)
                width = MaxWidth;
            if (mapWidth > 0.05f && width > mapWidth * 0.9f)
                width = mapWidth * 0.9f;

            height = width * HeightRatio;
            depth = width * DepthRatio;
        }

        /// <summary>
        /// Shelf origin in parcels-root space. The board occupies ±width/2 on X and ±depth/2 on Z.
        /// </summary>
        public static void Origin(
            float mapWidth,
            float mapDepth,
            float shelfDepth,
            out float x,
            out float y,
            out float z,
            out float yawDegrees)
        {
            x = 0f;
            y = 0f;
            z = mapDepth * 0.5f + Gap + shelfDepth * 0.5f;
            yawDegrees = 180f;
        }
    }
}
