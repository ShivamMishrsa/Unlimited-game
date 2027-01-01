using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>Follows the guaranteed safe path. Used by tests to prove the slope is always fair, and by the demo mode.</summary>
    public class AutoRider
    {
        bool _done;
        public bool DoTricks, NeverJump;
        /// <summary>Seconds until it answers to something sudden. It never knows more than a player can see.</summary>
        public float Reaction = 0.3f;

        public virtual void Drive(RunSimulation sim)
        {
            foreach (var row in sim.Course.Rows)
            {
                if (sim.S > row.S + row.HalfLength + 0.6f) continue;
                if (row.WakeS > 0f && sim.S < row.WakeS + sim.Speed * Reaction)
                {
                    if (sim.Gliding) sim.TargetH = Tuning.KiteCruise;
                    _done = false;
                    break;
                }
                sim.TargetX = row.SafeX;
                float start = row.S - row.HalfLength, v = sim.Speed;

                if (sim.Gliding)
                {
                    bool soon = sim.S >= start - v * 0.5f && sim.S < start;
                    if (row.Kind == RowKind.Wall && soon && !_done) { sim.Jump(); _done = true; }
                    if (row.Kind == RowKind.LowBar && soon && !_done) { sim.Tuck(); _done = true; }
                    if (!soon) _done = false;
                    // Back to the coins after a wall or an arch.
                    if (row.Kind != RowKind.Wall && row.Kind != RowKind.LowBar) sim.TargetH = Tuning.KiteCruise;
                }
                else if (row.Kind == RowKind.Gap && sim.Grounded)
                {
                    float spare = RideFeel.Of(sim.Ride).JumpAirTime * v - row.HalfLength * 2f;
                    if (sim.S >= start - spare * 0.5f && !NeverJump) sim.Jump();
                }
                else if (row.Kind == RowKind.LowBar && sim.Grounded && !sim.Tucked)
                {
                    if (sim.S >= start - Tuning.RiderHalfLength - v * 0.15f) sim.Tuck();
                }
                break;
            }
            if (DoTricks && !sim.Grounded && !sim.InTrick && sim.VerticalSpeed > 7f) sim.Trick();
        }
    }
}
