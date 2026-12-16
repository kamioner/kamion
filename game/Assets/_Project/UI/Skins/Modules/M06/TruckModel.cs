using System;
using Game.UI.CabDisplays;
using Game.Vehicle.Physics;

namespace Game.UI.Skins.M06
{
    public enum TruckPage { Tractor, Service, Fuel, Manifest }

    // Game.Gameplay references Game.UI. Supply FuelQuote.Calculate at the host boundary.
    public delegate (double AddedLitres, decimal CostPln)? QuoteFuel(
        double capacity, double current, double requested, decimal? unitPrice);

    public sealed class TruckModel
    {
        public CabDisplayState? Cab { get; private set; }
        public CombinationModel Rig { get; private set; }
        public string Damage, Faults, Refrigeration;
        public decimal? RepairPln;
        public Action<decimal> Repair;
        public Action<double, decimal> Purchase;
        public Action Interrupt;
        public decimal? UnitPrice { get; private set; }
        public (double AddedLitres, decimal CostPln)? Quote { get; private set; }

        public string CompanyId { get; private set; }
        public decimal? AvailablePln { get; private set; }

        // Bind the new company's callbacks after sampling. Legacy vehicle-only
        // samples never remove an existing spending limit.
        public void SampleCompany(in CabDisplayState state, CombinationModel rig,
            string companyId, decimal balancePln)
        {
            bool valid = !string.IsNullOrWhiteSpace(companyId);
            decimal available = valid ? Math.Max(0m, balancePln) : 0m;
            if (!valid || CompanyId != companyId)
            {
                Purchase = null;
                Interrupt = null;
                UnitPrice = null;
                Quote = null;
            }
            else if (AvailablePln != available)
                Quote = null;

            CompanyId = valid ? companyId : null;
            AvailablePln = available;
            Sample(state, rig);
        }

        // Copy only values during driving. Price is valid for one tank reading.
        public void Sample(in CabDisplayState state, CombinationModel rig)
        {
            if (Rig != rig || !Cab.HasValue || Cab.Value.FuelLitres != state.FuelLitres ||
                Cab.Value.FuelCapacityLitres != state.FuelCapacityLitres)
                Quote = null;
            Cab = state;
            Rig = rig;
        }

        public void PrepareFuel(double requested, decimal? price, QuoteFuel calculate)
        {
            UnitPrice = price;
            Quote = null;
            if (!(price > 0) || !(requested > 0) || !Cab.HasValue || calculate == null) return;
            var state = Cab.Value;
            if (state.FuelLitres >= 0 && state.FuelLitres < state.FuelCapacityLitres)
                Quote = calculate(state.FuelCapacityLitres, state.FuelLitres, requested, price);
        }

        public string Diagnostics
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Faults)) return Faults;
                if (!Cab.HasValue) return null;
                var state = Cab.Value;
                if (state.AbsFault && state.TrailerAbsFault) return "ABS ciągnika i naczepy";
                if (state.AbsFault) return "ABS ciągnika";
                return state.TrailerAbsFault ? "ABS naczepy" : "ABS bez ostrzeżeń";
            }
        }

        public bool CanRepair => Repair != null && RepairPln >= 0 &&
            (!string.IsNullOrWhiteSpace(Faults) || Cab?.AbsFault == true || Cab?.TrailerAbsFault == true);
        public bool CanBuy => Purchase != null && Quote?.AddedLitres > 0 &&
            (!AvailablePln.HasValue || (AvailablePln.Value > 0 && Quote.Value.CostPln <= AvailablePln.Value));

        public bool ConfirmRepair()
        {
            if (!CanRepair) return false;
            decimal cost = RepairPln.Value;
            RepairPln = null;
            Repair(cost);
            return true;
        }

        public bool FinishFuel(bool buy)
        {
            if (buy && !CanBuy) return false;
            var order = Quote;
            Quote = null;
            if (buy) Purchase(order.Value.AddedLitres, order.Value.CostPln);
            else Interrupt?.Invoke();
            return true;
        }
    }
}
