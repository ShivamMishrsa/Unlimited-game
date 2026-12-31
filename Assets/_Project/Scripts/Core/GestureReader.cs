using UnityEngine;

namespace Slidventure.Core
{
    public enum Gesture { None, SwipeUp, SwipeDown, Tap, DoubleTap }

    /// <summary>
    /// Splits one finger into steering, swipes and taps. Positions are in pixels, sizes are relative to the
    /// screen width, so it feels the same on every phone. A swipe works in the middle of a drag.
    /// </summary>
    public sealed class GestureReader
    {
        const float SwipeDistance = 0.08f;     // of screen width
        const float ReturnDistance = 0.16f;    // straight after a swipe, the other way needs a clear new swipe
        const float ReturnTime = 0.6f;
        const float SwipeWindow = 0.2f;       // seconds
        const float FlickDistance = 0.055f, FlickWindow = 0.09f;   // a quick flick needs less, also while steering
        const float TapDistance = 0.04f;
        const float TapTime = 0.22f;
        const float DoubleTime = 0.32f;       // from lifting the finger to lifting it again
        const float DoubleDistance = 0.22f;
        public const float Slack = 0.01f;     // steering follows the finger on a short rope, so a shaking finger changes nothing

        /// <summary>Sideways finger movement since the last frame, as a part of the screen width.</summary>
        public float Drag { get; private set; }

        /// <summary>All finger movement since the last frame, for the kite, which follows the finger both ways.</summary>
        public Vector2 Move { get; private set; }

        bool _down, _swiped, _moved;
        Vector2 _start, _last, _steer, _tapAt;
        float _tapTime = -9f, _startTime, _swipeTime = -9f, _swipeWay;
        readonly System.Collections.Generic.Queue<Vector3> _trail = new System.Collections.Generic.Queue<Vector3>();

        public void Reset() { _down = false; Drag = 0f; Move = Vector2.zero; _tapTime = -9f; }

        /// <summary>Another finger takes over: it steers from where it is, without a jump, a tap or a swipe.</summary>
        public void Take(Vector2 pos, float time)
        {
            Lift();
            Update(true, pos, time, 1f);
            _moved = true;
        }

        /// <summary>The finger no longer counts, without having tapped.</summary>
        public void Lift() { _down = false; Drag = 0f; Move = Vector2.zero; }

        public Gesture Update(bool pressed, Vector2 pos, float time, float screenWidth)
        {
            Drag = 0f;
            Move = Vector2.zero;
            if (pressed && !_down)
            {
                _down = true;
                _swiped = _moved = false;
                _start = _last = _steer = pos;
                _startTime = time;
                _swipeTime = -9f;      // lifting the finger makes the next swipe a new one
                _trail.Clear();
                _trail.Enqueue(new Vector3(pos.x, pos.y, time));
                return Gesture.None;
            }
            if (!pressed)
            {
                bool tap = _down && !_swiped && !_moved && time - _startTime <= TapTime;
                _down = false;
                if (!tap) return Gesture.None;
                if (time - _tapTime <= DoubleTime && ((_start - _tapAt) / screenWidth).magnitude < DoubleDistance) { _tapTime = -9f; return Gesture.DoubleTap; }
                _tapTime = time;
                _tapAt = _start;
                return Gesture.Tap;
            }

            Vector2 step = (pos - _last) / screenWidth;
            _last = pos;
            Move = new Vector2(Follow(ref _steer.x, pos.x, screenWidth), Follow(ref _steer.y, pos.y, screenWidth));
            if (((pos - _start) / screenWidth).magnitude > TapDistance) _moved = true;

            // Compare with where the finger was a moment ago; only quick movement is a swipe.
            _trail.Enqueue(new Vector3(pos.x, pos.y, time));
            while (_trail.Count > 1 && time - _trail.Peek().z > SwipeWindow) _trail.Dequeue();
            Vector2 move = (pos - (Vector2)_trail.Peek()) / screenWidth, flick = move;
            foreach (var p in _trail) if (time - p.z <= FlickWindow) { flick = (pos - (Vector2)p) / screenWidth; break; }
            if (_swiped)
            {
                // The finger has to settle before a second swipe, so pulling it back does nothing.
                if (Mathf.Abs(move.y) < SwipeDistance * 0.25f) _swiped = false;
            }
            else if (IsSwipe(move, SwipeDistance, time) || IsSwipe(flick, FlickDistance, time))
            {
                if (!IsSwipe(move, SwipeDistance, time)) move = flick;
                _swiped = true;
                _tapTime = -9f;
                _swipeTime = time;
                _swipeWay = Mathf.Sign(move.y);
                return move.y > 0f ? Gesture.SwipeUp : Gesture.SwipeDown;
            }

            // Mostly vertical movement is a swipe in progress and must not nudge the steering.
            bool rising = Mathf.Abs(flick.y) > FlickDistance * 0.4f && Mathf.Abs(flick.y) > Mathf.Abs(flick.x) * 1.2f;
            if (!rising && Mathf.Abs(step.x) > Mathf.Abs(step.y) * 0.6f) Drag = Move.x;
            return Gesture.None;
        }

        bool IsSwipe(Vector2 move, float distance, float time)
        {
            if (time - _swipeTime < ReturnTime && move.y * _swipeWay < 0f) distance = ReturnDistance;
            return Mathf.Abs(move.y) > distance && Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.2f;
        }

        static float Follow(ref float at, float finger, float screenWidth)
        {
            float away = finger - at, slack = Slack * screenWidth;
            if (Mathf.Abs(away) <= slack) return 0f;
            float step = away - Mathf.Sign(away) * slack;
            at += step;
            return step / screenWidth;
        }
    }
}
