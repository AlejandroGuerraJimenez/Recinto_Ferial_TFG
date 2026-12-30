using System;
using System.Collections.Generic;
using Fairground.View.Attractions;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Watches every magazine ball in hoop space and scores a complete downward passage.
    /// The rim trigger only drives the net; it does not keep or reset the shot path.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BasketDetectorView : MonoBehaviour
    {
        /// <summary>Flip on a diagnostic player or in the editor. Quest release stays quiet.</summary>
        const bool DiagnoseShots = false;

        // Inner radius .230 m minus a .105 m ball (Blender/Basketball/build_machine.py).
        internal const float Clearance =
            BasketballHoopLayout.RimMajorRadius - BasketballHoopLayout.RimTubeRadius - BasketballHoopLayout.RampBallRadius;
        internal const float ArmHeight = BasketballHoopLayout.RampBallRadius;

        internal struct Passage
        {
            bool _armed, _crossed, _reverse, _hasSample, _fromAbove;
            Vector3 _previous;
            Vector3 _crossBefore, _crossAfter;

            public bool Armed => _armed;
            public bool Reverse => _reverse;
            public Vector3 Previous => _previous;
            public Vector3 CrossBefore => _crossBefore;
            public Vector3 CrossAfter => _crossAfter;

            public void Reset()
            {
                this = default;
            }

            public void Begin(Vector3 position)
            {
                Reset();
                _previous = position;
                _hasSample = true;
                if (position.y > 0f)
                {
                    _armed = true;
                    _fromAbove = true;
                }
            }

            public bool Advance(Vector3 position)
            {
                if (!_hasSample)
                {
                    Begin(position);
                    return false;
                }

                Vector3 before = _previous;
                _previous = position;

                bool rising = position.y > before.y;
                if (CrossesUp(before, position) && Inside(before, position))
                {
                    if (_fromAbove || _armed || _crossed)
                    {
                        // Came down from above, then bounced back through the hole.
                        _crossed = false;
                    }
                    else
                    {
                        // First passage through the hole was upward.
                        _reverse = true;
                    }
                }

                if (position.y > 0f)
                {
                    _armed = true;
                    if (!_reverse)
                        _fromAbove = true;
                }

                if (_reverse)
                    return false;

                // A bounce that carries the centre back to the plane drops this descent.
                if (_crossed && rising && position.y >= 0f)
                    _crossed = false;

                if (!_armed)
                    return false;

                if (CrossesDown(before, position))
                {
                    _crossed = Inside(before, position);
                    _crossBefore = before;
                    _crossAfter = position;
                }

                if (!_crossed || position.y > -ArmHeight)
                    return false;

                _crossed = false;
                return true;
            }

            static bool CrossesDown(Vector3 a, Vector3 b) =>
                a.y > b.y && a.y >= 0f && b.y <= 0f;

            static bool CrossesUp(Vector3 a, Vector3 b) =>
                a.y < b.y && a.y <= 0f && b.y >= 0f;

            internal static bool Inside(Vector3 a, Vector3 b)
            {
                float dy = a.y - b.y;
                Vector3 center = Mathf.Abs(dy) < 1e-8f ? b : Vector3.Lerp(a, b, a.y / dy);
                return center.x * center.x + center.z * center.z <= Clearance * Clearance;
            }
        }

        sealed class Track
        {
            public BasketballBallView Ball;
            public Rigidbody Body;
            public int ShotId;
            public bool Watching;
            public bool EnteredVolume;
        }

        readonly List<Track> _tracks = new List<Track>();
        int _nextShotId;
        bool _bound;

        public event Action<BasketballBallView> Scored;

        /// <summary>Any thrown ball reaching the mouth of the ring, scoring or not. Drives the net's shake.</summary>
        public event Action<BasketballBallView> BallEntered;

        /// <summary>Binds the magazine stock once. Later throws reuse the same bodies.</summary>
        public void Follow(BallMagazineView magazine)
        {
            if (_bound || magazine == null)
                return;

            _bound = true;
            for (int i = 0; i < magazine.Count; i++)
                Watch(magazine.BallAt(i));
        }

        public void Watch(BasketballBallView ball)
        {
            if (ball == null || Find(ball) != null)
                return;

            var track = new Track
            {
                Ball = ball,
                Body = ball.GetComponent<Rigidbody>(),
            };
            ball.Thrown += OnBallThrown;
            ball.Resolved += OnBallResolved;
            _tracks.Add(track);
        }

        void OnDestroy()
        {
            for (int i = 0; i < _tracks.Count; i++)
            {
                BasketballBallView ball = _tracks[i].Ball;
                if (ball == null)
                    continue;
                ball.Thrown -= OnBallThrown;
                ball.Resolved -= OnBallResolved;
            }

            _tracks.Clear();
        }

        void FixedUpdate()
        {
            for (int i = 0; i < _tracks.Count; i++)
                Sample(_tracks[i]);
        }

        void OnTriggerEnter(Collider other)
        {
            BasketballBallView ball = BallOf(other);
            if (ball == null || !ball.IsThrown)
                return;

            Track track = Find(ball);
            if (track != null && track.EnteredVolume)
                return;

            if (track != null)
                track.EnteredVolume = true;

            BallEntered?.Invoke(ball);
        }

        void OnTriggerExit(Collider other)
        {
            BasketballBallView ball = BallOf(other);
            if (ball == null)
                return;

            Track track = Find(ball);
            if (track == null || !track.Watching)
                return;

            track.EnteredVolume = false;
            Log(track, "volume-exit", Relative(track), ball.AlreadyScored);
        }

        void OnBallThrown(IThrownProp prop)
        {
            var ball = prop as BasketballBallView;
            Track track = Find(ball);
            if (track == null)
                return;

            track.ShotId = ++_nextShotId;
            track.Watching = true;
            track.EnteredVolume = false;
            ball.ShotId = track.ShotId;
            Vector3 relative = Relative(track);
            ball.Path.Begin(relative);
            Log(track, "throw", relative, false);
        }

        void OnBallResolved(IThrownProp prop)
        {
            var ball = prop as BasketballBallView;
            Track track = Find(ball);
            if (track == null)
                return;

            track.Watching = false;
            track.EnteredVolume = false;
            if (ball != null)
                ball.Path.Reset();
        }

        void Sample(Track track)
        {
            BasketballBallView ball = track.Ball;
            if (ball == null || track.Body == null)
                return;
            if (!ball.IsThrown)
            {
                track.Watching = false;
                return;
            }

            if (!track.Watching)
            {
                track.Watching = true;
                track.ShotId = ++_nextShotId;
                ball.ShotId = track.ShotId;
                ball.Path.Begin(Relative(track));
            }

            if (ball.AlreadyScored)
                return;

            Vector3 relative = Relative(track);
            Vector3 crossBefore = ball.Path.CrossBefore;
            bool scored = ball.Path.Advance(relative);
            if (ball.Path.CrossBefore != crossBefore)
                Log(track, "plane-cross", relative, false);

            if (!scored)
                return;

            Log(track, "confirm", relative, true);
            TryRegisterScoreFrom(ball);
        }

        Vector3 Relative(Track track)
        {
            Vector3 world = track.Body != null ? track.Body.position : track.Ball.transform.position;
            return transform.InverseTransformPoint(world);
        }

        Track Find(BasketballBallView ball)
        {
            if (ball == null)
                return null;

            for (int i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Ball == ball)
                    return _tracks[i];
            }

            return null;
        }

        static BasketballBallView BallOf(Collider other)
        {
            var body = other != null ? other.attachedRigidbody : null;
            if (!body)
                return null;
            body.TryGetComponent(out BasketballBallView ball);
            return ball;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        void Log(Track track, string phase, Vector3 relative, bool scored)
        {
            if (!DiagnoseShots || track == null)
                return;

            Passage path = track.Ball != null ? track.Ball.Path : default;
            Debug.Log(
                BasketballHoopBoothLayout.LogTag
                + " shot=" + track.ShotId
                + " phase=" + phase
                + " before=" + path.CrossBefore.ToString("F3")
                + " after=" + path.CrossAfter.ToString("F3")
                + " now=" + relative.ToString("F3")
                + " reverse=" + path.Reverse
                + " scored=" + scored);
        }

        /// <summary>
        /// Registers a basket from an already-thrown ball (PlayMode/tests and forced contacts).
        /// </summary>
        public bool TryRegisterScoreFrom(BasketballBallView ball)
        {
            if (ball == null || !ball.IsThrown)
                return false;

            if (!ball.TryMarkScored())
                return false;

            Scored?.Invoke(ball);
            return true;
        }
    }
}
