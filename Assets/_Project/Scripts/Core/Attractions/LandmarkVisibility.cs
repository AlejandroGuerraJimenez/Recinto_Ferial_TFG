using System;

namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Which landmark labels are worth drawing from the cabin. Behind the rider, too far,
    /// or stacked on another label, they stay hidden. The nearer label wins an overlap.
    /// </summary>
    public static class LandmarkVisibility
    {
        public static bool InFront(
            float forwardX,
            float forwardY,
            float forwardZ,
            float toX,
            float toY,
            float toZ,
            float minDot,
            float maxDistance)
        {
            float lengthSq = toX * toX + toY * toY + toZ * toZ;
            if (lengthSq <= 0.0001f || lengthSq > maxDistance * maxDistance)
                return false;

            float length = (float)Math.Sqrt(lengthSq);
            float dot = (forwardX * toX + forwardY * toY + forwardZ * toZ) / length;
            return dot >= minDot;
        }

        public static bool ScreensOverlap(
            float ax,
            float ay,
            float bx,
            float by,
            float minSeparation)
        {
            float dx = ax - bx;
            float dy = ay - by;
            return dx * dx + dy * dy < minSeparation * minSeparation;
        }
    }
}
