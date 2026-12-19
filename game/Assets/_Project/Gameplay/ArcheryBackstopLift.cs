using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10208 · Siatki ochronne do windy: dzieli kolejkę palet ze zwiniętymi siatkami
    // przechwytującymi na maksymalne kolejne partie do windy według masy (g) i liczby
    // miejsc. Wskazuje pierwszą niemożliwą paletę (taka, która sama przekracza limit
    // pustej windy). Kolejność kolejki jest zachowana; wejście nie jest modyfikowane.
    // Czas nie występuje w tym modelu; masa w g, miejsca jako liczby całkowite dodatnie.
    public static class ArcheryBackstopLift
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Planned }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly int Places;

            public Pallet(string id, long massG, int places)
            {
                Id = id;
                MassG = massG;
                Places = places;
            }
        }

        public sealed class Batch
        {
            public readonly IReadOnlyList<string> PalletIds;
            public readonly long TotalMassG;
            public readonly int TotalPlaces;

            internal Batch(List<string> palletIds, long totalMassG, int totalPlaces)
            {
                PalletIds = palletIds.AsReadOnly();
                TotalMassG = totalMassG;
                TotalPlaces = totalPlaces;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<Batch> Batches;
            public readonly int BatchCount;
            // Pierwsza paleta przekraczająca limit pustej windy; null gdy podział możliwy.
            public readonly string FirstImpossibleId;

            internal Report(List<Batch> batches, string firstImpossibleId)
            {
                Batches = batches.AsReadOnly();
                BatchCount = batches.Count;
                FirstImpossibleId = firstImpossibleId;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolejka, niedodatnie limity, puste/błędne/duplikatowe ID,
        // niedodatnia masa lub liczba miejsc) dają InvalidData bez wyniku.
        // Paleta o masie > capacityG lub miejscach > maxPlaces jest niemożliwa sama w sobie:
        // pierwsza taka w kolejności daje Infeasible z FirstImpossibleId i pustymi partiami.
        // W przeciwnym razie Planned z maksymalnymi kolejnymi partiami zachowującymi kolejność.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, int maxPlaces, long capacityG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (queue == null || maxPlaces <= 0 || capacityG <= 0)
                return (fit.Status, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string impossible = null;
            for (int i = 0; i < queue.Count; i++)
            {
                var pallet = queue[i];
                if (!IsValidId(pallet.Id) || !ids.Add(pallet.Id) ||
                    pallet.MassG <= 0 || pallet.Places <= 0)
                    return (fit.Status, Outcome.InvalidData, null);

                // Limit pustej windy: porównanie bezpośrednie, bez sumowania (bez przepełnień).
                if (impossible == null && (pallet.MassG > capacityG || pallet.Places > maxPlaces))
                    impossible = pallet.Id;
            }

            if (impossible != null)
                return (fit.Status, Outcome.Infeasible, new Report(new List<Batch>(), impossible));

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                var group = new List<string>();
                long usedMass = 0L;
                int usedPlaces = 0;
                while (next < queue.Count)
                {
                    var pallet = queue[next];
                    // Formy odejmowania: usedMass <= capacityG i usedPlaces <= maxPlaces,
                    // więc odejmowanie nigdy nie przepełnia nawet przy long/int.MaxValue.
                    if (pallet.MassG > capacityG - usedMass || pallet.Places > maxPlaces - usedPlaces)
                        break;

                    group.Add(pallet.Id);
                    usedMass += pallet.MassG;
                    usedPlaces += pallet.Places;
                    next++;
                }
                batches.Add(new Batch(group, usedMass, usedPlaces));
            }

            return (fit.Status, Outcome.Planned, new Report(batches, null));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
