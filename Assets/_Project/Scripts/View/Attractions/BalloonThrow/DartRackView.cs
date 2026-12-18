using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// The machine's darts. Until START they wait inside the console, behind a small hatch under every groove of
    /// the rack. START opens the hatches, the darts rise through them into their grooves and the hatches shut again.
    /// A throw takes one of these darts; it is not replaced. Ten seconds after the last throw (or when the round
    /// ends some other way) the darts that are left sink back through their hatches and the thrown ones are put
    /// away: the same eight darts are used again at the next START, and nothing new comes out until then.
    /// </summary>
    public sealed class DartRackView : MonoBehaviour, IBallSource
    {
        /// <summary>Seconds between the end of a round and the darts going back into the machine.</summary>
        public const float PutAwayAfterSeconds = 10f;

        const float LidSeconds = 0.25f;
        const float RiseSeconds = 0.5f;
        const float StaggerSeconds = 0.06f;
        const float FullyOpenDegrees = 90f;

        /// <summary>Machine-local height below which an unthrown dart counts as fallen off the console.</summary>
        const float FallenBelowLocalY = 0.3f;

        const float RetryPutAwaySeconds = 0.5f;
        const float InSlotDistance = 0.04f;

        enum Stage
        {
            /// <summary>Inside the machine, hatch shut, dart switched off.</summary>
            Hidden,
            Deploying,
            Ready,
            Retiring,
        }

        sealed class Entry
        {
            public ThrownPropView Dart;
            public XRGrabInteractable Grab;
            public Rigidbody Body;
            public Vector3 SlotLocal;
            public Transform LeftLeaf;
            public Transform RightLeaf;

            public Stage Stage;

            /// <summary>Seconds into the current stage. Negative while the dart waits its turn.</summary>
            public float Clock;

            /// <summary>The dart has reached its groove and may be picked up.</summary>
            public bool Up;

            public Vector3 SinkFrom;

            /// <summary>Thrown and resolved: not offered again this round.</summary>
            public bool Spent;
        }

        readonly List<Entry> _entries = new List<Entry>();
        Transform _machine;
        bool _enabled;
        int _offer = int.MaxValue;
        float _putAwayAt = -1f;

        public event Action<IThrownProp> BallSpawned;

        public int Count => _entries.Count;

        /// <summary>How many darts this round will lift. The rest stay inside the console.</summary>
        public int Offered => _entries.Count < _offer ? _entries.Count : _offer;

        /// <summary>Offers exactly <paramref name="count"/> darts. Extra grooves stay shut.</summary>
        public void Offer(int count)
        {
            _offer = count < 1 ? 1 : count;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (i >= _offer)
                    Hide(_entries[i]);
            }
        }

        /// <summary>Darts not thrown yet this round.</summary>
        public int Remaining
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    // Pooled darts retain the previous launch flag until Wake rearms them.
                    if (!entry.Spent && (!entry.Up || !IsThrown(entry)))
                        count++;
                }

                return count;
            }
        }

        /// <summary>The first dart that is up in its groove and can be picked. Null while no round is running.</summary>
        public ThrownPropView CurrentBall
        {
            get
            {
                if (!_enabled)
                    return null;

                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    if (entry.Up && !entry.Spent && entry.Stage != Stage.Retiring && entry.Dart.gameObject.activeSelf && !entry.Dart.IsThrown)
                        return entry.Dart;
                }

                return null;
            }
        }

        /// <summary>
        /// Builds one dart per groove from the (inactive) template, all hidden inside the machine.
        /// The leaf pivots are the hinges of the two leaves over each groove; a missing mesh just means no lid.
        /// </summary>
        public void Configure(
            ThrownPropView template,
            Transform machine,
            IList<Vector3> slotsLocal,
            IList<Transform> leftLeaves,
            IList<Transform> rightLeaves)
        {
            _machine = machine;
            for (int i = 0; i < slotsLocal.Count; i++)
            {
                ThrownPropView dart = Instantiate(template, transform);
                dart.name = "RackDart" + i;
                dart.gameObject.SetActive(true);
                var entry = new Entry
                {
                    Dart = dart,
                    Grab = dart.GetComponent<XRGrabInteractable>(),
                    Body = dart.GetComponent<Rigidbody>(),
                    SlotLocal = slotsLocal[i],
                    LeftLeaf = leftLeaves != null && i < leftLeaves.Count ? leftLeaves[i] : null,
                    RightLeaf = rightLeaves != null && i < rightLeaves.Count ? rightLeaves[i] : null,
                };

                // A resolved throw keeps calling back every frame: only the first one counts, and the dart stays
                // where it lies until the machine puts it away.
                dart.UsePool(_ => entry.Spent = true);
                _entries.Add(entry);
                Hide(entry);
            }
        }

        public void SetSpawningEnabled(bool enabled)
        {
            if (enabled == _enabled)
                return;

            _enabled = enabled;
            if (!enabled)
            {
                // Round over. What is still in the rack stays there, out of reach, until it is put away.
                _putAwayAt = Time.time + PutAwayAfterSeconds;
                for (int i = 0; i < _entries.Count; i++)
                {
                    Entry entry = _entries[i];
                    if (entry.Up && !entry.Spent && !IsThrown(entry) && entry.Grab != null)
                        entry.Grab.enabled = false;
                }

                return;
            }

            _putAwayAt = -1f;
            int turn = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (i >= _offer)
                    continue;

                Entry entry = _entries[i];
                if (entry.Stage == Stage.Hidden)
                    BeginDeploy(entry, -turn++ * StaggerSeconds);
                else if (entry.Up && !entry.Spent && !IsThrown(entry) && entry.Grab != null)
                    entry.Grab.enabled = true;

                BallSpawned?.Invoke(entry.Dart);
            }
        }

        /// <summary>The darts come out when START is pressed, never on demand.</summary>
        public ThrownPropView TrySpawnImmediate() => CurrentBall;

        public void LaunchCurrentBall(Vector3 velocity)
        {
            ThrownPropView dart = CurrentBall;
            if (dart == null)
                return;

            var grab = dart.GetComponent<XRGrabInteractable>();
            if (grab != null)
                grab.enabled = false;

            dart.Launch(velocity);
        }

        /// <summary>Takes every dart back into the machine at once and stops offering them. Called when a round (re)starts.</summary>
        public void Reset()
        {
            _enabled = false;
            _putAwayAt = -1f;
            for (int i = 0; i < _entries.Count; i++)
                Hide(_entries[i]);
        }

        void Update()
        {
            if (_machine == null)
                return;

            float dt = Time.deltaTime;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                switch (entry.Stage)
                {
                    case Stage.Deploying:
                        StepDeploy(entry, dt);
                        break;
                    case Stage.Retiring:
                        StepRetire(entry, dt);
                        break;
                    case Stage.Ready:
                        if (_enabled && HasFallen(entry))
                            PlaceInSlot(entry);
                        break;
                }
            }

            if (!_enabled && _putAwayAt >= 0f && Time.time >= _putAwayAt)
                PutAway();
        }

        // ---- opening

        static void BeginDeploy(Entry entry, float clock)
        {
            entry.Stage = Stage.Deploying;
            entry.Clock = clock;
            entry.Up = false;
            entry.Spent = false;
        }

        /// <summary>Hatch opens, the dart rises through it, the hatch shuts under the dart.</summary>
        void StepDeploy(Entry entry, float dt)
        {
            entry.Clock += dt;
            float t = entry.Clock;
            if (t < 0f)
                return;

            if (t < LidSeconds)
            {
                SetLid(entry, t / LidSeconds);
            }
            else if (t < LidSeconds + RiseSeconds)
            {
                SetLid(entry, 1f);
                if (!entry.Dart.gameObject.activeSelf)
                    Wake(entry, HiddenWorld(entry));

                entry.Dart.transform.position = Vector3.Lerp(HiddenWorld(entry), SlotWorld(entry), Ease((t - LidSeconds) / RiseSeconds));
            }
            else
            {
                if (!entry.Up)
                    PlaceInSlot(entry);

                float closing = (t - LidSeconds - RiseSeconds) / LidSeconds;
                SetLid(entry, 1f - Mathf.Clamp01(closing));
                if (closing >= 1f)
                    entry.Stage = Stage.Ready;
            }
        }

        // ---- closing

        void PutAway()
        {
            bool waiting = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Stage == Stage.Hidden || entry.Stage == Stage.Retiring)
                    continue;

                bool lyingInSlot = entry.Up && !entry.Spent && !IsThrown(entry) && IsInSlot(entry);
                if (!lyingInSlot)
                {
                    // Thrown, or left lying somewhere else: it just goes back into the machine.
                    Hide(entry);
                    continue;
                }

                if (entry.Grab != null && entry.Grab.isSelected)
                {
                    waiting = true;
                    continue;
                }

                BeginRetire(entry);
            }

            _putAwayAt = waiting ? Time.time + RetryPutAwaySeconds : -1f;
        }

        void BeginRetire(Entry entry)
        {
            entry.Stage = Stage.Retiring;
            entry.Clock = 0f;
            entry.Up = false;
            entry.SinkFrom = entry.Dart.transform.position;
            entry.Body.isKinematic = true;
            if (entry.Grab != null)
                entry.Grab.enabled = false;
        }

        /// <summary>Hatch opens, the dart sinks, the hatch shuts.</summary>
        void StepRetire(Entry entry, float dt)
        {
            entry.Clock += dt;
            float t = entry.Clock;
            if (t < LidSeconds)
            {
                SetLid(entry, t / LidSeconds);
            }
            else if (t < LidSeconds + RiseSeconds)
            {
                SetLid(entry, 1f);
                entry.Dart.transform.position = Vector3.Lerp(entry.SinkFrom, HiddenWorld(entry), Ease((t - LidSeconds) / RiseSeconds));
            }
            else
            {
                float closing = (t - LidSeconds - RiseSeconds) / LidSeconds;
                SetLid(entry, 1f - Mathf.Clamp01(closing));
                if (closing >= 1f)
                    Hide(entry);
            }
        }

        // ---- placing

        /// <summary>Lays the dart in its groove, frozen, and lets it be picked up while a round runs.</summary>
        void PlaceInSlot(Entry entry)
        {
            Wake(entry, SlotWorld(entry));
            entry.Up = true;
            if (entry.Grab != null)
                entry.Grab.enabled = _enabled;
        }

        /// <summary>Switches the dart on at a position, frozen and out of reach.</summary>
        void Wake(Entry entry, Vector3 position)
        {
            entry.Dart.Rearm(position, _machine.rotation);
            entry.Body.isKinematic = true;
            if (entry.Grab != null)
                entry.Grab.enabled = false;
        }

        /// <summary>Back inside the machine: hatch shut, dart switched off, ready for the next round.</summary>
        void Hide(Entry entry)
        {
            entry.Stage = Stage.Hidden;
            entry.Up = false;
            entry.Spent = false;
            entry.Clock = 0f;
            SetLid(entry, 0f);
            if (entry.Grab != null)
                entry.Grab.enabled = false;

            entry.Dart.gameObject.SetActive(false);
        }

        static void SetLid(Entry entry, float open)
        {
            float angle = FullyOpenDegrees * Ease(open);
            if (entry.LeftLeaf != null)
                entry.LeftLeaf.localRotation = Quaternion.Euler(0f, 0f, -angle);
            if (entry.RightLeaf != null)
                entry.RightLeaf.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        Vector3 SlotWorld(Entry entry) => _machine.TransformPoint(entry.SlotLocal);

        Vector3 HiddenWorld(Entry entry) => _machine.TransformPoint(entry.SlotLocal + Vector3.down * BalloonThrowMachineLayout.DartHiddenDrop);

        bool HasFallen(Entry entry)
        {
            return entry.Up
                   && !entry.Spent
                   && !IsThrown(entry)
                   && !entry.Body.isKinematic
                   && _machine.InverseTransformPoint(entry.Dart.transform.position).y < FallenBelowLocalY;
        }

        bool IsInSlot(Entry entry)
        {
            return entry.Body.isKinematic
                   || (entry.Dart.transform.position - SlotWorld(entry)).sqrMagnitude < InSlotDistance * InSlotDistance;
        }

        static bool IsThrown(Entry entry) => entry.Dart != null && entry.Dart.IsThrown;

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
