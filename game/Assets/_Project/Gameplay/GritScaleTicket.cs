using System;

namespace Game.Gameplay
{
    public static class GritScaleTicket
    {
        public enum Decision { Unknown, Incompatible, InvalidInput, NoSolution, Ready, Add, Remove }

        public readonly struct Result
        {
            public readonly Decision Status;
            public readonly int? NetKg;
            public readonly int? MinNetKg;
            public readonly int? MaxNetKg;
            // Positive adds material, negative removes it. Null means no plan.
            public readonly int? AdjustmentKg;

            internal Result(Decision status, int? net = null, int? min = null,
                int? max = null, int? adjustment = null)
            {
                Status = status;
                NetKg = net;
                MinNetKg = min;
                MaxNetKg = max;
                AdjustmentKg = adjustment;
            }
        }

        public static Result Evaluate(string ticketId, CargoFit.Feature? declared,
            int tareKg, int grossKg, int targetKg, int toleranceKg, int grossLimitKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Decision.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Decision.Incompatible);

            if (string.IsNullOrWhiteSpace(ticketId) || tareKg < 0 || grossKg < tareKg ||
                targetKg < 0 || toleranceKg < 0 || grossLimitKg < 0)
                return new Result(Decision.InvalidInput);

            int net = grossKg - tareKg;
            int min = Math.Max(0, targetKg - toleranceKg);
            // Widen before adding. The gross limit bounds the result to Int32.
            int max = checked((int)Math.Min((long)targetKg + toleranceKg, grossLimitKg - tareKg));
            if (min > max) return new Result(Decision.NoSolution, net);

            if (net < min) return new Result(Decision.Add, net, min, max, min - net);
            if (net > max) return new Result(Decision.Remove, net, min, max, max - net);
            return new Result(Decision.Ready, net, min, max, 0);
        }
    }
}
