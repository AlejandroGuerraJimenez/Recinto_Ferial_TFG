using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel.Factories
{
    /// <summary>
    /// Loads one of the Blender meshes of the wheel or the ticket booth from <c>Resources</c> and paints it.
    /// The meshes carry no colliders: the factories add the ones that matter.
    /// </summary>
    public static class FerrisWheelParts
    {
        public const string LogTag = "[FerrisWheel]";

        /// <summary>Returns the new child, or null (and logs) when the mesh is not in Resources.</summary>
        public static Transform Spawn(
            Transform parent,
            string folder,
            string resource,
            string name,
            Vector3 localPosition,
            FerrisWheelPaint paint)
        {
            GameObject source = Resources.Load<GameObject>(folder + resource);
            if (source == null)
            {
                Debug.LogError(LogTag + " Mesh missing: " + folder + resource);
                return null;
            }

            GameObject visual = Object.Instantiate(source, parent, false);
            visual.name = name;
            visual.transform.localPosition = localPosition;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Collider[] colliders = visual.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                Object.Destroy(colliders[i]);

            paint.Apply(visual);
            return visual.transform;
        }
    }
}
