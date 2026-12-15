using System;

namespace Game.Vehicle.Physics
{
    /// <summary>Apply to fresh driver input before each solver step on a requested descent.</summary>
    public static class DescentHold
    {
        public static DriverInput Apply(DriverInput input, VehicleModel truck, bool requested)
        {
            if (!requested || input.Selector != GearSelector.Drive || input.ManualMode ||
                input.ShiftUp || input.ShiftDown || input.ParkingBrake || input.Throttle > 0 ||
                input.RetarderLever < 1 || !truck.EnduranceBrakesEnabled || !truck.Engine.HasEngineBrake)
                return input;

            var amt = truck.Amt;
            // Keep automatic prediction and mandatory upshifts near the braking ceiling.
            // ManualDrive alone protects only against stall. Never interrupt a shift in progress.
            double ceiling = Math.Min(amt.Def.engineBrakeDownshiftRpm, amt.Def.engineBrakeUpshiftRpm);
            double rpm = truck.Engine.Rpm;
            if (amt.State == AmtState.Drive && amt.Gear > 0 &&
                rpm >= amt.Def.manualMinRpmAfterShift && rpm < ceiling)
                input.ManualMode = true;
            return input;
        }
    }
}
