using System.Collections.Generic;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Factory: gives each XR controller a small trigger fingertip that can press the START cap.
    /// </summary>
    public sealed class StartPokeFactory
    {
        const float TipRadius = 0.035f;

        public void Attach(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            foreach (Transform controller in FindControllers(xrOrigin.transform))
                EnsureTip(controller);
        }

        static List<Transform> FindControllers(Transform root)
        {
            var matches = new List<Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null)
                    continue;

                string n = t.name;
                if (n.Contains("Left Controller") || n.Contains("Right Controller")
                    || n.Contains("LeftHand") || n.Contains("RightHand")
                    || n.Contains("Left Hand") || n.Contains("Right Hand"))
                    matches.Add(t);
            }

            return matches;
        }

        static void EnsureTip(Transform controller)
        {
            // Parents come first, so nested pieces ("Left Controller Visual") are skipped.
            for (Transform node = controller; node != null; node = node.parent)
            {
                if (node.Find("StartPokeTip") != null)
                    return;
            }

            var tip = new GameObject("StartPokeTip");
            tip.transform.SetParent(controller, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.08f);

            var shell = tip.AddComponent<SphereCollider>();
            shell.isTrigger = true;
            shell.radius = TipRadius;
            AttractionPhysicsLayers.MarkHand(tip);

            var body = tip.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            tip.AddComponent<StartPokeTip>();
        }
    }
}
