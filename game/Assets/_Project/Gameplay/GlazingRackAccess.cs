using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackAccess
    {
        public readonly struct Package
        {
            public readonly string Id;
            public readonly string StopId;

            public Package(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public enum Status { InvalidInput, NoSolution, Success }

        public sealed class Result
        {
            public Status Outcome { get; }
            public IReadOnlyList<string> RemoveIds { get; }
            public IReadOnlyList<string> RestoreIds { get; }

            internal Result(Status outcome, string[] remove, string[] restore)
            {
                Outcome = outcome;
                RemoveIds = Array.AsReadOnly(remove);
                RestoreIds = Array.AsReadOnly(restore);
            }
        }

        static Result Empty(Status status) =>
            new Result(status, Array.Empty<string>(), Array.Empty<string>());

        /// <summary>Stos od zewnątrz. Brak pakietów punktu oznacza NoSolution.</summary>
        public static Result Plan(Package[] outsideFirst, string stopId)
        {
            if (outsideFirst == null || string.IsNullOrWhiteSpace(stopId))
                return Empty(Status.InvalidInput);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int prefix = 0;
            int deliveries = 0;
            for (int i = 0; i < outsideFirst.Length; i++)
            {
                Package item = outsideFirst[i];
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.StopId)
                    || !seen.Add(item.Id))
                    return Empty(Status.InvalidInput);

                if (item.StopId == stopId)
                {
                    prefix = i + 1;
                    deliveries++;
                }
            }

            if (prefix == 0)
                return Empty(Status.NoSolution);

            // Najgłębszy pakiet punktu wyznacza konieczny i wystarczający prefiks.
            var remove = new string[prefix];
            var restore = new string[prefix - deliveries];
            int next = restore.Length;
            for (int i = 0; i < prefix; i++)
            {
                Package item = outsideFirst[i];
                remove[i] = item.Id;
                if (item.StopId != stopId)
                    restore[--next] = item.Id;
            }

            return new Result(Status.Success, remove, restore);
        }
    }
}
