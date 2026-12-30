using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>Follows the guaranteed safe path. Used by tests to prove the slope is always fair, and by the demo mode.</summary>
    public class AutoRider
    {
        public bool DoTricks, NeverJump;

        public virtual void Drive(RunSimulation sim)
        {
            foreach (var row in sim.Course.Rows)
            {
                if (sim.S > row.S + row.HalfLength + 0.6f) continue;
                sim.TargetX = row.SafeX;
                float start = row.S - row.HalfLength, v = sim.Speed;

                if (row.Kind == RowKind.Gap && sim.Grounded)
                {
                    float spare = Tuning.JumpAirTime * v - row.HalfLength * 2f;
                    if (sim.S >= start - spare * 0.5f && !NeverJump) sim.Jump();
                }
                else if (row.Kind == RowKind.LowBar && sim.Grounded && !sim.Tucked)
                {
                    if (sim.S >= start - Tuning.RiderHalfLength - v * 0.15f) sim.Tuck();
                }
                break;
            }
            if (DoTricks && !sim.Grounded && !sim.InTrick && sim.VerticalSpeed > Tuning.JumpSpeed * 0.8f) sim.Trick();
        }
    }
}
