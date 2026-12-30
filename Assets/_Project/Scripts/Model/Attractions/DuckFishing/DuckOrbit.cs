using System;

namespace Fairground.Model.Attractions.DuckFishing
{
    /// <summary>
    /// Shared pond path. Each duck keeps a slot index so a new round starts on the same 60-degree ring.
    /// Hard mode adds a radial sway; Easy stays on the circle.
    /// </summary>
    public static class DuckOrbit
    {
        public static float SlotAngle(int index, int count)
        {
            int safeCount = count < 1 ? 1 : count;
            int wrapped = index % safeCount;
            if (wrapped < 0)
                wrapped += safeCount;

            return (float)(Math.PI * 2.0 * wrapped / safeCount);
        }

        /// <summary>Even slots sway one way, odd slots the other, so neighbours keep their angular gap.</summary>
        public static float SwayPhase(int index) => (index & 1) == 0 ? 0f : (float)Math.PI;

        public static float Radius(
            float pathRadius,
            float amplitude,
            float swaySpeed,
            float orbitTime,
            float phase)
        {
            if (amplitude <= 0f)
                return pathRadius;

            return pathRadius + amplitude * (float)Math.Sin(swaySpeed * orbitTime + phase);
        }

        public static void Evaluate(
            float slotAngle,
            float orbitTime,
            float angularSpeed,
            float pathRadius,
            float amplitude,
            float swaySpeed,
            float phase,
            out float x,
            out float z,
            out float tangentX,
            out float tangentZ,
            out float angle,
            out float radius)
        {
            angle = slotAngle + angularSpeed * orbitTime;
            radius = Radius(pathRadius, amplitude, swaySpeed, orbitTime, phase);
            float radialSpeed = amplitude <= 0f
                ? 0f
                : amplitude * swaySpeed * (float)Math.Cos(swaySpeed * orbitTime + phase);

            float cos = (float)Math.Cos(angle);
            float sin = (float)Math.Sin(angle);
            x = cos * radius;
            z = sin * radius;
            tangentX = radialSpeed * cos - radius * sin * angularSpeed;
            tangentZ = radialSpeed * sin + radius * cos * angularSpeed;
        }
    }
}
