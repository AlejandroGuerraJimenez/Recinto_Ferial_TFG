using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Named physics layers for booth solids, scoring triggers, throwables and the player's hands.
    /// Missing layers fall back to Default so a project without the tags still runs.
    /// </summary>
    public static class AttractionPhysicsLayers
    {
        public const string SolidName = "AttractionSolid";
        public const string TriggerName = "PlayTrigger";
        public const string ThrowableName = "Throwable";
        public const string BodyName = "PlayerBody";
        public const string HandName = "PlayerHand";

        static bool _matrixApplied;

        public static int Solid => Index(SolidName);
        public static int Trigger => Index(TriggerName);
        public static int Throwable => Index(ThrowableName);
        public static int Body => Index(BodyName);
        public static int Hand => Index(HandName);

        public static int LocomotionMask
        {
            get
            {
                int solid = LayerMask.NameToLayer(SolidName);
                if (solid < 0)
                    return Physics.DefaultRaycastLayers;

                return 1 << solid;
            }
        }

        /// <summary>UI rays skip the player's own hands so a fist cannot steal a panel grab.</summary>
        public static int PanelRayMask
        {
            get
            {
                int mask = Physics.DefaultRaycastLayers;
                int hand = LayerMask.NameToLayer(HandName);
                if (hand >= 0)
                    mask &= ~(1 << hand);
                return mask;
            }
        }

        public static int GrabMask(int current)
        {
            int throwable = LayerMask.NameToLayer(ThrowableName);
            if (throwable >= 0)
                current |= 1 << throwable;
            return current;
        }

        public static void ApplySceneMatrix()
        {
            if (_matrixApplied)
                return;

            int solid = LayerMask.NameToLayer(SolidName);
            int trigger = LayerMask.NameToLayer(TriggerName);
            int body = LayerMask.NameToLayer(BodyName);
            int hand = LayerMask.NameToLayer(HandName);
            if (solid < 0 || hand < 0)
                return;

            Physics.IgnoreLayerCollision(hand, solid, true);
            if (body >= 0)
            {
                Physics.IgnoreLayerCollision(body, solid, true);
                if (trigger >= 0)
                    Physics.IgnoreLayerCollision(body, trigger, true);
                Physics.IgnoreLayerCollision(body, hand, true);
            }

            _matrixApplied = true;
        }

        public static void MarkSolid(GameObject target) => SetLayer(target, Solid);
        public static void MarkTrigger(GameObject target) => SetLayer(target, Trigger);
        public static void MarkThrowable(GameObject target) => SetLayer(target, Throwable);
        public static void MarkHand(GameObject target) => SetLayer(target, Hand);

        public static void MarkSolidTree(Transform root)
        {
            if (root == null)
                return;

            MarkSolid(root.gameObject);
            for (int i = 0; i < root.childCount; i++)
                MarkSolidTree(root.GetChild(i));
        }

        static void SetLayer(GameObject target, int layer)
        {
            if (target == null || layer < 0)
                return;

            target.layer = layer;
        }

        static int Index(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            return layer >= 0 ? layer : 0;
        }
    }
}
