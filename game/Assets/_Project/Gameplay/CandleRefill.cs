using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CandleRefill
    {
        public enum Kind { Delivery, Sale }

        public readonly struct Stand
        {
            public readonly string Id;
            public readonly long InitialUnits;

            public Stand(string id, long initialUnits)
            {
                Id = id;
                InitialUnits = initialUnits;
            }
        }

        public readonly struct Movement
        {
            public readonly string StandId;
            public readonly long Minute;
            public readonly Kind Type;
            public readonly long Units;

            public Movement(string standId, long minute, Kind type, long units)
            {
                StandId = standId;
                Minute = minute;
                Type = type;
                Units = units;
            }
        }

        public sealed class Balance
        {
            public string Id { get; }
            public long RemainingUnits { get; private set; }
            public long LostUnits { get; private set; }
            public long? FirstLossMinute { get; private set; }

            internal Balance(Stand stand)
            {
                Id = stand.Id;
                RemainingUnits = stand.InitialUnits;
            }

            internal void Apply(Movement movement)
            {
                if (movement.Type == Kind.Delivery)
                {
                    RemainingUnits = checked(RemainingUnits + movement.Units);
                    return;
                }

                long sold = Math.Min(RemainingUnits, movement.Units);
                RemainingUnits -= sold;
                if (sold == movement.Units) return;

                FirstLossMinute ??= movement.Minute;
                LostUnits = checked(LostUnits + (movement.Units - sold));
            }
        }

        // Null ranking means cargo was not approved. A valid course can have no losses.
        // Invalid course data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Balance> Ranking) Rank(
            CargoFit.Feature? declared, IReadOnlyList<Stand> stands, IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stands == null) throw new ArgumentNullException(nameof(stands));
            if (movements == null) throw new ArgumentNullException(nameof(movements));

            var balances = new Dictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var stand in stands)
            {
                if (string.IsNullOrWhiteSpace(stand.Id) || stand.InitialUnits < 0 ||
                    !balances.TryAdd(stand.Id, new Balance(stand)))
                    throw new ArgumentException("Invalid or duplicate stand.", nameof(stands));
            }

            // Stable ordering preserves input order within each phase of a minute.
            foreach (var m in movements.OrderBy(e => e.Minute).ThenBy(e => e.Type))
            {
                if (string.IsNullOrWhiteSpace(m.StandId) || m.Minute < 0 || m.Units <= 0 ||
                    (m.Type != Kind.Delivery && m.Type != Kind.Sale) ||
                    !balances.TryGetValue(m.StandId, out var balance))
                    throw new ArgumentException("Invalid movement or unknown stand.", nameof(movements));

                balance.Apply(m);
            }

            var ranking = balances.Values.OrderBy(b => !b.FirstLossMinute.HasValue)
                .ThenBy(b => b.FirstLossMinute)
                .ThenBy(b => b.Id, StringComparer.Ordinal).ToArray();
            return (fit.Status, ranking);
        }
    }
}
