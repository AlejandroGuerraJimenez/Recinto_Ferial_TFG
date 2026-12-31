using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions.DuckFishing;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions.DuckFishing
{
    public sealed class DuckOrbitTests
    {
        const int DuckCount = DuckPondLimits.DuckCount;

        static readonly float[][] BodySamples = BuildBodySamples();

        [Test]
        public void SlotAngle_SpacesSixDucksBySixtyDegrees()
        {
            Assert.AreEqual(DuckFishingBalance.DuckCount, DuckCount);
            for (int i = 0; i < DuckCount; i++)
            {
                float expected = (float)(Math.PI * 2.0 * i / DuckCount);
                Assert.AreEqual(expected, DuckOrbit.SlotAngle(i, DuckCount), 1e-5f);
            }

            float step = DuckOrbit.SlotAngle(1, DuckCount) - DuckOrbit.SlotAngle(0, DuckCount);
            Assert.AreEqual((float)(Math.PI / 3.0), step, 1e-5f);
        }

        [Test]
        public void Profiles_KeepEasyPredictableAndHardMoreThanASpeedUp()
        {
            DuckMotionProfile easy = DuckMotionBalance.Easy;
            DuckMotionProfile hard = DuckMotionBalance.Hard;

            Assert.AreEqual(1f, DuckFishingBalance.SpeedScale);
            Assert.AreEqual(1.5f, DuckFishingBalance.HardSpeedScale);
            Assert.AreEqual(45, DuckFishingBalance.RoundSeconds);
            Assert.AreEqual(30, DuckFishingBalance.HardRoundSeconds);

            Assert.AreEqual(DuckFishingBalance.SpeedScale, easy.SpeedScale);
            Assert.IsTrue(easy.IsEasyCircle);
            Assert.AreEqual(0f, easy.RadialAmplitude);
            Assert.AreEqual(0f, easy.AngularWobble);
            Assert.AreEqual(0f, easy.SpeedModulation);

            Assert.AreEqual(DuckFishingBalance.HardSpeedScale, hard.SpeedScale);
            Assert.IsFalse(hard.IsEasyCircle);
            Assert.Greater(hard.SpeedModulation, 0f);
            Assert.Greater(hard.RadialAmplitude, 0f);
            Assert.Greater(hard.AngularWobble, 0f);
            Assert.Greater(hard.MaxRadialOffset, 0f);
            Assert.LessOrEqual(
                DuckPondLimits.PathRadius + hard.MaxRadialOffset,
                DuckPondLimits.MaxCentreRadius);
            Assert.Less(
                DuckPondLimits.MaxCentreRadius + DuckPondLimits.DuckHalfWidth,
                DuckPondLimits.TankRadius);

            AssertProfile(easy, DuckMotionBalance.For(AttractionDifficulty.Easy));
            AssertProfile(hard, DuckMotionBalance.For(AttractionDifficulty.Hard));
            AssertProfile(easy, DuckMotionBalance.ForSpeedScale(1f));
            AssertProfile(hard, DuckMotionBalance.ForSpeedScale(1.5f));
        }

        [Test]
        public void Reset_RestoresSlotsPhasesAndPathRadius()
        {
            float[] leftover = new float[DuckCount];
            for (int i = 0; i < DuckCount; i++)
            {
                float orbitTime = 0.35f * (i + 1);
                DuckOrbit.Evaluate(
                    i,
                    DuckCount,
                    orbitTime,
                    DuckMotionBalance.Hard,
                    out _,
                    out _,
                    out _,
                    out _,
                    out leftover[i],
                    out _);
            }

            Assert.Greater(AngleSpan(leftover), 0.4f, "Staggered captures should leave uneven leftover angles.");

            for (int i = 0; i < DuckCount; i++)
            {
                DuckOrbit.Evaluate(
                    i,
                    DuckCount,
                    0f,
                    DuckMotionBalance.Hard,
                    out float x,
                    out float z,
                    out _,
                    out _,
                    out float angle,
                    out float radius);

                Assert.AreEqual(DuckOrbit.SlotAngle(i, DuckCount), angle, 1e-5f);
                Assert.AreEqual(DuckPondLimits.PathRadius, radius, 1e-5f);
                Assert.AreEqual(DuckPondLimits.PathRadius, Math.Sqrt(x * x + z * z), 1e-5f);
            }
        }

        [Test]
        public void Easy_StaysOnTheCircleAtConstantSpeed()
        {
            PondSample easy = Simulate(DuckMotionBalance.Easy, DuckFishingBalance.RoundSeconds, 1f / 30f);
            Assert.AreEqual(DuckPondLimits.PathRadius, easy.MinRadius, 1e-4f);
            Assert.AreEqual(DuckPondLimits.PathRadius, easy.MaxRadius, 1e-4f);
            Assert.AreEqual(0.48f, easy.AverageSpeed, 0.01f);
            Assert.AreEqual(easy.MinSpeed, easy.MaxSpeed, 0.02f);
            Assert.Less(easy.MaxReach, DuckPondLimits.TankRadius);
            Assert.Greater(easy.MinGap, DuckPondLimits.MinBodyGap);
            Assert.Greater(easy.MinCentreSeparation, DuckPondLimits.MinCentreSeparation);
        }

        [Test]
        public void Hard_UsesPerDuckAmplitudeAndPhase()
        {
            float firstAmp = DuckOrbit.RadialAmplitude(0, DuckMotionBalance.Hard);
            float secondAmp = DuckOrbit.RadialAmplitude(1, DuckMotionBalance.Hard);
            Assert.Greater(firstAmp, 0f);
            Assert.Greater(secondAmp, 0f);
            Assert.AreNotEqual(firstAmp, secondAmp);
            Assert.AreNotEqual(DuckOrbit.RadialPhaseOf(0), DuckOrbit.RadialPhaseOf(1));
            Assert.AreNotEqual(
                DuckOrbit.AngularWobble(0, DuckMotionBalance.Hard),
                DuckOrbit.AngularWobble(1, DuckMotionBalance.Hard));

            DuckOrbit.Evaluate(0, DuckCount, 1.25f, DuckMotionBalance.Hard,
                out _, out _, out _, out _, out float evenAngle, out float evenRadius);
            DuckOrbit.Evaluate(1, DuckCount, 1.25f, DuckMotionBalance.Hard,
                out _, out _, out _, out _, out float oddAngle, out float oddRadius);

            Assert.AreNotEqual(evenRadius, oddRadius);
            Assert.Greater(Math.Abs(oddAngle - evenAngle - (float)(Math.PI / 3.0)), 1e-4f);
        }

        [Test]
        public void HardRound_FitsThePondAndKeepsBodiesApart()
        {
            PondSample easy = Simulate(DuckMotionBalance.Easy, DuckFishingBalance.RoundSeconds, 1f / 30f);
            PondSample hard = Simulate(DuckMotionBalance.Hard, DuckFishingBalance.HardRoundSeconds, 1f / 30f);

            Assert.Less(hard.MaxReach, DuckPondLimits.TankRadius, "A duck or ring left the 0.90 m tank.");
            Assert.Greater(hard.MinGap, DuckPondLimits.MinBodyGap, "Duck bodies overlapped during the hard round.");
            Assert.Greater(hard.MinCentreSeparation, DuckPondLimits.MinCentreSeparation);
            Assert.Greater(hard.MaxRadius, DuckPondLimits.PathRadius + 0.02f);
            Assert.Less(hard.MinRadius, DuckPondLimits.PathRadius - 0.02f);
            Assert.Greater(hard.AverageSpeed, easy.AverageSpeed);
            Assert.Greater(hard.MaxSpeed, hard.MinSpeed + 0.15f, "Hard speed should swell and ease, not stay flat.");
            Assert.Greater(hard.MaxAngularSpeed, hard.MinAngularSpeed + 0.1f);
        }

        [Test]
        public void Motion_DependsOnRoundTimeNotUpdateRate()
        {
            const float t = 7.5f;
            for (int i = 0; i < DuckCount; i++)
            {
                DuckOrbit.Evaluate(i, DuckCount, t, DuckMotionBalance.Hard,
                    out float x, out float z, out _, out _, out float angle, out float radius);

                float t30 = Accumulate(1f / 30f, t);
                DuckOrbit.Evaluate(i, DuckCount, t30, DuckMotionBalance.Hard,
                    out float x30, out float z30, out _, out _, out float angle30, out float radius30);
                Assert.AreEqual(x, x30, 1e-4f);
                Assert.AreEqual(z, z30, 1e-4f);
                Assert.AreEqual(angle, angle30, 1e-4f);
                Assert.AreEqual(radius, radius30, 1e-4f);

                float t90 = Accumulate(1f / 90f, t);
                DuckOrbit.Evaluate(i, DuckCount, t90, DuckMotionBalance.Hard,
                    out float x90, out float z90, out _, out _, out _, out _);
                Assert.AreEqual(x, x90, 1e-4f);
                Assert.AreEqual(z, z90, 1e-4f);
            }
        }

        [Test]
        public void Catch_LeavesRemainingDucksOnTheSamePath()
        {
            const float t = 4.2f;
            var caught = new bool[DuckCount];
            caught[2] = true;
            var x = new float[DuckCount];
            var z = new float[DuckCount];
            var tx = new float[DuckCount];
            var tz = new float[DuckCount];
            var angle = new float[DuckCount];
            var radius = new float[DuckCount];
            DuckOrbit.EvaluatePond(
                DuckCount, t, DuckMotionBalance.Hard, caught, x, z, tx, tz, angle, radius);

            for (int i = 0; i < DuckCount; i++)
            {
                if (caught[i])
                    continue;

                DuckOrbit.Evaluate(i, DuckCount, t, DuckMotionBalance.Hard,
                    out float freeX, out float freeZ, out _, out _, out _, out _);
                Assert.AreEqual(freeX, x[i], 1e-4f, "Catching a neighbour jerked duck " + i);
                Assert.AreEqual(freeZ, z[i], 1e-4f, "Catching a neighbour jerked duck " + i);
            }
        }

        [Test]
        public void Separate_EasesAClosePairWithoutLeavingTheTank()
        {
            var caught = new bool[2];
            var x = new[] { 0.60f, 0.62f };
            var z = new[] { 0.00f, 0.02f };
            var radius = new[] { 0.60f, 0.62f };
            var angle = new[] { 0f, 0.03f };
            float before = Distance(x[0], z[0], x[1], z[1]);
            Assert.Less(before, DuckPondLimits.MinCentreSeparation);

            DuckOrbit.Separate(2, caught, x, z, radius, angle);

            float after = Distance(x[0], z[0], x[1], z[1]);
            Assert.Greater(after, before);
            Assert.Less(radius[0], DuckPondLimits.TankRadius);
            Assert.Less(radius[1], DuckPondLimits.TankRadius);
            Assert.GreaterOrEqual(radius[0], DuckPondLimits.MinCentreRadius);
            Assert.LessOrEqual(radius[0], DuckPondLimits.MaxCentreRadius);
        }

        static PondSample Simulate(DuckMotionProfile profile, float seconds, float dt)
        {
            var sample = new PondSample
            {
                MinGap = 9f,
                MinCentreSeparation = 9f,
                MinSpeed = 9f,
                MinRadius = 9f,
                MinAngularSpeed = 9f
            };
            var previous = new float[DuckCount][];
            var travelled = new float[DuckCount];
            int steps = (int)(seconds / dt) + 1;
            var caught = new bool[DuckCount];
            var x = new float[DuckCount];
            var z = new float[DuckCount];
            var tx = new float[DuckCount];
            var tz = new float[DuckCount];
            var angle = new float[DuckCount];
            var radius = new float[DuckCount];

            for (int s = 0; s < steps; s++)
            {
                float t = s * dt;
                DuckOrbit.EvaluatePond(
                    DuckCount, t, profile, caught, x, z, tx, tz, angle, radius);

                var clouds = new float[DuckCount][][];
                for (int i = 0; i < DuckCount; i++)
                {
                    float speed = (float)Math.Sqrt(tx[i] * tx[i] + tz[i] * tz[i]);
                    sample.MinSpeed = Math.Min(sample.MinSpeed, speed);
                    sample.MaxSpeed = Math.Max(sample.MaxSpeed, speed);
                    sample.MinRadius = Math.Min(sample.MinRadius, radius[i]);
                    sample.MaxRadius = Math.Max(sample.MaxRadius, radius[i]);
                    float angular = DuckOrbit.SharedAngularSpeed(t, profile);
                    sample.MinAngularSpeed = Math.Min(sample.MinAngularSpeed, angular);
                    sample.MaxAngularSpeed = Math.Max(sample.MaxAngularSpeed, angular);
                    clouds[i] = WorldCloud(x[i], z[i], tx[i], tz[i]);
                    foreach (float[] point in clouds[i])
                    {
                        float reach = (float)Math.Sqrt(point[0] * point[0] + point[1] * point[1]);
                        sample.MaxReach = Math.Max(sample.MaxReach, reach);
                    }

                    if (previous[i] != null)
                    {
                        float dx = x[i] - previous[i][0];
                        float dz = z[i] - previous[i][1];
                        travelled[i] += (float)Math.Sqrt(dx * dx + dz * dz);
                    }

                    previous[i] = new[] { x[i], z[i] };
                }

                for (int i = 0; i < DuckCount; i++)
                {
                    int j = (i + 1) % DuckCount;
                    sample.MinCentreSeparation = Math.Min(
                        sample.MinCentreSeparation,
                        Distance(x[i], z[i], x[j], z[j]));
                    sample.MinGap = Math.Min(sample.MinGap, CloudGap(clouds[i], clouds[j]));
                }
            }

            float total = 0f;
            for (int i = 0; i < DuckCount; i++)
                total += travelled[i] / seconds;
            sample.AverageSpeed = total / DuckCount;
            return sample;
        }

        static float Accumulate(float dt, float target)
        {
            float t = 0f;
            int steps = (int)Math.Round(target / dt);
            for (int i = 0; i < steps; i++)
                t += dt;
            return t;
        }

        static void AssertProfile(DuckMotionProfile expected, DuckMotionProfile actual)
        {
            Assert.AreEqual(expected.SpeedScale, actual.SpeedScale);
            Assert.AreEqual(expected.SpeedModulation, actual.SpeedModulation);
            Assert.AreEqual(expected.RadialAmplitude, actual.RadialAmplitude);
            Assert.AreEqual(expected.AngularWobble, actual.AngularWobble);
        }

        static float[][] WorldCloud(float x, float z, float tx, float tz)
        {
            float length = (float)Math.Sqrt(tx * tx + tz * tz);
            float fx = length > 1e-6f ? tx / length : 0f;
            float fz = length > 1e-6f ? tz / length : 1f;
            float rx = fz;
            float rz = -fx;
            var cloud = new float[BodySamples.Length][];
            for (int i = 0; i < BodySamples.Length; i++)
            {
                float lx = BodySamples[i][0];
                float lz = BodySamples[i][1];
                cloud[i] = new[] { x + rx * lx + fx * lz, z + rz * lx + fz * lz };
            }

            return cloud;
        }

        static float CloudGap(float[][] a, float[][] b)
        {
            float min = 9f;
            for (int i = 0; i < a.Length; i++)
            {
                for (int j = 0; j < b.Length; j++)
                    min = Math.Min(min, Distance(a[i][0], a[i][1], b[j][0], b[j][1]));
            }

            return min;
        }

        static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        static float AngleSpan(float[] angles)
        {
            float min = angles[0];
            float max = angles[0];
            for (int i = 1; i < angles.Length; i++)
            {
                min = Math.Min(min, angles[i]);
                max = Math.Max(max, angles[i]);
            }

            return max - min;
        }

        static float[][] BuildBodySamples()
        {
            var samples = new float[12 + 2 + 8 + 3 + 3 + 3][];
            int n = 0;
            for (int a = 0; a < 12; a++)
            {
                double th = Math.PI * 2.0 * a / 12.0;
                samples[n++] = new[] { 0.15f * (float)Math.Cos(th), 0.18f * (float)Math.Sin(th) };
            }

            samples[n++] = new[] { 0.197f, -0.01f };
            samples[n++] = new[] { -0.197f, -0.01f };
            for (int a = 0; a < 8; a++)
            {
                double th = Math.PI * 2.0 * a / 8.0;
                samples[n++] = new[] { 0.085f * (float)Math.Cos(th), 0.15f + 0.085f * (float)Math.Sin(th) };
            }

            samples[n++] = new[] { 0.034f, 0.31f };
            samples[n++] = new[] { -0.034f, 0.31f };
            samples[n++] = new[] { 0f, 0.31f };
            samples[n++] = new[] { 0.03f, -0.252f };
            samples[n++] = new[] { -0.03f, -0.252f };
            samples[n++] = new[] { 0f, -0.252f };
            samples[n++] = new[] { 0.079f, -0.04f };
            samples[n++] = new[] { -0.079f, -0.04f };
            samples[n++] = new[] { 0f, -0.04f };
            return samples;
        }

        struct PondSample
        {
            public float MaxReach;
            public float MinGap;
            public float MinCentreSeparation;
            public float MinSpeed;
            public float MaxSpeed;
            public float AverageSpeed;
            public float MinRadius;
            public float MaxRadius;
            public float MinAngularSpeed;
            public float MaxAngularSpeed;
        }
    }
}
