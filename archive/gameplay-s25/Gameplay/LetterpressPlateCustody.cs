using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class LetterpressPlateCustody
    {
        public enum Outcome { NoPlan, InvalidData, WrongHolder, Completed }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based transfer index, or -1 if no transfer failed.
            public int ErrorIndex { get; }
            // Only a completed replay or a wrong sender yields a custody snapshot.
            public IReadOnlyDictionary<string, string> Holders { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int index = -1,
                SortedDictionary<string, string> holders = null)
            {
                Fit = fit;
                Status = status;
                ErrorIndex = index;
                Holders = holders == null ? null : new ReadOnlyDictionary<string, string>(holders);
            }
        }

        public static Result Replay(CargoFit.Feature? declared,
            IReadOnlyList<(string PlateId, string HolderId)> initial,
            IReadOnlyList<(string PlateId, string SenderId, string RecipientId)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NoPlan);
            if (initial == null || transfers == null)
                return new Result(fit, Outcome.InvalidData);

            var holders = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (plate, holder) in initial)
            {
                if (string.IsNullOrWhiteSpace(plate) || string.IsNullOrWhiteSpace(holder)
                    || holders.ContainsKey(plate))
                    return new Result(fit, Outcome.InvalidData);
                holders.Add(plate, holder);
            }

            for (int i = 0; i < transfers.Count; i++)
            {
                var (plate, sender, recipient) = transfers[i];
                if (string.IsNullOrWhiteSpace(plate) || string.IsNullOrWhiteSpace(sender)
                    || string.IsNullOrWhiteSpace(recipient) || !holders.TryGetValue(plate, out var current))
                    return new Result(fit, Outcome.InvalidData, i);
                if (current != sender)
                    return new Result(fit, Outcome.WrongHolder, i, holders);
                holders[plate] = recipient;
            }
            return new Result(fit, Outcome.Completed, holders: holders);
        }
    }
}
