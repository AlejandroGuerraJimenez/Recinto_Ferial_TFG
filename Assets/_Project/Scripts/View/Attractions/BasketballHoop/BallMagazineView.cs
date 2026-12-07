using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// The machine's fixed stock of balls. They wait on the ramp behind the closed gate; when a round starts
    /// and the gate has sunk they roll down to the stop bar, where the player picks them up. A thrown ball
    /// that is done comes back onto the top of the ramp and rolls down again, so the same few balls are
    /// reused for the whole round.
    /// </summary>
    public sealed class BallMagazineView : MonoBehaviour, IBallSource
    {
        const float RefillDelaySeconds = 0.6f;
        const float ReleaseGateAmount = 0.8f;
        const float LostBelowWorldY = 0.3f;

        sealed class Entry
        {
            public ThrownPropView Ball;
            public XRGrabInteractable Grab;
            public Rigidbody Body;
            public Vector3 StockLocal;
            public int Lane;
            public float RefillAt = -1f;
        }

        readonly List<Entry> _entries = new List<Entry>();
        Transform _machine;
        BallGateView _gate;
        bool _enabled;
        bool _released;

        public event Action<IThrownProp> BallSpawned;

        public int Count => _entries.Count;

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
                    ThrownPropView ball = _entries[i].Ball;
                    if (ball == null || !ball.gameObject.activeSelf || ball.IsThrown)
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
                    Lane = i,
                };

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
                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    if (entry.Ball != null && !entry.Ball.IsThrown)
                        Park(entry);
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

        /// <summary>Puts every ball back behind the gate and stops offering them.</summary>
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
                Entry entry = _entries[i];
                if (entry.RefillAt > 0f)
                {
                    if (Time.time >= entry.RefillAt)
                        Refill(entry);

                    continue;
                }

                if (IsLost(entry))
                    OnBallDone(entry);
            }
        }

        /// <summary>The gate is down: the stock rolls toward the player.</summary>
        void Release()
        {
            _released = true;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Ball == null || entry.Ball.IsThrown || entry.RefillAt > 0f)
                    continue;

                entry.Body.isKinematic = false;
                entry.Body.WakeUp();
                if (entry.Grab != null)
                    entry.Grab.enabled = true;
            }
        }

        /// <summary>A ball resolved (or fell off the ramp): after a moment it returns to the top of the ramp.</summary>
        void OnBallDone(Entry entry)
        {
            if (entry.Ball == null)
                return;

            if (!_enabled)
            {
                Park(entry);
                return;
            }

            entry.Ball.gameObject.SetActive(false);
            entry.RefillAt = Time.time + RefillDelaySeconds;
        }

        void Refill(Entry entry)
        {
            entry.RefillAt = -1f;
            Vector3 position = _machine.TransformPoint(BasketballHoopLayout.BallRefillLocal(entry.Lane));
            Rearm(entry, position);
            Announce(entry);
        }

        void Park(Entry entry)
        {
            entry.RefillAt = -1f;
            Rearm(entry, _machine.TransformPoint(entry.StockLocal));

            // Frozen and out of reach until the gate is down.
            entry.Body.isKinematic = true;
            if (entry.Grab != null)
                entry.Grab.enabled = false;
        }

        void Rearm(Entry entry, Vector3 position)
        {
            entry.Ball.Rearm(position, Quaternion.identity);
            var ball = entry.Ball as BasketballBallView;
            if (ball != null)
                ball.ResetShot();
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
                   && ball.gameObject.activeSelf
                   && !ball.IsThrown
                   && !entry.Body.isKinematic
                   && ball.transform.position.y < LostBelowWorldY;
        }
    }
}
