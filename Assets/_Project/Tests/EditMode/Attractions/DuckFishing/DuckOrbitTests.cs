using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions.DuckFishing;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions.DuckFishing
{
    public sealed class DuckOrbitTests
    {
        const float PathRadius = 0.60f;
        const float PathSpeed = 0.8f;
        const float TankRadius = 0.90f;
        const float HardAmplitude = 0.05f;
        const float HardSway = 0.8f;
        const int DuckCount = 6;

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
        public void Reset_RestoresSlotsAfterStaggeredOrbitTimes()
        {
            float[] leftover = new float[DuckCount];
            for (int i = 0; i < DuckCount; i++)
            {
                float orbitTime = 0.35f * (i + 1);
                DuckOrbit.Evaluate(
                    DuckOrbit.SlotAngle(i, DuckCount),
                    orbitTime,
                    PathSpeed,
                    PathRadius,
                    0f,
                    0f,
                    DuckOrbit.SwayPhase(i),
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
                    DuckOrbit.SlotAngle(i, DuckCount),
                    0f,
                    PathSpeed,
                    PathRadius,
                    0f,
                    0f,
                    DuckOrbit.SwayPhase(i),
                    out float x,
                    out float z,
                    out _,
                    out _,
                    out float angle,
                    out float radius);

                Assert.AreEqual(DuckOrbit.SlotAngle(i, DuckCount), angle, 1e-5f);
                Assert.AreEqual(PathRadius, radius, 1e-5f);
                Assert.AreEqual(PathRadius, Math.Sqrt(x * x + z * z), 1e-5f);
            }
        }

        [Test]
        public void EasyAndHard_KeepTheShippedSpeedScale()
        {
            Assert.AreEqual(1f, DuckFishingBalance.SpeedScale);
            Assert.AreEqual(1.5f, DuckFishingBalance.HardSpeedScale);
            Assert.AreEqual(45, DuckFishingBalance.RoundSeconds);
            Assert.AreEqual(30, DuckFishingBalance.HardRoundSeconds);

            float easyAngular = PathSpeed * DuckFishingBalance.SpeedScale;
            float hardAngular = PathSpeed * DuckFishingBalance.HardSpeedScale;
            Assert.AreEqual(0.8f, easyAngular, 1e-5f);
            Assert.AreEqual(1.2f, hardAngular, 1e-5f);
            Assert.AreEqual(1.5f, hardAngular / easyAngular, 1e-5f);

            float easyLinear = PathRadius * easyAngular;
            float hardLinear = PathRadius * hardAngular;
            Assert.AreEqual(0.48f, easyLinear, 1e-5f);
            Assert.AreEqual(0.72f, hardLinear, 1e-5f);
            Assert.AreEqual(1.5f, hardLinear / easyLinear, 1e-5f);
        }

        [Test]
        public void HardSway_KeepsAlternatePhasesAndSharedAngularSpeed()
        {
            Assert.AreEqual(0f, DuckOrbit.SwayPhase(0));
            Assert.AreEqual((float)Math.PI, DuckOrbit.SwayPhase(1), 1e-5f);
            Assert.AreEqual(0f, DuckOrbit.SwayPhase(2));

            float hardAngular = PathSpeed * DuckFishingBalance.HardSpeedScale;
            DuckOrbit.Evaluate(DuckOrbit.SlotAngle(0, DuckCount), 1.25f, hardAngular, PathRadius, HardAmplitude, HardSway, DuckOrbit.SwayPhase(0),
                out _, out _, out _, out _, out float evenAngle, out float evenRadius);
            DuckOrbit.Evaluate(DuckOrbit.SlotAngle(1, DuckCount), 1.25f, hardAngular, PathRadius, HardAmplitude, HardSway, DuckOrbit.SwayPhase(1),
                out _, out _, out _, out _, out float oddAngle, out float oddRadius);

            Assert.AreEqual((float)(Math.PI / 3.0), oddAngle - evenAngle, 1e-4f);
            Assert.AreNotEqual(evenRadius, oddRadius);
            Assert.AreEqual(PathRadius + HardAmplitude * (float)Math.Sin(HardSway * 1.25f), evenRadius, 1e-5f);
            Assert.AreEqual(PathRadius - HardAmplitude * (float)Math.Sin(HardSway * 1.25f), oddRadius, 1e-5f);
        }

        [Test]
        public void ThirtySecondHardRound_FitsThePondAndKeepsBodiesApart()
        {
            PondSample easy = Simulate(PathSpeed * DuckFishingBalance.SpeedScale, 0f, 0f, DuckFishingBalance.RoundSeconds);
            PondSample hard = Simulate(
                PathSpeed * DuckFishingBalance.HardSpeedScale,
                HardAmplitude,
                HardSway,
                DuckFishingBalance.HardRoundSeconds);

            Assert.Less(easy.MaxReach, TankRadius);
            Assert.Greater(easy.MinGap, 0.02f);
            Assert.AreEqual(0.48f, easy.AverageSpeed, 0.01f);

            Assert.Less(hard.MaxReach, TankRadius, "A duck or ring left the 0.90 m tank.");
            Assert.Greater(hard.MinGap, 0.02f, "Duck bodies overlapped during the hard round.");
            Assert.Greater(hard.MinCentreSeparation, 0.50f);
            Assert.AreEqual(0.72f, hard.AverageSpeed, 0.02f);
            Assert.AreEqual(1.5f, hard.AverageSpeed / easy.AverageSpeed, 0.05f);
            Assert.Greater(hard.MaxSpeed, hard.MinSpeed);
        }

        static PondSample Simulate(float angularSpeed, float amplitude, float swaySpeed, float seconds)
        {
            const float dt = 1f / 30f;
            var sample = new PondSample
            {
                MinGap = 9f,
                MinCentreSeparation = 9f,
                MinSpeed = 9f
            };
            var previous = new float[DuckCount][];
            var travelled = new float[DuckCount];
            int steps = (int)(seconds / dt) + 1;

            for (int s = 0; s < steps; s++)
            {
                float t = s * dt;
                var centres = new float[DuckCount][];
                var clouds = new float[DuckCount][][];
                for (int i = 0; i < DuckCount; i++)
                {
                    DuckOrbit.Evaluate(
                        DuckOrbit.SlotAngle(i, DuckCount),
                        t,
                        angularSpeed,
                        PathRadius,
                        amplitude,
                        swaySpeed,
                        DuckOrbit.SwayPhase(i),
                        out float x,
                        out float z,
                        out float tx,
                        out float tz,
                        out _,
                        out _);

                    float speed = (float)Math.Sqrt(tx * tx + tz * tz);
                    sample.MinSpeed = Math.Min(sample.MinSpeed, speed);
                    sample.MaxSpeed = Math.Max(sample.MaxSpeed, speed);
                    centres[i] = new[] { x, z };
                    clouds[i] = WorldCloud(x, z, tx, tz);
                    foreach (float[] point in clouds[i])
                    {
                        float reach = (float)Math.Sqrt(point[0] * point[0] + point[1] * point[1]);
                        sample.MaxReach = Math.Max(sample.MaxReach, reach);
                    }

                    if (previous[i] != null)
                    {
                        float dx = x - previous[i][0];
                        float dz = z - previous[i][1];
                        travelled[i] += (float)Math.Sqrt(dx * dx + dz * dz);
                    }

                    previous[i] = centres[i];
                }

                for (int i = 0; i < DuckCount; i++)
                {
                    int j = (i + 1) % DuckCount;
                    sample.MinCentreSeparation = Math.Min(
                        sample.MinCentreSeparation,
                        Distance(centres[i], centres[j]));
                    sample.MinGap = Math.Min(sample.MinGap, CloudGap(clouds[i], clouds[j]));
                }
            }

            float total = 0f;
            for (int i = 0; i < DuckCount; i++)
                total += travelled[i] / seconds;
            sample.AverageSpeed = total / DuckCount;
            return sample;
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
                    min = Math.Min(min, Distance(a[i], b[j]));
            }

            return min;
        }

        static float Distance(float[] a, float[] b)
        {
            float dx = a[0] - b[0];
            float dz = a[1] - b[1];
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
        }
    }
}
