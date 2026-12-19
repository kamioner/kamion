using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9901 · Pary kijów jednej długości: według dokładnej długości w mm zestawia
    // lewy i prawy kij w pary, zwracając maksimum par oraz reszty każdej strony
    // dla każdej długości i łącznie. Nigdy nie łączy kijów różnych długości, nawet
    // przy niedoborze jednej sztuki. Kolejność zdarzeń na wejściu jest zachowana
    // przy rozliczeniu partii pozostałych bez pary. Wejście nie jest modyfikowane.
    public static class FloorballStickPairs
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Complete
        }

        public enum Side
        {
            Left,
            Right
        }

        public readonly struct StickLot
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly Side Side;
            public readonly long Quantity;

            public StickLot(string id, int lengthMm, Side side, long quantity)
            {
                Id = id;
                LengthMm = lengthMm;
                Side = side;
                Quantity = quantity;
            }
        }

        public readonly struct LengthBalance
        {
            public readonly int LengthMm;
            public readonly long LeftTotal;
            public readonly long RightTotal;
            public readonly long Pairs;
            public readonly long LeftRemaining;
            public readonly long RightRemaining;

            internal LengthBalance(
                int lengthMm,
                long leftTotal,
                long rightTotal,
                long pairs,
                long leftRemaining,
                long rightRemaining)
            {
                LengthMm = lengthMm;
                LeftTotal = leftTotal;
                RightTotal = rightTotal;
                Pairs = pairs;
                LeftRemaining = leftRemaining;
                RightRemaining = rightRemaining;
            }
        }

        public readonly struct UnpairedLot
        {
            public readonly string LotId;
            public readonly int LengthMm;
            public readonly Side Side;
            public readonly long Quantity;

            internal UnpairedLot(string lotId, int lengthMm, Side side, long quantity)
            {
                LotId = lotId;
                LengthMm = lengthMm;
                Side = side;
                Quantity = quantity;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<LengthBalance> ByLength;
            public readonly IReadOnlyList<UnpairedLot> UnpairedLots;
            public readonly long TotalPairs;
            public readonly long TotalLeftRemaining;
            public readonly long TotalRightRemaining;
            public readonly bool HasUnpaired;

            internal Report(
                List<LengthBalance> byLength,
                List<UnpairedLot> unpairedLots,
                long totalPairs,
                long totalLeftRemaining,
                long totalRightRemaining)
            {
                ByLength = byLength.AsReadOnly();
                UnpairedLots = unpairedLots.AsReadOnly();
                TotalPairs = totalPairs;
                TotalLeftRemaining = totalLeftRemaining;
                TotalRightRemaining = totalRightRemaining;
                HasUnpaired = totalLeftRemaining > 0L || totalRightRemaining > 0L;
            }
        }

        private sealed class LengthAccumulator
        {
            public long LeftTotal;
            public long RightTotal;
            public long Pairs;
            public long LeftRemaining;
            public long RightRemaining;
            public long LeftToPair;
            public long RightToPair;
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // InvalidData (Output = null): lista null, błędne/duplikatowe ID (ordinal),
        // długość <= 0 mm, nieprawidłowa strona, ujemna ilość lub przepełnienie long.
        // Infeasible (Output != null): poprawne dane, ale co najmniej jeden kij
        // pozostał bez pary w obrębie swojej długości.
        // Complete (Output != null): wszystkie kije dobrano w pary (także dla pustej listy).
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<StickLot> lots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (lots == null)
                return (fit.Status, Outcome.InvalidData, null);

            var seenIds = new HashSet<string>(lots.Count, StringComparer.Ordinal);
            var byLengthMap = new Dictionary<int, LengthAccumulator>();

            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                if (!IsValidId(lot.Id) || !seenIds.Add(lot.Id) ||
                    lot.LengthMm <= 0 ||
                    (lot.Side != Side.Left && lot.Side != Side.Right) ||
                    lot.Quantity < 0L)
                {
                    return (fit.Status, Outcome.InvalidData, null);
                }

                if (!byLengthMap.TryGetValue(lot.LengthMm, out var acc))
                {
                    acc = new LengthAccumulator();
                    byLengthMap.Add(lot.LengthMm, acc);
                }

                if (lot.Side == Side.Left)
                {
                    if (!TryAdd(acc.LeftTotal, lot.Quantity, out long nextLeft))
                        return (fit.Status, Outcome.InvalidData, null);
                    acc.LeftTotal = nextLeft;
                }
                else
                {
                    if (!TryAdd(acc.RightTotal, lot.Quantity, out long nextRight))
                        return (fit.Status, Outcome.InvalidData, null);
                    acc.RightTotal = nextRight;
                }
            }

            var lengthKeys = new List<int>(byLengthMap.Keys);
            lengthKeys.Sort();

            var balances = new List<LengthBalance>(lengthKeys.Count);
            long totalPairs = 0L;
            long totalLeftRemaining = 0L;
            long totalRightRemaining = 0L;

            for (int i = 0; i < lengthKeys.Count; i++)
            {
                int lengthMm = lengthKeys[i];
                var acc = byLengthMap[lengthMm];
                long pairs = acc.LeftTotal < acc.RightTotal ? acc.LeftTotal : acc.RightTotal;
                long leftRemaining = acc.LeftTotal - pairs;
                long rightRemaining = acc.RightTotal - pairs;

                if (!TryAdd(totalPairs, pairs, out totalPairs) ||
                    !TryAdd(totalLeftRemaining, leftRemaining, out totalLeftRemaining) ||
                    !TryAdd(totalRightRemaining, rightRemaining, out totalRightRemaining))
                {
                    return (fit.Status, Outcome.InvalidData, null);
                }

                acc.Pairs = pairs;
                acc.LeftRemaining = leftRemaining;
                acc.RightRemaining = rightRemaining;
                acc.LeftToPair = pairs;
                acc.RightToPair = pairs;

                balances.Add(new LengthBalance(
                    lengthMm,
                    acc.LeftTotal,
                    acc.RightTotal,
                    pairs,
                    leftRemaining,
                    rightRemaining));
            }

            // Zachowanie kolejności zdarzeń z wejścia: wcześniejsze partie parujemy jako pierwsze,
            // więc niesparowane reszty zostają na późniejszych partiach danej długości i strony.
            var unpairedLots = new List<UnpairedLot>();
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                if (lot.Quantity == 0L)
                    continue;

                var acc = byLengthMap[lot.LengthMm];
                if (lot.Side == Side.Left)
                {
                    long used = lot.Quantity < acc.LeftToPair ? lot.Quantity : acc.LeftToPair;
                    acc.LeftToPair -= used;
                    long leftover = lot.Quantity - used;
                    if (leftover > 0L)
                        unpairedLots.Add(new UnpairedLot(lot.Id, lot.LengthMm, Side.Left, leftover));
                }
                else
                {
                    long used = lot.Quantity < acc.RightToPair ? lot.Quantity : acc.RightToPair;
                    acc.RightToPair -= used;
                    long leftover = lot.Quantity - used;
                    if (leftover > 0L)
                        unpairedLots.Add(new UnpairedLot(lot.Id, lot.LengthMm, Side.Right, leftover));
                }
            }

            var report = new Report(balances, unpairedLots, totalPairs, totalLeftRemaining, totalRightRemaining);
            var status = report.HasUnpaired ? Outcome.Infeasible : Outcome.Complete;
            return (fit.Status, status, report);
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static bool TryAdd(long current, long addend, out long result)
        {
            if (addend > long.MaxValue - current)
            {
                result = 0L;
                return false;
            }

            result = current + addend;
            return true;
        }
    }
}
