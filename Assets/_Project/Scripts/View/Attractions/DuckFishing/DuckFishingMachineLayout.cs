using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Where things sit in the duck booth. Every number mirrors <c>Blender/DuckFishing/build_booth.py</c>.
    /// The booth root stands at <see cref="MachinePosition"/>, so the front duck is about 1.65 m in front of the
    /// player and the counter bar is half a metre from them. Front is toward -Z.
    /// </summary>
    public static class DuckFishingMachineLayout
    {
        public const string ModelFolder = "Models/DuckFishing/";

        public static readonly Vector3 MachinePosition = new Vector3(0f, 0f, 1.75f);

        /// <summary>Centre of the water surface inside the tank.</summary>
        public static readonly Vector3 PondLocal = new Vector3(0f, 0.78f, 0.50f);

        /// <summary>The ducks ride this far above the water. The ring on a duck's back is 0.2 m above that.</summary>
        public const float DuckFloatY = 0.04f;

        /// <summary>The tank is 0.9 m in radius; the ducks circle well inside it.</summary>
        public const float TankRadius = 0.90f;

        public const float PathRadius = 0.60f;

        public const float PathSpeed = 0.8f;

        /// <summary>Hard-mode radial sway, in metres. Easy stays on <see cref="PathRadius"/>.</summary>
        public const float HardRadialAmplitude = 0.05f;

        /// <summary>Hard-mode sway rate, in radians per second. Alternate slots use opposite phases.</summary>
        public const float HardSwaySpeed = 0.8f;

        /// <summary>Counter top: the hook is held over it.</summary>
        public const float CounterTop = 0.98f;
        public static readonly Vector3 StartSeat = new Vector3(-0.2f, CounterTop, -1.15f);

        public static readonly Vector3 SwirlLocal = new Vector3(0f, 0.006f, 0f);

        /// <summary>Centre of the scoreboard screen. The HUD text floats 2 cm in front of the glass.</summary>
        public static readonly Vector3 HudLocal = new Vector3(0f, 2.88f, -0.91f);

        public static Vector3 HudPosition => MachinePosition + HudLocal;

        /// <summary>Six docks on the tray of the right wing, three columns by two rows.</summary>
        static readonly float[] TrayColumns = { 2.02f, 2.45f, 2.88f };

        static readonly float[] TrayRows = { -0.84f, -0.36f };

        const float TrayDuckY = CounterTop + 0.125f;

        public static int TraySlots => TrayColumns.Length * TrayRows.Length;

        /// <summary>Machine-local spot of one duck in the tray; slots fill row by row, nearest the player first.</summary>
        public static Vector3 TraySlotLocal(int index)
        {
            int slot = Mathf.Clamp(index, 0, TraySlots - 1);
            return new Vector3(TrayColumns[slot % TrayColumns.Length], TrayDuckY, TrayRows[slot / TrayColumns.Length]);
        }
    }
}
