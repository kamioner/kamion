using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferHandover
    {
        public readonly struct Transfer
        {
            public readonly string From;
            public readonly string To;
            public readonly long Minute;

            public Transfer(string from, string to, long minute)
            {
                From = from;
                To = to;
                Minute = minute;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidInput, Broken, Complete }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string LastConfirmed;
            // Zero-based. Only Broken identifies a specific event.
            public readonly int? FirstBreakIndex;

            internal Result(Status state, string lastConfirmed = null, int? firstBreakIndex = null)
            {
                State = state;
                LastConfirmed = lastConfirmed;
                FirstBreakIndex = firstBreakIndex;
            }
        }

        // Events in the same simulation minute retain their supplied order.
        public static Result Check(CargoFit.Feature? declared, string initialCustodian,
            IReadOnlyList<Transfer> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (string.IsNullOrWhiteSpace(initialCustodian) || events == null)
                return new Result(Status.InvalidInput);

            string current = initialCustodian;
            long previousMinute = 0;
            var ids = StringComparer.Ordinal;
            for (int i = 0; i < events.Count; i++)
            {
                var transfer = events[i];
                if (transfer.Minute < previousMinute ||
                    !ids.Equals(current, transfer.From) ||
                    string.IsNullOrWhiteSpace(transfer.To) ||
                    ids.Equals(current, transfer.To))
                    return new Result(Status.Broken, current, i);

                current = transfer.To;
                previousMinute = transfer.Minute;
            }

            return new Result(Status.Complete, current);
        }
    }
}
