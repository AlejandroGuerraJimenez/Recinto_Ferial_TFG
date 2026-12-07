using System;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Where a booth's throwables come from. Every booth supplies its own source: a stock of balls on a ramp,
    /// the darts in a rack, and so on.
    /// </summary>
    public interface IBallSource
    {
        /// <summary>Raised whenever a ball enters play, so the booth can watch its throws.</summary>
        event Action<IThrownProp> BallSpawned;

        /// <summary>The ball a player would pick up next, or null when none is on offer.</summary>
        ThrownPropView CurrentBall { get; }

        void SetSpawningEnabled(bool enabled);

        ThrownPropView TrySpawnImmediate();

        void LaunchCurrentBall(Vector3 velocity);

        /// <summary>Takes every ball back and stops offering them.</summary>
        void Reset();
    }
}
