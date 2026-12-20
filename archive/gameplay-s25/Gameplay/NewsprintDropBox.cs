using System;

namespace Game.Gameplay
{
    public static class NewsprintDropBox
    {
        public enum Decision { InvalidData, NoConsent, PointMismatch, InsufficientSpace, Deposited }

        public readonly struct Result
        {
            public CargoFit.Verdict Status { get; }
            public Decision? Outcome { get; }
            public int Deposited { get; }
            public int Returned { get; }

            internal Result(CargoFit.Verdict status, Decision? outcome = null, int batch = 0)
            {
                Status = status;
                Outcome = outcome;
                Deposited = outcome == Decision.Deposited ? batch : 0;
                Returned = batch - Deposited;
            }
        }

        // Jedno zdarzenie. Kolejna dostawa do tego samego punktu podaje aktualną zajętość.
        public static Result Check(CargoFit.Feature? declared, bool consent, string pointId,
            string boxPointId, int capacity, int occupied, int batch)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status);

            if (string.IsNullOrWhiteSpace(pointId) || string.IsNullOrWhiteSpace(boxPointId) ||
                capacity < 0 || occupied < 0 || occupied > capacity || batch <= 0)
                return new Result(status, Decision.InvalidData);

            if (!consent)
                return new Result(status, Decision.NoConsent, batch);
            if (!string.Equals(pointId, boxPointId, StringComparison.Ordinal))
                return new Result(status, Decision.PointMismatch, batch);
            if (batch > capacity - occupied)
                return new Result(status, Decision.InsufficientSpace, batch);

            return new Result(status, Decision.Deposited, batch);
        }
    }
}
