using System;

namespace Fairground.Model.Attractions.DuckFishing
{
    /// <summary>
    /// Pond path as a function of round time. Each duck keeps a slot so a new round
    /// starts on the same 60-degree ring. Hard motion is deterministic from the slot.
    /// </summary>
    public static class DuckOrbit
    {
        static readonly float[] RadialScale = { 0.80f, 1.00f, 0.72f, 0.96f, 0.76f, 0.92f };
        static readonly float[] RadialRate = { 0.68f, 0.80f, 0.62f, 0.76f, 0.86f, 0.72f };
        static readonly float[] RadialPhase =
        {
            0.00f,
            (float)Math.PI + 0.35f,
            0.25f,
            (float)Math.PI + 0.55f,
            0.45f,
            (float)Math.PI + 0.15f
        };
        static readonly float[] WobbleScale = { 0.80f, 1.00f, 0.67f, 0.93f, 0.73f, 0.87f };
        static readonly float[] WobbleRate = { 0.55f, 0.63f, 0.50f, 0.60f, 0.67f, 0.57f };
        static readonly float[] WobblePhase = { 0.10f, 0.90f, 1.70f, 2.50f, 3.30f, 4.10f };

        public static float SlotAngle(int index, int count)
        {
            int safeCount = count < 1 ? 1 : count;
            int wrapped = WrapIndex(index, safeCount);
            return (float)(Math.PI * 2.0 * wrapped / safeCount);
        }

        public static float RadialAmplitude(int index, DuckMotionProfile profile)
        {
            if (profile.RadialAmplitude <= 0f)
                return 0f;

            return profile.RadialAmplitude * RadialScale[WrapIndex(index, RadialScale.Length)];
        }

        public static float RadialPhaseOf(int index) => RadialPhase[WrapIndex(index, RadialPhase.Length)];

        public static float AngularWobble(int index, DuckMotionProfile profile)
        {
            if (profile.AngularWobble <= 0f)
                return 0f;

            return profile.AngularWobble * WobbleScale[WrapIndex(index, WobbleScale.Length)];
        }

        public static float SharedOrbitAngle(float roundTime, DuckMotionProfile profile)
        {
            float time = roundTime < 0f ? 0f : roundTime;
            float baseSpeed = DuckPondLimits.PathSpeed * profile.SpeedScale;
            if (profile.SpeedModulation <= 0f || profile.SpeedModulationRate <= 0f)
                return baseSpeed * time;

            float rate = profile.SpeedModulationRate;
            return baseSpeed * time
                + (baseSpeed * profile.SpeedModulation / rate) * (1f - (float)Math.Cos(rate * time));
        }

        public static float SharedAngularSpeed(float roundTime, DuckMotionProfile profile)
        {
            float time = roundTime < 0f ? 0f : roundTime;
            float baseSpeed = DuckPondLimits.PathSpeed * profile.SpeedScale;
            if (profile.SpeedModulation <= 0f || profile.SpeedModulationRate <= 0f)
                return baseSpeed;

            return baseSpeed * (1f + profile.SpeedModulation * (float)Math.Sin(profile.SpeedModulationRate * time));
        }

