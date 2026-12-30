using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// The machine's four balls. They wait on the ramp behind the closed gate; when a round starts and the gate has
    /// swung up they roll down to the stop bar. A finished shot is put back on the ramp as a new shot, so the
    /// player can keep throwing until the clock ends. The same shot cannot score twice: the ball forgets the
    /// basket only when it is parked for the next throw.
    /// </summary>
    public sealed class BallMagazineView : MonoBehaviour, IBallSource
    {
        /// <summary>The gate is practically flat: the balls may roll beneath it.</summary>
        const float ReleaseGateAmount = 0.9f;

        const float LostBelowWorldY = 0.3f;

        sealed class Entry
        {
            public ThrownPropView Ball;
            public XRGrabInteractable Grab;
            public Rigidbody Body;
            public Vector3 StockLocal;

            /// <summary>Thrown or fallen: the ball stays where it is and is no longer offered.</summary>
            public bool Spent;
        }

        readonly List<Entry> _entries = new List<Entry>();
        Transform _machine;
        BallGateView _gate;
        bool _enabled;
        bool _released;

        public event Action<IThrownProp> BallSpawned;

        public int Count => _entries.Count;

        /// <summary>Stock ball at <paramref name="index"/>, including spent shots still in the air.</summary>
        public BasketballBallView BallAt(int index)
        {
            if (index < 0 || index >= _entries.Count)
                return null;

            return _entries[index].Ball as BasketballBallView;
        }

        /// <summary>Balls still in play: not thrown yet and not fallen off the ramp.</summary>
        public int Remaining
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (!_entries[i].Spent)
                        count++;
                }

                return count;
            }
        }

        /// <summary>The unthrown ball nearest the stop bar. Null while the round is not running.</summary>
        public ThrownPropView CurrentBall
        {
            get
            {
                if (!_enabled)
                    return null;

                ThrownPropView best = null;
                float bestZ = float.MaxValue;
                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    ThrownPropView ball = entry.Ball;
                    if (entry.Spent || ball == null || !ball.gameObject.activeSelf || ball.IsThrown)
                        continue;

                    float z = ball.transform.position.z;
                    if (z >= bestZ)
                        continue;

                    bestZ = z;
                    best = ball;
                }

                return best;
            }
        }

        /// <summary>Builds one ball per stock spot from the (inactive) template. All start parked behind the gate.</summary>
        public void Configure(ThrownPropView template, Transform machine, BallGateView gate)
        {
            _machine = machine;
            _gate = gate;
            Vector3[] spots = BasketballHoopLayout.RampBallLocals();
            for (int i = 0; i < spots.Length; i++)
            {
                ThrownPropView ball = Instantiate(template, transform);
                ball.name = "StockBall" + i;
                ball.gameObject.SetActive(true);
                var entry = new Entry
                {
                    Ball = ball,
                    Grab = ball.GetComponent<XRGrabInteractable>(),
                    Body = ball.GetComponent<Rigidbody>(),
                    StockLocal = spots[i],
                };

                // A resolved throw does not send the ball anywhere: it just stops counting.
                ball.UsePool(_ => OnBallDone(entry));
                _entries.Add(entry);
                Park(entry);
            }
        }

        public void SetSpawningEnabled(bool enabled)
        {
            if (enabled == _enabled)
                return;

            _enabled = enabled;
            _released = false;
            if (!enabled)
            {
                // The round is over: whatever is left stays where it lies, but can no longer be picked up.
                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    if (entry.Ball != null && !entry.Ball.IsThrown && entry.Grab != null)
                        entry.Grab.enabled = false;
                }

                return;
            }

            for (int i = 0; i < _entries.Count; i++)
                Announce(_entries[i]);
        }

        public ThrownPropView TrySpawnImmediate() => CurrentBall;

        public void LaunchCurrentBall(Vector3 velocity)
        {
            ThrownPropView ball = CurrentBall;
            if (ball == null)
                return;

            var grab = ball.GetComponent<XRGrabInteractable>();
            if (grab != null)
                grab.enabled = false;

            ball.Launch(velocity);
        }

        /// <summary>Puts every ball back behind the gate and stops offering them. Called when a round (re)starts.</summary>
        public void Reset()
        {
            _enabled = false;
            _released = false;
            for (int i = 0; i < _entries.Count; i++)
                Park(_entries[i]);
        }

        void Update()
        {
            if (!_enabled)
                return;

            if (!_released && (_gate == null || _gate.Amount >= ReleaseGateAmount))
                Release();

            for (int i = 0; i < _entries.Count; i++)
            {
                if (IsLost(_entries[i]))
                    OnBallDone(_entries[i]);
            }
        }

        /// <summary>The gate is up: the stock rolls toward the player.</summary>
        void Release()
        {
            _released = true;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Ball == null || entry.Ball.IsThrown || entry.Spent)
                    continue;

                ReleaseBall(entry);
            }
        }

        static void ReleaseBall(Entry entry)
        {
            entry.Body.isKinematic = false;
            entry.Body.WakeUp();
            if (entry.Grab != null)
                entry.Grab.enabled = true;
        }

        /// <summary>
        /// The shot is over. While the round is on, the ball goes back to the ramp as a fresh shot.
        /// A resolved ball returns once per throw, even when it stays visible after the round.
        /// </summary>
        void OnBallDone(Entry entry)
        {
            if (entry == null || entry.Ball == null)
                return;

            if (!_enabled)
            {
                entry.Spent = true;
                return;
            }

            Park(entry);
            if (_released)
                ReleaseBall(entry);
        }

        void Park(Entry entry)
        {
            entry.Spent = false;
            entry.Ball.Rearm(_machine.TransformPoint(entry.StockLocal), Quaternion.identity);
            var ball = entry.Ball as BasketballBallView;
            if (ball != null)
                ball.ResetShot();

            // Frozen and out of reach until the gate is up.
            entry.Body.isKinematic = true;
            if (entry.Grab != null)
                entry.Grab.enabled = false;
        }

        void Announce(Entry entry)
        {
            if (entry.Ball != null)
                BallSpawned?.Invoke(entry.Ball);
        }

        bool IsLost(Entry entry)
        {
            ThrownPropView ball = entry.Ball;
            return ball != null
                   && !entry.Spent
                   && ball.gameObject.activeSelf
                   && !ball.IsThrown
                   && (entry.Grab == null || !entry.Grab.isSelected)
                   && !entry.Body.isKinematic
                   && ball.transform.position.y < LostBelowWorldY;
        }
    }
}
