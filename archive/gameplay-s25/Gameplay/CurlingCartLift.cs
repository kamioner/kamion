using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10009 · Winda towarowa dla wózków: dzieli kolejkę palet ze złożonymi wózkami
    // serwisowymi na maksymalne kolejne partie do windy według masy (g) i liczby miejsc.
    // Wskazuje pierwszy niemożliwy przewóz (pierwszą paletę przekraczającą limit pustej windy).
    // Kolejność kolejki jest zachowana; wejście nie jest modyfikowane.
    // Model nie operuje na czasie, długości, objętości ani walucie — masa w g, miejsca jako int > 0.
    // Parametry pochodzą z danych fikcyjnego scenariusza (WORKING_VALUE).
    public static class CurlingCartLift
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Planned }

        public enum ImpossibleReason { None, Mass, Places, MassAndPlaces }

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
            // Pierwsza w kolejce paleta przekraczająca limit pustej windy; null gdy podział wykonalny.
            public readonly string FirstImpossibleId;
            public readonly ImpossibleReason FirstImpossibleReason;

            internal Report(
                List<Batch> batches,
                string firstImpossibleId,
                ImpossibleReason firstImpossibleReason)
            {
                Batches = batches.AsReadOnly();
                BatchCount = batches.Count;
                FirstImpossibleId = firstImpossibleId;
                FirstImpossibleReason = firstImpossibleReason;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(CargoFit.Feature.Pallets, declared).
        // Unknown lub Incompatible zwraca werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolejka, niedodatnie limity, puste/nieprzycięte/duplikatowe ID ordinal,
        // niedodatnia masa lub liczba miejsc) zwracają InvalidData bez wyniku.
        // Cała kolejka jest walidowana przed zgłoszeniem Infeasible, aby błąd danych w dalszej
        // pozycji nie został zamaskowany przez wcześniejszą zbyt dużą paletę.
        // W przeciwnym razie Planned z maksymalnymi kolejnymi partiami zachowującymi kolejność.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> queue,
            int maxPlaces,
            long capacityG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (queue == null || maxPlaces <= 0 || capacityG <= 0)
                return (fit.Status, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string firstImpossibleId = null;
            ImpossibleReason firstImpossibleReason = ImpossibleReason.None;

            for (int i = 0; i < queue.Count; i++)
            {
                var pallet = queue[i];
                if (!IsValidId(pallet.Id) || !ids.Add(pallet.Id) ||
                    pallet.MassG <= 0 || pallet.Places <= 0)
                    return (fit.Status, Outcome.InvalidData, null);

                if (firstImpossibleId == null)
                {
                    // Bezpośrednie porównanie z limitem pustej windy — brak arytmetyki i ryzyka przepełnienia.
                    bool exceedsMass = pallet.MassG > capacityG;
                    bool exceedsPlaces = pallet.Places > maxPlaces;
                    if (exceedsMass || exceedsPlaces)
                    {
                        firstImpossibleId = pallet.Id;
                        firstImpossibleReason = exceedsMass && exceedsPlaces
                            ? ImpossibleReason.MassAndPlaces
                            : exceedsMass
                                ? ImpossibleReason.Mass
                                : ImpossibleReason.Places;
                    }
                }
            }

            if (firstImpossibleId != null)
            {
                return (
                    fit.Status,
                    Outcome.Infeasible,
                    new Report(new List<Batch>(), firstImpossibleId, firstImpossibleReason));
            }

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
                    // Niezmiennik: 0 <= usedMass <= capacityG oraz 0 <= usedPlaces <= maxPlaces,
                    // więc odejmowanie nigdy nie przepełnia nawet przy long.MaxValue / int.MaxValue.
                    if (pallet.MassG > capacityG - usedMass || pallet.Places > maxPlaces - usedPlaces)
                        break;

                    group.Add(pallet.Id);
                    checked
                    {
                        usedMass += pallet.MassG;
                        usedPlaces += pallet.Places;
                    }
                    next++;
                }

                batches.Add(new Batch(group, usedMass, usedPlaces));
            }

            return (fit.Status, Outcome.Planned, new Report(batches, null, ImpossibleReason.None));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
