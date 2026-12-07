using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Factories
{
    /// <summary>
    /// Loads one of the machine's Blender meshes (<c>Resources/Models/BalloonThrowMachine</c>) and paints it.
    /// The meshes carry no colliders: the factories add the boxes and spheres that matter.
    /// </summary>
    public static class BalloonThrowMachineParts
    {
        public const string Folder = "Models/BalloonThrowMachine/";

        /// <summary>Returns the new child, or null (and logs) when the mesh is not in Resources.</summary>
        public static Transform Spawn(Transform parent, string resource, string name, Vector3 localPosition, MachinePaint paint = null)
        {
            GameObject source = Resources.Load<GameObject>(Folder + resource);
            if (source == null)
            {
                Debug.LogError(BalloonThrowBoothLayout.LogTag + " Machine mesh missing: " + Folder + resource);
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

            (paint ?? new MachinePaint()).Apply(visual, resource);
            return visual.transform;
        }
    }
}
