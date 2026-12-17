namespace Game.Gameplay
{
    public static class BikeDockExchange
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }
        public enum Order { PickupFirst, DeliveryFirst }

        // All counts are whole bikes. Only a successful plan has an order and final stocks.
        public static (Outcome Status, Order? Sequence, int? StationAfter, int? TruckAfter) Plan(
            CargoFit.Feature? declared, int station, int stationCapacity,
            int truck, int truckCapacity, int pickup, int delivery)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            if (station < 0 || station > stationCapacity || truck < 0 || truck > truckCapacity ||
                pickup < 0 || delivery < 0)
                return (Outcome.InvalidInput, null, null, null);

            // Both batches must come from the original stocks, regardless of order.
            if (pickup > station || delivery > truck)
                return (Outcome.NoSolution, null, null, null);

            long stationAfter = (long)station - pickup + delivery;
            long truckAfter = (long)truck - delivery + pickup;
            if (stationAfter > stationCapacity || truckAfter > truckCapacity)
                return (Outcome.NoSolution, null, null, null);

            // The final stocks fit. Only the first receiver needs temporary space.
            Order sequence;
            if (pickup <= truckCapacity - truck)
                sequence = Order.PickupFirst;
            else if (delivery <= stationCapacity - station)
                sequence = Order.DeliveryFirst;
            else
                return (Outcome.NoSolution, null, null, null);

            return (Outcome.Success, sequence, checked((int)stationAfter), checked((int)truckAfter));
        }
    }
}
