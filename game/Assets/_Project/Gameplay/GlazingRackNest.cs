using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackNest
    {
        public enum Status { InvalidInput, NoSolution, Nested }

        // FirstMm is the nested length of the first rack; each later rack adds IncrementMm.
        public readonly struct Kind
        {
            public readonly string Id;
            public readonly int FirstMm, IncrementMm, Limit;

            public Kind(string id, int firstMm, int incrementMm, int limit)
            {
                Id = id;
                FirstMm = firstMm;
                IncrementMm = incrementMm;
                Limit = limit;
            }
        }

        // Minute is a simulation instant. Event order is Minute, then ordinal Id.
        public readonly struct Rack
        {
            public readonly string Id, KindId;
            public readonly long Minute;

            public Rack(string id, string kindId, long minute)
            {
                Id = id;
                KindId = kindId;
                Minute = minute;
            }
        }

        public sealed class Stack
        {
            public IReadOnlyList<string> RackIds { get; }
            public int Count { get; }
            public long LengthMm { get; }

            internal Stack(List<string> rackIds, long lengthMm)
            {
                RackIds = rackIds.AsReadOnly();
                Count = rackIds.Count;
                LengthMm = lengthMm;
            }
        }

        public sealed class Group
        {
            public readonly string KindId;
            public IReadOnlyList<Stack> Stacks { get; }
            public long LengthMm { get; }

            internal Group(string kindId, List<Stack> stacks, long lengthMm)
            {
                KindId = kindId;
                Stacks = stacks.AsReadOnly();
                LengthMm = lengthMm;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Group> Groups { get; }
            public long TotalLengthMm { get; }

            internal Result(Status state, List<Group> groups, long totalLengthMm)
            {
                State = state;
                Groups = groups.AsReadOnly();
                TotalLengthMm = totalLengthMm;
            }
        }

        private sealed class OpenGroup
        {
            public readonly Kind Kind;
            public readonly List<Stack> Stacks = new List<Stack>();
            public readonly List<string> Current = new List<string>();
            public long LengthMm;

            public OpenGroup(Kind kind)
            {
                Kind = kind;
            }
        }

        // WORKING_VALUE inputs are fictional. Empty returns nest to length 0.
        // NoSolution means valid data whose nested length exceeds rowMm.
        // One rack over Limit starts a new stack of the same kind.
        public static Result Evaluate(long rowMm, IReadOnlyList<Kind> kinds, IReadOnlyList<Rack> racks)
        {
            var empty = Empty(Status.InvalidInput);
            if (rowMm < 0 || kinds == null || racks == null)
                return empty;

            var catalog = new Dictionary<string, Kind>(StringComparer.Ordinal);
            for (int i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                if (!ValidId(kind.Id) || catalog.ContainsKey(kind.Id) ||
                    kind.FirstMm <= 0 || kind.IncrementMm <= 0 ||
                    kind.IncrementMm > kind.FirstMm || kind.Limit <= 0)
                    return empty;
                catalog.Add(kind.Id, kind);
            }

            var rackCopy = new Rack[racks.Count];
            var rackIds = new HashSet<string>(StringComparer.Ordinal);
            long previousMinute = 0;
            for (int i = 0; i < racks.Count; i++)
            {
                var rack = racks[i];
                if (!ValidId(rack.Id) || !rackIds.Add(rack.Id) ||
                    !ValidId(rack.KindId) || !catalog.ContainsKey(rack.KindId) ||
                    rack.Minute < 0)
                    return empty;
                if (i > 0 && rack.Minute < previousMinute)
                    return empty;
                previousMinute = rack.Minute;
                rackCopy[i] = rack;
            }

            Array.Sort(rackCopy, (a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            var groups = new List<OpenGroup>();
            var byKind = new Dictionary<string, OpenGroup>(StringComparer.Ordinal);
            try
            {
                foreach (var rack in rackCopy)
                {
                    if (!byKind.TryGetValue(rack.KindId, out var group))
                    {
                        group = new OpenGroup(catalog[rack.KindId]);
                        byKind.Add(rack.KindId, group);
                        groups.Add(group);
                    }

                    group.Current.Add(rack.Id);
                    if (group.Current.Count == group.Kind.Limit)
                        CloseStack(group);
                }

                foreach (var group in groups)
                    if (group.Current.Count > 0)
                        CloseStack(group);

                var packed = new List<Group>(groups.Count);
                long total = 0;
                foreach (var group in groups)
                {
                    packed.Add(new Group(group.Kind.Id, group.Stacks, group.LengthMm));
                    total = checked(total + group.LengthMm);
                }

                if (total > rowMm)
                    return new Result(Status.NoSolution, packed, total);
                return new Result(Status.Nested, packed, total);
            }
            catch (OverflowException)
            {
                return empty;
            }
        }

        static void CloseStack(OpenGroup group)
        {
            int extra = group.Current.Count - 1;
            long length = checked(group.Kind.FirstMm + (long)extra * group.Kind.IncrementMm);
            group.Stacks.Add(new Stack(new List<string>(group.Current), length));
            group.LengthMm = checked(group.LengthMm + length);
            group.Current.Clear();
        }

        static Result Empty(Status status) =>
            new Result(status, new List<Group>(), 0);

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
