namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Far clip of the play camera for one booth. The site distance replaces the camera's
    /// current value, whether that raises it (Rio at 1600 m from a 1000 m camera) or
    /// lowers it (a booth at 300 m). The wheel does not use this.
    /// </summary>
    public static class HeadsetClip
    {
        public static float Resolve(float currentFarClip, float renderDistanceMeters)
        {
            if (renderDistanceMeters <= 0f)
                return currentFarClip;

            return renderDistanceMeters;
        }
    }
}
