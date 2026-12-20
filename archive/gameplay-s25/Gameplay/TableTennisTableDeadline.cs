using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9708 · Otwarcie stołów przed meczem: dla każdego stołu czas gotowości
    // z najpóźniejszego przyjazdu wymaganych palet plus czas montażu. Czas w ciągłych
    // minutach symulacji, przedziały półotwarte [od, do). Zapas do meczu to
    // MatchStartMinute - ReadyMinute; montaż kończący się dokładnie o starcie meczu
    // jest dopuszczalny (zapas 0). Jedna spóźniona wspólna paleta wpływa na wszystkie
    // korzystające z niej stoły. Wejście nie jest modyfikowane.
    public static class TableTennisTableDeadline
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Ready }

        public readonly struct Pallet
        {
            public readonly string Id;

            public Pallet(string id)
            {
                Id = id;
            }
        }

        // Zdarzenie przyjazdu palety w strumieniu zdarzeń; kolejność strumienia jest
        // zachowana, więc późniejsze zdarzenie dla tej samej palety nadpisuje wcześniejsze.
        public readonly struct Arrival
        {
            public readonly string PalletId;
            public readonly long Minute;

            public Arrival(string palletId, long minute)
            {
                PalletId = palletId;
                Minute = minute;
            }
        }

        public readonly struct Table
        {
            public readonly string Id;
            public readonly long MatchStartMinute;
            public readonly long AssemblyMinutes;
            public readonly IReadOnlyList<string> RequiredPalletIds;

            public Table(string id, long matchStartMinute, long assemblyMinutes,
                IReadOnlyList<string> requiredPalletIds)
            {
                Id = id;
                MatchStartMinute = matchStartMinute;
                AssemblyMinutes = assemblyMinutes;
                RequiredPalletIds = requiredPalletIds;
            }
        }

        // Wiersz jednego stołu w kolejności listy stołów. Dla gotowego stołu IsReady
        // jest true, a MissingPalletIds puste. Dla niegotowego (niewykonalność) IsReady
        // jest false, a MissingPalletIds to braki: palety bez przyjazdu oraz — gdy zapas
        // byłby ujemny — palety związane najpóźniejszym przyjazdem, remisy po ID ordinal.
        // ReadyMinute/SlackMinutes są null tylko gdy żadna wymagana paleta nie przyjechała.
        public readonly struct Row
        {
            public readonly string TableId;
            public readonly long MatchStartMinute;
            public readonly long? ReadyMinute;
            public readonly long? SlackMinutes;
            public readonly bool IsReady;
            public readonly IReadOnlyList<string> MissingPalletIds;

            internal Row(string tableId, long matchStartMinute, long? readyMinute, long? slackMinutes,
                bool isReady, List<string> missingPalletIds)
            {
                TableId = tableId;
                MatchStartMinute = matchStartMinute;
                ReadyMinute = readyMinute;
                SlackMinutes = slackMinutes;
                IsReady = isReady;
                MissingPalletIds = missingPalletIds.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<Row> Rows;
            public readonly int ReadyCount;
            public readonly int LateCount;

            internal Report(List<Row> rows, int readyCount, int lateCount)
            {
                Rows = rows.AsReadOnly();
                ReadyCount = readyCount;
                LateCount = lateCount;
            }
        }

        // Przed operacją dla sprzętu na paletach CargoFit.Check(Pallets, declared);
        // Unknown/Incompatible zwracają werdykt bez wyniku. Błędne dane (identyfikatory,
        // odwołania, zakresy, przepełnienia) dają InvalidData bez wyniku, niewykonalność
        // (brak palety lub ujemny zapas) daje Infeasible z raportem. Wszystkie stoły
        // gotowe w terminie dają Ready.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Result) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> pallets,
            IReadOnlyList<Arrival> arrivals,
            IReadOnlyList<Table> tables)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (pallets == null || arrivals == null || tables == null)
                return (fit.Status, Outcome.InvalidData, null);

            var knownPallets = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < pallets.Count; i++)
            {
                if (!IsValidId(pallets[i].Id) || !knownPallets.Add(pallets[i].Id))
                    return (fit.Status, Outcome.InvalidData, null);
            }

            // Strumień zdarzeń: ostatnie zdarzenie dla palety ustala jej przyjazd.
            var arrivalMinute = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < arrivals.Count; i++)
            {
                var arrival = arrivals[i];
                if (!IsValidId(arrival.PalletId) || !knownPallets.Contains(arrival.PalletId) ||
                    arrival.Minute < 0)
                    return (fit.Status, Outcome.InvalidData, null);

                arrivalMinute[arrival.PalletId] = arrival.Minute;
            }

            var rows = new List<Row>(tables.Count);
            var tableIds = new HashSet<string>(StringComparer.Ordinal);
            int readyCount = 0, lateCount = 0;
            for (int i = 0; i < tables.Count; i++)
            {
                var table = tables[i];
                if (!IsValidId(table.Id) || !tableIds.Add(table.Id) ||
                    table.MatchStartMinute < 0 || table.AssemblyMinutes < 0 ||
                    table.RequiredPalletIds == null || table.RequiredPalletIds.Count == 0)
                    return (fit.Status, Outcome.InvalidData, null);

                var required = new List<string>(table.RequiredPalletIds.Count);
                var requiredSet = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < table.RequiredPalletIds.Count; j++)
                {
                    string palletId = table.RequiredPalletIds[j];
                    if (!IsValidId(palletId) || !knownPallets.Contains(palletId) || !requiredSet.Add(palletId))
                        return (fit.Status, Outcome.InvalidData, null);

                    required.Add(palletId);
                }

                // Najpóźniejszy przyjazd spośród wymaganych palet; brak przyjazdu = brak.
                long latestArrival = -1;
                bool anyArrived = false;
                var missing = new List<string>();
                for (int j = 0; j < required.Count; j++)
                {
                    if (arrivalMinute.TryGetValue(required[j], out long minute))
                    {
                        anyArrived = true;
                        if (minute > latestArrival) latestArrival = minute;
                    }
                    else
                    {
                        missing.Add(required[j]);
                    }
                }

                long? readyMinute = null;
                long? slack = null;
                bool isReady = false;
                if (anyArrived)
                {
                    long ready;
                    try
                    {
                        ready = checked(latestArrival + table.AssemblyMinutes);
                    }
                    catch (OverflowException)
                    {
                        return (fit.Status, Outcome.InvalidData, null);
                    }

                    readyMinute = ready;
                    slack = table.MatchStartMinute - ready;
                    if (missing.Count == 0 && slack.Value >= 0)
                    {
                        isReady = true;
                        readyCount++;
                    }
                    else
                    {
                        lateCount++;
                        // Spóźnione palety: związane najpóźniejszym przyjazdem, remisy po ID ordinal.
                        if (slack.Value < 0)
                        {
                            for (int j = 0; j < required.Count; j++)
                                if (arrivalMinute.TryGetValue(required[j], out long minute) &&
                                    minute == latestArrival && !missing.Contains(required[j]))
                                    missing.Add(required[j]);
                        }
                    }
                }
                else
                {
                    lateCount++;
                }

                if (!isReady)
                {
                    missing.Sort(StringComparer.Ordinal);
                    rows.Add(new Row(table.Id, table.MatchStartMinute, readyMinute, slack, false, missing));
                }
                else
                {
                    rows.Add(new Row(table.Id, table.MatchStartMinute, readyMinute, slack, true,
                        new List<string>()));
                }
            }

            var status = lateCount == 0 ? Outcome.Ready : Outcome.Infeasible;
            return (fit.Status, status, new Report(rows, readyCount, lateCount));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
