using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// The catch tray on the booth's right wing. Pulled ducks stay in its docks until the round restarts.
    /// </summary>
    public sealed class DuckPen : MonoBehaviour
    {
        Transform[] _slots;
        int _next;

        /// <summary>The slots are children of <paramref name="machine"/>, so they follow the booth wherever it stands.</summary>
        public static DuckPen Create(Transform machine, int duckCount)
        {
            int count = Mathf.Clamp(duckCount, 1, DuckFishingMachineLayout.TraySlots);
            var root = new GameObject("DuckPen");
            root.transform.SetParent(machine, false);

            var pen = root.AddComponent<DuckPen>();
            pen._slots = BuildSlots(root.transform, count);
            return pen;
        }

        public void Place(DuckTargetView duck)
        {
            if (duck == null || _slots == null || _next >= _slots.Length)
                return;

            Transform slot = _slots[_next];
            _next++;
            duck.Park(slot.position, slot.rotation);
        }

        public void Clear() => _next = 0;

        static Transform[] BuildSlots(Transform pen, int count)
        {
            var slots = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var slot = new GameObject("Slot_" + (i + 1));
                slot.transform.SetParent(pen, false);
                slot.transform.localPosition = DuckFishingMachineLayout.TraySlotLocal(i);
                slot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                slots[i] = slot.transform;
            }

            return slots;
        }
    }
}
