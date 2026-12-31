using Fairground.View.Attractions;
using Fairground.View.Attractions.DuckFishing.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Water and physical start button of the duck booth.
    /// </summary>
    public sealed class DuckFishingMachineView : MonoBehaviour
    {
        [SerializeField] Transform pond;

        /// <summary>The surface of the tank's water, centred. The ducks circle around it.</summary>
        public Transform Pond => pond;

        public StartButtonView StartButton { get; private set; }

        /// <summary>Physical START cap on the counter. Built once; the host listens to it.</summary>
        public StartButtonView EnsureStartButton()
        {
            if (StartButton != null)
                return StartButton;

            var paint = new DuckBoothPaint();
            var seat = DuckFishingMachineLayout.StartSeat;
            var cap = DuckBoothParts.Spawn(transform, "StartButton", "StartButton", seat, paint);
            if (cap == null)
                return null;

            DuckBoothParts.Spawn(transform, "StartBezel", "StartBezel", seat, paint);
            var trigger = cap.gameObject.AddComponent<BoxCollider>();
            trigger.center = Vector3.up * 0.029f;
            trigger.size = new Vector3(0.16f, 0.044f, 0.16f);
            trigger.isTrigger = true;
            AttractionPhysicsLayers.MarkTrigger(cap.gameObject);
            StartButton = cap.gameObject.AddComponent<StartButtonView>();
            return StartButton;
        }

        public void Configure(Transform water)
        {
            pond = water;
        }
    }
}
