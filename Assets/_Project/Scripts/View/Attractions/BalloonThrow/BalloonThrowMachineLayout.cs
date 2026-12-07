using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Where things sit on the dart machine. Every number mirrors <c>Blender/BalloonThrow/build_machine.py</c>.
    /// The machine root stands at <see cref="MachinePosition"/>, so the target grid hangs where the old gallery did,
    /// about 3.4 m in front of the player. Front is toward -Z.
    /// </summary>
    public static class BalloonThrowMachineLayout
    {
        public static readonly Vector3 MachinePosition = new Vector3(0f, 0f, 3.40f);

        /// <summary>Columns left to right, rows bottom to top. The grid plane is the machine's z = 0.</summary>
        public static readonly float[] GridX = { -0.55f, 0f, 0.55f };

        public static readonly float[] GridY = { 0.95f, 1.50f, 2.05f };

        /// <summary>Hit sphere of a target; the housing is 0.205 m, so the collider hugs the ring.</summary>
        public const float TargetRadius = 0.215f;

        public const float MineRadius = 0.21f;

        /// <summary>The three mines sit on these (column, row) cells; the other six hold targets.</summary>
        static readonly Vector2Int[] MineCells =
        {
            new Vector2Int(0, 2),
            new Vector2Int(1, 1),
            new Vector2Int(2, 2),
        };

        public static readonly Vector3 StartButtonLocal = new Vector3(0f, 0.95f, -2.55f);

        /// <summary>Grooves in the console rack: one dart per throw. The rack mesh has this many; keep it equal to the starting throws.</summary>
        public const int DartCount = 8;

        const float DartFirstX = 0.375f;
        const float DartPitch = 0.085f;
        const float DartSlotY = 1.035f;
        const float DartSlotZ = -2.76f;

        /// <summary>How far below its groove a dart waits inside the console, out of sight under the hatch.</summary>
        public const float DartHiddenDrop = 0.135f;

        const float HatchHalfWidth = 0.034f;
        const float HatchHingeY = 1.002f;
        const float HatchZ = -2.6625f;

        /// <summary>Centre of the marquee screen. The HUD text floats 2 cm in front of the glass.</summary>
        public static readonly Vector3 HudLocal = new Vector3(0f, 3.77f, -0.29f);

        public static Vector3 HudPosition => MachinePosition + HudLocal;

        /// <summary>
        /// Machine-local spot of every dart, nearest the middle of the console first. Grip at the point, tip toward +Z.
        /// </summary>
        public static Vector3[] DartSlotsLocal()
        {
            var slots = new Vector3[DartCount];
            for (int i = 0; i < DartCount; i++)
                slots[i] = new Vector3(DartFirstX + DartPitch * i, DartSlotY, DartSlotZ);

            return slots;
        }

        /// <summary>
        /// Machine-local hinge of one of the two hatch leaves over a groove. side -1 is the leaf on the left wall of the
        /// hole, +1 the one on the right wall.
        /// </summary>
        public static Vector3 HatchHinge(int slot, int side)
        {
            return new Vector3(DartFirstX + DartPitch * slot + side * HatchHalfWidth, HatchHingeY, HatchZ);
        }

        /// <summary>World position of a grid cell's centre.</summary>
        public static Vector3 Cell(int column, int row)
        {
            return MachinePosition + new Vector3(GridX[column], GridY[row], 0f);
        }

        /// <summary>The six target cells, bottom row first.</summary>
        public static Vector3[] TargetSlots() => Slots(mines: false);

        /// <summary>The three mine cells, bottom row first.</summary>
        public static Vector3[] BombSlots() => Slots(mines: true);

        /// <summary>Slot for the nth target. A count beyond the grid starts over from the first cell.</summary>
        public static Vector3 TargetSlot(int index)
        {
            Vector3[] slots = TargetSlots();
            return slots[((index % slots.Length) + slots.Length) % slots.Length];
        }

        static Vector3[] Slots(bool mines)
        {
            var slots = new List<Vector3>();
            for (int row = 0; row < GridY.Length; row++)
            {
                for (int column = 0; column < GridX.Length; column++)
                {
                    bool isMine = Array.IndexOf(MineCells, new Vector2Int(column, row)) >= 0;
                    if (isMine == mines)
                        slots.Add(Cell(column, row));
                }
            }

            return slots.ToArray();
        }
    }
}
