using Slidventure.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slidventure.Game
{
    /// <summary>Touch on phones; mouse or keyboard on a computer (arrows or WASD, E for tricks, Q for the big power).</summary>
    public sealed class PlayerInput
    {
        // Dragging across this part of the screen crosses the whole slope.
        const float FullSlopeDrag = 0.6f;
        // Dragging this far up or down takes the kite from its lowest to its highest point.
        const float FullHeightDrag = 0.42f;

        readonly GestureReader _gestures = new GestureReader();

        public bool Pressed { get; private set; }     // any press that started this frame

        public bool Back { get; private set; }        // Android back button, or Escape

        /// <summary>Asked about every new press; true means a button took it, so it must not steer or jump.</summary>
        public System.Func<Vector2, bool> Catch;
        bool _caught;

        public void Reset() => _gestures.Reset();

        /// <summary>A finger always wins over a mouse, even if the mouse moved last.</summary>
        static Pointer ActivePointer()
        {
            var touch = Touchscreen.current;
            if (touch != null && (touch.press.isPressed || touch.press.wasPressedThisFrame || touch.press.wasReleasedThisFrame)) return touch;
            return Mouse.current != null ? (Pointer)Mouse.current : touch;
        }

        public void Update(RunSimulation sim, bool riding, float dt)
        {
            Pressed = false;
            var gesture = Gesture.None;
            var pointer = ActivePointer();
            if (pointer != null)
            {
                bool down = pointer.press.isPressed;
                Pressed = pointer.press.wasPressedThisFrame;
                Vector2 at = pointer.position.ReadValue();
                if (Pressed)
                {
                    _caught = Catch != null && Catch(at);
                    if (_caught) { Pressed = false; _gestures.Reset(); }
                }
                float width = Mathf.Min(Screen.width, Screen.height);
                if (!_caught)
                {
                    // A very quick tap can start and end inside one frame.
                    if (Pressed && !down) _gestures.Update(true, at, Time.unscaledTime, width);
                    gesture = _gestures.Update(down, at, Time.unscaledTime, width);
                }
                else if (!down) _caught = false;
            }
            var keys = Keyboard.current;
            Back = keys != null && keys.escapeKey.wasPressedThisFrame;
            if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) Pressed = true;
            if (!riding) return;

            if (sim.Gliding)
            {
                sim.TargetX += _gestures.Move.x / FullSlopeDrag * Tuning.HalfWidth * 2f;
                sim.TargetH += _gestures.Move.y / FullHeightDrag * (Tuning.KiteHigh - Tuning.KiteLow);
            }
            else if (_gestures.Drag != 0f) sim.TargetX += _gestures.Drag / FullSlopeDrag * Tuning.HalfWidth * 2f;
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
