using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>The spiral that lies on the tank's water: it turns slowly, so the water seems to flow.</summary>
    public sealed class DuckSwirlView : MonoBehaviour
    {
        const float DegreesPerSecond = -28f;

        void Update()
        {
            transform.localRotation = Quaternion.Euler(0f, Time.time * DegreesPerSecond, 0f);
        }
    }
}
