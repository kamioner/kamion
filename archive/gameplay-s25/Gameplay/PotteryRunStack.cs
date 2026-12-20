using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9504: wysokość stojaka na tace. Wszystkie wysokości w mm.
    // Najdłuższy kolejny fragment od początku listy tac mieszczący się nad podstawą
    // pod limitem wysokości. Dystanse tylko między poziomami (przy k tacach jest ich
    // k-1; przed pierwszą tacą dystansu nie ma). Za wysoka taca kończy fragment —
    // nie jest pomijana na rzecz niższej za nią.
    public static class PotteryRunStack
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Stacked }

        // Taca na jednym poziomie stojaka. Id unikalne w liście (ordinal).
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly long HeightMm;

            public Tray(string id, long heightMm)
            {
                Id = id;
                HeightMm = heightMm;
            }
        }

        // Pierwsza odrzucona taca: pierwsza z kolei, która już się nie mieści.
        public readonly struct RejectedTray
        {
            public readonly int Index; // pozycja na liście wejściowej (od 0)
            public readonly string Id;
            public readonly long HeightMm;

            internal RejectedTray(int index, string id, long heightMm)
            {
                Index = index;
                Id = id;
                HeightMm = heightMm;
            }
        }

        public sealed class StackResult
        {
            public readonly IReadOnlyList<string> AcceptedIds; // przyjęte tace, kolejność wejściowa
            public readonly long UsedHeightMm;  // podstawa + tace + dystanse między poziomami
            public readonly long SlackMm;       // pozostały luz = limit - UsedHeightMm (>= 0)
            public readonly RejectedTray? FirstRejected; // null, gdy wszystkie tace się zmieściły

            internal StackResult(List<string> acceptedIds, long usedHeightMm, long slackMm, RejectedTray? firstRejected)
            {
                AcceptedIds = acceptedIds.AsReadOnly();
                UsedHeightMm = usedHeightMm;
                SlackMm = slackMm;
                FirstRejected = firstRejected;
            }
        }

        // Przy Unknown/Incompatible zwracany jest sam werdykt bez wyniku. Błędne dane
        // (zakresy, przepełnienia, duplikaty definicji ID) to InvalidData, niezależne
        // od niewykonalności: sama podstawa ponad limitem (base > limit) to Infeasible.
        // Wejście nie jest modyfikowane.
        public static (CargoFit.Verdict Fit, Outcome Status, StackResult Result) Compute(
            CargoFit.Feature? declared,
            long baseHeightMm,
            long heightLimitMm,
            long spacerMm,
            IReadOnlyList<Tray> trays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (trays == null || baseHeightMm < 0 || heightLimitMm <= 0 || spacerMm < 0)
                return (fit, Outcome.InvalidData, null);

            if (baseHeightMm > heightLimitMm)
                return (fit, Outcome.Infeasible, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Tray tray in trays)
            {
                if (string.IsNullOrWhiteSpace(tray.Id) || !seen.Add(tray.Id) || tray.HeightMm <= 0)
                    return (fit, Outcome.InvalidData, null);
            }

            long used = baseHeightMm;
            var accepted = new List<string>(trays.Count);
            RejectedTray? firstRejected = null;
            for (int i = 0; i < trays.Count; i++)
            {
                Tray tray = trays[i];
                long gap = i == 0 ? 0 : spacerMm; // dystans tylko między poziomami
                long candidate;
                try
                {
                    candidate = checked(used + gap + tray.HeightMm);
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }

                if (candidate > heightLimitMm)
                {
                    firstRejected = new RejectedTray(i, tray.Id, tray.HeightMm);
                    break;
                }

                used = candidate;
                accepted.Add(tray.Id);
            }

            return (fit, Outcome.Stacked, new StackResult(accepted, used, heightLimitMm - used, firstRejected));
        }
    }
}
