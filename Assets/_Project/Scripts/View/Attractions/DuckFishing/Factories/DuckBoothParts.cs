using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing.Factories
{
    /// <summary>
    /// Loads one of the Blender meshes of the duck booth from <c>Resources</c> and paints it.
    /// The meshes carry no colliders: the factories add the ones that matter.
    /// </summary>
    public static class DuckBoothParts
    {
        /// <summary>Returns the new child, or null (and logs) when the mesh is not in Resources.</summary>
        public static Transform Spawn(
            Transform parent,
            string resource,
            string name,
            Vector3 localPosition,
            DuckBoothPaint paint,
            Color? duckColor = null)
        {
            GameObject source = Resources.Load<GameObject>(DuckFishingMachineLayout.ModelFolder + resource);
            if (source == null)
            {
                Debug.LogError(DuckFishingBoothLayout.LogTag + " Mesh missing: " + DuckFishingMachineLayout.ModelFolder + resource);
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

            if (duckColor.HasValue)
                paint.Apply(visual, duckColor.Value);
            else
                paint.Apply(visual);

            return visual.transform;
        }
    }
}