        public static void Evaluate(
            int index,
            int count,
            float roundTime,
            DuckMotionProfile profile,
            out float x,
            out float z,
            out float tangentX,
            out float tangentZ,
            out float angle,
            out float radius)
        {
            float time = roundTime < 0f ? 0f : roundTime;
            float slot = SlotAngle(index, count);
            float wobble = 0f;
            float wobbleSpeed = 0f;
            float wobbleAmp = AngularWobble(index, profile);
            if (wobbleAmp > 0f)
            {
                int wrapped = WrapIndex(index, WobbleRate.Length);
                float phase = WobblePhase[wrapped];
                float rate = WobbleRate[wrapped];
                wobble = wobbleAmp * ((float)Math.Sin(rate * time + phase) - (float)Math.Sin(phase));
                wobbleSpeed = wobbleAmp * rate * (float)Math.Cos(rate * time + phase);
            }

            angle = slot + SharedOrbitAngle(time, profile) + wobble;
            float angularSpeed = SharedAngularSpeed(time, profile) + wobbleSpeed;

            float radialAmp = RadialAmplitude(index, profile);
            float radialSpeed = 0f;
            radius = DuckPondLimits.PathRadius;
            if (radialAmp > 0f)
            {
                int wrapped = WrapIndex(index, RadialRate.Length);
                float phase = RadialPhase[wrapped];
                float rate = RadialRate[wrapped];
                float offset = radialAmp * ((float)Math.Sin(rate * time + phase) - (float)Math.Sin(phase));
                float limit = profile.MaxRadialOffset > 0f ? profile.MaxRadialOffset : radialAmp;
                if (offset > limit)
                    offset = limit;
                else if (offset < -limit)
                    offset = -limit;
                else
                    radialSpeed = radialAmp * rate * (float)Math.Cos(rate * time + phase);

                radius = DuckPondLimits.PathRadius + offset;
            }

            radius = ClampRadius(radius);

            float cos = (float)Math.Cos(angle);
            float sin = (float)Math.Sin(angle);
            x = cos * radius;
            z = sin * radius;
            tangentX = radialSpeed * cos - radius * sin * angularSpeed;
            tangentZ = radialSpeed * sin + radius * cos * angularSpeed;
        }

        /// <summary>
        /// Evaluates every duck, then eases neighbours apart if a pair is closer than the minimum.
        /// Caught ducks are left out so the remaining paths stay continuous.
        /// </summary>
        public static void EvaluatePond(
            int count,
            float roundTime,
            DuckMotionProfile profile,
            bool[] caught,
            float[] x,
            float[] z,
            float[] tangentX,
            float[] tangentZ,
            float[] angle,
            float[] radius)
        {
            int n = count < 1 ? 1 : count;
            for (int i = 0; i < n; i++)
            {
                Evaluate(
                    i,
                    n,
                    roundTime,
                    profile,
                    out x[i],
                    out z[i],
                    out tangentX[i],
                    out tangentZ[i],
                    out angle[i],
                    out radius[i]);
            }

            Separate(n, caught, x, z, radius, angle);
        }

        public static void Separate(
            int count,
            bool[] caught,
            float[] x,
            float[] z,
            float[] radius,
            float[] angle)
        {
            int n = count < 1 ? 1 : count;
            const int passes = 2;
            const float ease = 0.45f;
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    if (IsCaught(caught, i))
                        continue;

                    int j = NextActive(caught, i, n);
                    if (j < 0 || j == i)
                        continue;

                    float dx = x[j] - x[i];
                    float dz = z[j] - z[i];
                    float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (dist >= DuckPondLimits.MinCentreSeparation || dist < 1e-5f)
                        continue;

                    float push = (DuckPondLimits.MinCentreSeparation - dist) * 0.5f * ease;
                    float nx = dx / dist;
                    float nz = dz / dist;
                    x[i] -= nx * push;
                    z[i] -= nz * push;
                    x[j] += nx * push;
                    z[j] += nz * push;
                    ClampToRing(ref x[i], ref z[i], ref radius[i], ref angle[i]);
                    ClampToRing(ref x[j], ref z[j], ref radius[j], ref angle[j]);
                }
            }
        }

        static void ClampToRing(ref float x, ref float z, ref float radius, ref float angle)
        {
            radius = ClampRadius((float)Math.Sqrt(x * x + z * z));
            angle = (float)Math.Atan2(z, x);
            x = (float)Math.Cos(angle) * radius;
            z = (float)Math.Sin(angle) * radius;
        }

        static float ClampRadius(float radius)
        {
            if (radius < DuckPondLimits.MinCentreRadius)
                return DuckPondLimits.MinCentreRadius;
            if (radius > DuckPondLimits.MaxCentreRadius)
                return DuckPondLimits.MaxCentreRadius;
            return radius;
        }

        static bool IsCaught(bool[] caught, int index) =>
            caught != null && index < caught.Length && caught[index];

        static int NextActive(bool[] caught, int index, int count)
        {
            for (int step = 1; step < count; step++)
            {
                int j = (index + step) % count;
                if (!IsCaught(caught, j))
                    return j;
            }

            return -1;
        }

        static int WrapIndex(int index, int count)
        {
            int wrapped = index % count;
            if (wrapped < 0)
                wrapped += count;
            return wrapped;
        }
    }
}
