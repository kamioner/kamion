using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class JudoTatamiDensity
    {
        public readonly struct Area
        {
            public readonly string Id;
            public readonly int Required, MinMm, MaxMm, MinKgM3, MaxKgM3;

            public Area(string id, int required, int minMm, int maxMm, int minKgM3, int maxKgM3)
            {
                Id = id;
                Required = required;
                MinMm = minMm;
                MaxMm = maxMm;
                MinKgM3 = minKgM3;
                MaxKgM3 = maxKgM3;
            }

            internal bool Accepts(Mat mat) =>
                mat.ThicknessMm >= MinMm && mat.ThicknessMm <= MaxMm &&
                mat.DensityKgM3 >= MinKgM3 && mat.DensityKgM3 <= MaxKgM3;
        }

        public readonly struct Mat
        {
            public readonly string Id;
            public readonly int ThicknessMm, DensityKgM3;
            public readonly bool Damaged;

            public Mat(string id, int thicknessMm, int densityKgM3, bool damaged = false)
            {
                Id = id;
                ThicknessMm = thicknessMm;
                DensityKgM3 = densityKgM3;
                Damaged = damaged;
            }
        }

        public enum Status { Blocked, InvalidData, Infeasible, Covered }

        public sealed class Allocation
        {
            public string AreaId { get; }
            public int Missing { get; }
            public IReadOnlyList<string> Assigned { get; }
            public IReadOnlyList<string> Damaged { get; }
            public IReadOnlyList<string> OutOfRange { get; }

            internal Allocation(Area area, Mat[] stock, int[] owner, int index)
            {
                AreaId = area.Id;
                var assigned = new List<string>();
                var damaged = new List<string>();
                var outside = new List<string>();
                for (int i = 0; i < stock.Length; i++)
                {
                    Mat mat = stock[i];
                    if (mat.Damaged) damaged.Add(mat.Id);
                    else if (!area.Accepts(mat)) outside.Add(mat.Id);
                    else if (owner[i] == index) assigned.Add(mat.Id);
                }
                Assigned = assigned.AsReadOnly();
                Damaged = damaged.AsReadOnly();
                OutOfRange = outside.AsReadOnly();
                Missing = checked(area.Required - assigned.Count);
            }
        }

        public static (CargoFit.Verdict Verdict, Status State, IReadOnlyList<Allocation> Results)
            Allocate(CargoFit.Feature? declared, IReadOnlyList<Area> areas, IReadOnlyList<Mat> mats)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, Status.Blocked, null);
            if (areas == null || areas.Count == 0 || mats == null)
                return (verdict, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var area in areas)
                if (string.IsNullOrWhiteSpace(area.Id) || !ids.Add(area.Id) || area.Required < 0 ||
                    area.MinMm <= 0 || area.MaxMm < area.MinMm ||
                    area.MinKgM3 <= 0 || area.MaxKgM3 < area.MinKgM3)
                    return (verdict, Status.InvalidData, null);

            ids.Clear();
            foreach (var mat in mats)
                if (string.IsNullOrWhiteSpace(mat.Id) || !ids.Add(mat.Id) ||
                    mat.ThicknessMm <= 0 || mat.DensityKgM3 <= 0)
                    return (verdict, Status.InvalidData, null);

            var fields = areas.OrderBy(a => a.Id, StringComparer.Ordinal).ToArray();
            var stock = mats.OrderBy(m => m.Id, StringComparer.Ordinal).ToArray();
            var owner = new int[stock.Length];
            Array.Fill(owner, -1);
            var via = new int[fields.Length];
            var predecessor = new int[fields.Length];
            var queue = new Queue<int>();
            var state = Status.Covered;
            for (int i = 0; i < fields.Length; i++)
            {
                // Never expand demand into slots. Only successful assignments consume a unit.
                for (int left = fields[i].Required; left > 0; left--)
                    if (!TryAdd(i))
                    {
                        state = Status.Infeasible;
                        break;
                    }
            }

            var results = new Allocation[fields.Length];
            for (int i = 0; i < fields.Length; i++)
                results[i] = new Allocation(fields[i], stock, owner, i);
            return (verdict, state, Array.AsReadOnly(results));

            // Breadth-first augmenting path. Prefer free mats before moving existing ones.
            bool TryAdd(int start)
            {
                Array.Fill(via, -1);
                queue.Clear();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int field = queue.Dequeue();
                    for (int j = 0; j < stock.Length; j++)
                    {
                        if (stock[j].Damaged || !fields[field].Accepts(stock[j])) continue;
                        int next = owner[j];
                        if (next < 0)
                        {
                            owner[j] = field;
                            while (field != start)
                            {
                                int previous = via[field];
                                field = predecessor[field];
                                owner[previous] = field;
                            }
                            return true;
                        }
                        if (next == start || via[next] >= 0) continue;
                        via[next] = j;
                        predecessor[next] = field;
                        queue.Enqueue(next);
                    }
                }
                return false;
            }
        }
    }
}
