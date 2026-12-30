using UnityEngine;

namespace Slidventure.Core
{
    public enum Gesture { None, SwipeUp, SwipeDown, Tap }

    /// <summary>
    /// Splits one finger into steering, swipes and taps. Positions are in pixels, sizes are relative to the
    /// screen width, so it feels the same on every phone. A swipe works in the middle of a drag.
    /// </summary>
    public sealed class GestureReader
    {
        const float SwipeDistance = 0.11f;     // of screen width
        const float SwipeWindow = 0.16f;       // seconds
        const float TapDistance = 0.04f;
        const float TapTime = 0.22f;

        /// <summary>Sideways finger movement since the last frame, as a part of the screen width.</summary>
        public float Drag { get; private set; }

        bool _down, _swiped, _moved;
        Vector2 _start, _last;
        float _startTime;
        readonly System.Collections.Generic.Queue<Vector3> _trail = new System.Collections.Generic.Queue<Vector3>();

        public void Reset() { _down = false; Drag = 0f; }

        public Gesture Update(bool pressed, Vector2 pos, float time, float screenWidth)
        {
            Drag = 0f;
            if (pressed && !_down)
            {
                _down = true;
                _swiped = _moved = false;
                _start = _last = pos;
                _startTime = time;
                _trail.Clear();
                _trail.Enqueue(new Vector3(pos.x, pos.y, time));
                return Gesture.None;
            }
            if (!pressed)
            {
                bool tap = _down && !_swiped && !_moved && time - _startTime <= TapTime;
                _down = false;
                return tap ? Gesture.Tap : Gesture.None;
            }

            Vector2 step = (pos - _last) / screenWidth;
            _last = pos;
            if (((pos - _start) / screenWidth).magnitude > TapDistance) _moved = true;

            // Compare with where the finger was a moment ago; only quick movement is a swipe.
            _trail.Enqueue(new Vector3(pos.x, pos.y, time));
            while (_trail.Count > 1 && time - _trail.Peek().z > SwipeWindow) _trail.Dequeue();
            Vector2 move = (pos - (Vector2)_trail.Peek()) / screenWidth;
            if (_swiped)
            {
                // The finger has to settle before a second swipe, so pulling it back does nothing.
                if (Mathf.Abs(move.y) < SwipeDistance * 0.25f) _swiped = false;
            }
            else if (Mathf.Abs(move.y) > SwipeDistance && Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.2f)
            {
                _swiped = true;
                return move.y > 0f ? Gesture.SwipeUp : Gesture.SwipeDown;
            }

            // Mostly vertical movement is a swipe in progress and must not nudge the steering.
            if (Mathf.Abs(step.x) > Mathf.Abs(step.y) * 0.6f) Drag = step.x;
            return Gesture.None;
        }
    }
}
