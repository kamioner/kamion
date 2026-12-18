using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomCrates
    {
        public enum Action { Issue, Return }
        public enum Outcome { Complete, InvalidData, Infeasible }
        public enum Error { None, InvalidDefinitions, InvalidMove, AlreadyIssued, InDepot, WrongWorkshop }

        public readonly struct Move
        {
            public readonly string CrateId;
            public readonly string WorkshopId;
            public readonly Action Kind;
            public readonly long Minute;

            public Move(string crateId, string workshopId, Action kind, long minute)
            {
                CrateId = crateId;
                WorkshopId = workshopId;
                Kind = kind;
                Minute = minute;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public Error Reason { get; }
            public int? FailedIndex { get; }
            // Null holder means depot. Keys enumerate in ordinal order.
            public IReadOnlyDictionary<string, string> Holders { get; }

            internal Result(SortedDictionary<string, string> holders, Error reason, int? index = null)
            {
                Holders = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(holders);
                Reason = reason;
                FailedIndex = index;
                Status = reason == Error.None ? Outcome.Complete :
                    reason == Error.InvalidDefinitions || reason == Error.InvalidMove
                        ? Outcome.InvalidData : Outcome.Infeasible;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Replay stops before the first rejected move. Equal minutes preserve input order.
        public static (CargoFit.Verdict Fit, Result Ledger) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> crates,
            IReadOnlyList<string> workshops, IReadOnlyList<Move> moves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var holders = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var known = new HashSet<string>(StringComparer.Ordinal);
            if (crates == null || workshops == null || moves == null)
                return (fit, new Result(holders, Error.InvalidDefinitions));

            foreach (string id in workshops)
                if (!ValidId(id) || !known.Add(id))
                    return (fit, new Result(holders, Error.InvalidDefinitions));

            foreach (string id in crates)
            {
                if (!ValidId(id) || holders.ContainsKey(id))
                {
                    holders.Clear();
                    return (fit, new Result(holders, Error.InvalidDefinitions));
                }
                holders.Add(id, null);
            }

            long previous = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                Move move = moves[i];
                if (move.Minute < previous || !ValidId(move.CrateId) ||
                    !holders.TryGetValue(move.CrateId, out string holder) ||
                    !known.Contains(move.WorkshopId) ||
                    (move.Kind != Action.Issue && move.Kind != Action.Return))
                    return (fit, new Result(holders, Error.InvalidMove, i));

                if (move.Kind == Action.Issue)
                {
                    if (holder != null)
                        return (fit, new Result(holders, Error.AlreadyIssued, i));
                    holders[move.CrateId] = move.WorkshopId;
                }
                else
                {
                    if (holder == null)
                        return (fit, new Result(holders, Error.InDepot, i));
                    if (holder != move.WorkshopId)
                        return (fit, new Result(holders, Error.WrongWorkshop, i));
                    holders[move.CrateId] = null;
                }
                previous = move.Minute;
            }
            return (fit, new Result(holders, Error.None));
        }
    }
}
