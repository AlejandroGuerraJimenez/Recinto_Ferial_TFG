using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Numbers of the ticket booth model (<c>Blender/TicketBooth/build_booth.py</c>), local to the booth root.
    /// The root is the middle of the booth's footprint on the floor and the front faces -Z.
    /// </summary>
    public static class TicketBoothLayout
    {
        public const string ModelFolder = "Models/TicketBooth/";

        /// <summary>Metres in front of the player's spawn point. The visitor stands at the counter from there.</summary>
        public const float DistanceFromSpawn = 4f;

        /// <summary>Centre of the YES pad. The NO pad mirrors it.</summary>
        public static readonly Vector3 PadYesLocal = new Vector3(-0.62f, 1.33f, -0.90f);

        public static readonly Vector3 PadNoLocal = new Vector3(0.62f, 1.33f, -0.90f);

        public static readonly Vector3 PadColliderSize = new Vector3(0.62f, 0.36f, 0.10f);

        /// <summary>Middle of the awning marquee, on its front face. The live question sits there.</summary>
        public static readonly Vector3 MarqueeLocal = new Vector3(0f, 2.765f, -0.915f);

        public static readonly Vector2 MarqueeSize = new Vector2(1.5f, 0.24f);

        /// <summary>Small print on the cabinet front, between the two access panels.</summary>
        public static readonly Vector3 HintLocal = new Vector3(0f, 0.74f, -0.77f);

        public static readonly Vector2 HintSize = new Vector2(0.5f, 0.16f);

        /// <summary>Centre of the hologram, floating over the pedestal.</summary>
        public static readonly Vector3 HologramLocal = new Vector3(-2.15f, 1.38f, -0.35f);
    }
}
