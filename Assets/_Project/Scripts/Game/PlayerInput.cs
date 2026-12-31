using Slidventure.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Slidventure.Game
{
    /// <summary>Touch on phones; mouse or keyboard on a computer (arrows or WASD, E for tricks, Q for the big power).</summary>
    public sealed class PlayerInput
    {
        // Dragging this far up or down takes the kite from its lowest to its highest point.
        const float FullHeightDrag = 0.42f;

        readonly GestureReader _gestures = new GestureReader();

        public bool Pressed { get; private set; }     // any press that started this frame

        public bool Back { get; private set; }        // Android back button, or Escape

        /// <summary>Asked about every new press; true means a button took it, so it must not steer or jump.</summary>
        public System.Func<Vector2, bool> Catch;
        bool _caught;
        const int NoFinger = int.MinValue;
        // The finger that steers, and one that pressed a button and does nothing else.
        int _finger = NoFinger, _button = NoFinger;

        public void Reset() => _gestures.Reset();

        static float Width => Mathf.Min(Screen.width, Screen.height);

        /// <summary>
        /// The newest finger steers. When it is lifted, one that is still down goes on from where it is,
        /// so two thumbs can take turns without the ride jumping or stopping.
        /// </summary>
        /// <returns>False if no finger is or was on the screen.</returns>
        bool ReadFingers(Touchscreen screen, out Gesture gesture)
        {
            gesture = Gesture.None;
            TouchControl fresh = null, steering = null, resting = null;
            var touches = screen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                bool down = t.press.isPressed;
                if (!down && !t.press.wasPressedThisFrame && !t.press.wasReleasedThisFrame) continue;
                int id = t.touchId.ReadValue();
                if (t.press.wasPressedThisFrame) fresh = t;
                else if (id == _finger) steering = t;
                else if (id == _button) { if (!down) _button = NoFinger; }
                else if (down) resting = t;
            }
            float now = Time.unscaledTime;
            if (fresh != null)
            {
                Pressed = true;
                Vector2 at = fresh.position.ReadValue();
                if (Catch != null && Catch(at)) { Pressed = false; _button = fresh.touchId.ReadValue(); }
                else
                {
                    _gestures.Lift();
                    _gestures.Update(true, at, now, Width);
                    _finger = fresh.touchId.ReadValue();
                    steering = fresh;
                    // A very quick tap can start and end inside one frame.
                    if (fresh.press.isPressed) return true;
                }
            }
            if (steering != null)
            {
                Vector2 at = steering.position.ReadValue();
                gesture = _gestures.Update(true, at, now, Width);      // also the last bit of a quick flick
                if (steering.press.isPressed) return true;
                var end = _gestures.Update(false, at, now, Width);
                if (gesture == Gesture.None) gesture = end;
                _finger = NoFinger;
                return true;
            }
            // The system can take a finger away without a word, for example for its own gestures.
            if (_finger != NoFinger) { _gestures.Lift(); _finger = NoFinger; }
            if (resting != null) { _finger = resting.touchId.ReadValue(); _gestures.Take(resting.position.ReadValue(), now); }
            else if (fresh == null && _button == NoFinger) return false;
            return true;
        }

        Gesture ReadMouse(Mouse mouse)
        {
            bool down = mouse.leftButton.isPressed;
            Pressed = mouse.leftButton.wasPressedThisFrame;
            Vector2 at = mouse.position.ReadValue();
            if (Pressed)
            {
                _caught = Catch != null && Catch(at);
                if (_caught) { Pressed = false; _gestures.Reset(); }
            }
            if (_caught) { if (!down) _caught = false; return Gesture.None; }
            if (Pressed && !down) _gestures.Update(true, at, Time.unscaledTime, Width);
            return _gestures.Update(down, at, Time.unscaledTime, Width);
        }

        public void Update(RunSimulation sim, bool riding, float dt)
        {
            Pressed = false;
            var gesture = Gesture.None;
            // A finger always wins over a mouse, even if the mouse moved last.
            bool touched = Touchscreen.current != null && ReadFingers(Touchscreen.current, out gesture);
            if (!touched)
            {
                if (Mouse.current != null && Mouse.current.enabled) gesture = ReadMouse(Mouse.current);
                else _gestures.Lift();
            }
            var keys = Keyboard.current;
            Back = keys != null && keys.escapeKey.wasPressedThisFrame;
            if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) Pressed = true;
            if (!riding) return;

            if (sim.Gliding)
            {
                sim.TargetX += _gestures.Move.x / Settings.SlopeDrag * Tuning.HalfWidth * 2f;
                sim.TargetH += _gestures.Move.y / FullHeightDrag * (Tuning.KiteHigh - Tuning.KiteLow);
            }
            else if (_gestures.Drag != 0f) sim.TargetX += _gestures.Drag / Settings.SlopeDrag * Tuning.HalfWidth * 2f;
            if (gesture == Gesture.SwipeUp && !sim.Gliding) sim.Jump();
            else if (gesture == Gesture.SwipeDown && !sim.Gliding) sim.Tuck();
            else if (gesture == Gesture.DoubleTap && sim.UseBig()) { }
            else if (gesture == Gesture.Tap || gesture == Gesture.DoubleTap) sim.Trick();

            if (keys == null) return;
            float side = (keys.rightArrowKey.isPressed || keys.dKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed || keys.aKey.isPressed ? 1f : 0f);
            if (side != 0f) sim.TargetX = sim.X + side * 1.1f;
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) sim.Jump();
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) sim.Tuck();
            if (keys.eKey.wasPressedThisFrame) sim.Trick();
            if (keys.qKey.wasPressedThisFrame) sim.UseBig();
        }
    }
}
