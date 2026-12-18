using Fairground.View.Attractions;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// The duck booth. It only knows where the water is, so the ducks can be hung on it.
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

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "StartButton";
            cap.transform.SetParent(transform, false);
            cap.transform.localPosition = new Vector3(0.72f, DuckFishingMachineLayout.CounterTop + 0.02f, -0.35f);
            cap.transform.localScale = new Vector3(0.14f, 0.02f, 0.14f);
            Collider body = cap.GetComponent<Collider>();
            if (body != null)
                body.isTrigger = true;

            StartButton = cap.AddComponent<StartButtonView>();
            return StartButton;
        }

        public void Configure(Transform water)
        {
            pond = water;
        }
    }
}
