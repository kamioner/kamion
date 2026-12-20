using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PetanqueJackSets
    {
        public readonly struct Lot
        {
            public readonly string Id, DiameterCode, Surface, ClassId;
            public readonly long Boules, WoodenJacks;

            public Lot(string id, string diameterCode, string surface, string classId,
                long boules, long woodenJacks)
            {
                Id = id;
                DiameterCode = diameterCode;
                Surface = surface;
                ClassId = classId;
                Boules = boules;
                WoodenJacks = woodenJacks;
            }
        }

        public enum Outcome { Blocked, InvalidData, NoCompleteSet, Complete }

        public sealed class Result
        {
            public long TotalSets { get; }
            public IReadOnlyList<(string DiameterCode, string Surface, string ClassId,
                long Sets, long BoulesLeft, long JacksLeft)> Groups { get; }

            internal Result(long total, List<(string, string, string, long, long, long)> groups)
            {
                TotalSets = total;
                Groups = groups.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Result Value) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (lots == null || lots.Any(l => string.IsNullOrWhiteSpace(l.Id) || !ids.Add(l.Id)
                || string.IsNullOrWhiteSpace(l.DiameterCode) || string.IsNullOrWhiteSpace(l.Surface)
                || string.IsNullOrWhiteSpace(l.ClassId) || l.Boules < 0 || l.WoodenJacks < 0))
                return (fit, Outcome.InvalidData, null);

            var groups = lots.GroupBy(l => (l.DiameterCode, l.Surface, l.ClassId))
                .OrderBy(g => g.Key.DiameterCode, StringComparer.Ordinal)
                .ThenBy(g => g.Key.Surface, StringComparer.Ordinal)
                .ThenBy(g => g.Key.ClassId, StringComparer.Ordinal);

            var rows = new List<(string, string, string, long, long, long)>();
            long total = 0;
            try
            {
                foreach (var group in groups)
                {
                    long boules = group.Sum(l => l.Boules);
                    long jacks = group.Sum(l => l.WoodenJacks);
                    long sets = Math.Min(boules / 3, jacks);
                    total = checked(total + sets);
                    var key = group.Key;
                    rows.Add((key.DiameterCode, key.Surface, key.ClassId,
                        sets, boules - sets * 3, jacks - sets));
                }
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }

            return (fit, total == 0 ? Outcome.NoCompleteSet : Outcome.Complete,
                new Result(total, rows));
        }
    }
}
