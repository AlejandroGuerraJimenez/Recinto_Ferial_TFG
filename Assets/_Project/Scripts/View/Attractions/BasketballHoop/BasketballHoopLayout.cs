using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Shared booth dimensions so the machine, lane, and spawner line up.
    /// The machine root sits at <see cref="MachinePosition"/>. Every "Local" number is in the machine's space
    /// (front toward -Z) and mirrors <c>Blender/Basketball/build_machine.py</c>: change them in both places.
    /// </summary>
    public static class BasketballHoopLayout
    {
        /// <summary>Machine root. The rim keeps its old world position (0, 1.78, 3.44), so the throw tuning still holds.</summary>
        public static readonly Vector3 MachinePosition = new Vector3(0f, 0f, 3.44f);

        /// <summary>Rim centre inside the machine.</summary>
        public static readonly Vector3 RimLocal = new Vector3(0f, 1.78f, 0f);

        /// <summary>Tube centre line of the ring. Inner opening is this minus <see cref="RimTubeRadius"/>.</summary>
        public const float RimMajorRadius = 0.2525f;

        /// <summary>Half-thickness of the rim tube. Matches Blender/Basketball/build_machine.py.</summary>
        public const float RimTubeRadius = 0.0225f;

        public static readonly Vector3 RimPosition = MachinePosition + RimLocal;

        /// <summary>Glass backboard slab, local to the machine. Ball bounces off it.</summary>
        public static readonly Vector3 BackboardLocalCenter = new Vector3(0f, 1.81f, 0.41f);
        public static readonly Vector3 BackboardLocalSize = new Vector3(1.16f, 0.9f, 0.06f);

        /// <summary>Where the START cap seats on the console plate. The cap presses along local -Y.</summary>
        public static readonly Vector3 StartButtonLocal = new Vector3(0.30f, 0.88f, -2.88f);

        /// <summary>Ball stop bar at the foot of the ramp. The pivot is the bar centre.</summary>
        public static readonly Vector3 BallStopLocal = new Vector3(0f, 0.940f, -2.615f);

        /// <summary>Ramp top surface: height <see cref="RampY0"/> at z = <see cref="RampZ0"/>, rising toward the back wall.</summary>
        public const float RampZ0 = -2.65f;
        public const float RampZ1 = 0.44f;
        public const float RampY0 = 0.88f;
        public const float RampSlope = 0.13f;
        public const float RampBallRadius = 0.105f;

        /// <summary>Two rows of two: the machine only has four balls.</summary>
        static readonly float[] RampRows = { -1.83f, -1.60f };
        static readonly float[] RampLanes = { -0.15f, 0.15f };

        public static float RampHeight(float z) => RampY0 + RampSlope * (z - RampZ0);

        /// <summary>Balls resting on the ramp, local to the machine. They touch the surface and nothing else.</summary>
        public static Vector3[] RampBallLocals()
        {
            float lift = RampBallRadius * Mathf.Sqrt(1f + RampSlope * RampSlope);
            var spots = new Vector3[RampRows.Length * RampLanes.Length];
            int index = 0;
            for (int row = 0; row < RampRows.Length; row++)
            {
                for (int lane = 0; lane < RampLanes.Length; lane++)
                    spots[index++] = new Vector3(RampLanes[lane], RampHeight(RampRows[row]) + lift, RampRows[row]);
            }

            return spots;
        }

        /// <summary>
        /// Mesh gate across the ramp. The stock balls wait behind it (toward +Z) until START swings it up.
        /// The panel hangs from a hinge along X at its top edge; opening turns it a quarter turn toward the
        /// player until it lies flat on the two rest pads on top of the rails.
        /// </summary>
        public const float GateZ = -2.00f;

        /// <summary>Panel height, ramp surface to hinge. Also how high the rest pads lift the open panel.</summary>
        public const float GateHeight = 0.26f;

        /// <summary>How far the gate turns when it opens, degrees about +X (the lower edge swings toward -Z, then up).</summary>
        public const float GateOpenDegrees = 90f;

        /// <summary>Hinge line: the mesh pivot, on the top edge of the panel.</summary>
        public static readonly Vector3 GateLocal = new Vector3(0f, RampHeight(GateZ) + GateHeight, GateZ);

        /// <summary>Gate panel size (x, y, z) and its centre relative to the hinge, for the collider.</summary>
        public static readonly Vector3 GateColliderSize = new Vector3(0.68f, GateHeight, 0.05f);
        public static readonly Vector3 GateColliderCenter = new Vector3(0f, -GateHeight * 0.5f, -0.015f);
        /// <summary>Centre of the scoreboard glass, a hair in front of it (glass face is at machine z = -0.30).</summary>
        public static readonly Vector3 HudPosition = new Vector3(0f, 2.67f, 3.12f);
    }
}
