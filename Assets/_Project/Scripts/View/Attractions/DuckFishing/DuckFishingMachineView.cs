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

        public void Configure(Transform water)
        {
            pond = water;
        }
    }
}
