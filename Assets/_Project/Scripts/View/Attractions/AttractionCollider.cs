using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Shared box volumes for booth machines. Solids stop locomotion; triggers stay on the scoring pieces.
    /// </summary>
    public static class AttractionCollider
    {
        public static Transform SolidBox(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            return SolidBox(parent, name, centre, size, Quaternion.identity);
        }

        public static Transform SolidBox(
            Transform parent,
            string name,
            Vector3 centre,
            Vector3 size,
            Quaternion rotation)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = centre;
            node.localRotation = rotation;
            var box = node.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            AttractionPhysicsLayers.MarkSolid(node.gameObject);
            return node;
        }

        public static void MarkExistingSolid(GameObject target)
        {
            AttractionPhysicsLayers.MarkSolid(target);
        }
    }
}
