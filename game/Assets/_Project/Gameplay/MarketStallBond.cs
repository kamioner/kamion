using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10314: kaucje za stoiska wynajmujące na jarmarku bożonarodzeniowym.
    // Rozliczenie w PLN, wszystkie kwoty w groszach (1 PLN = 100 gr).
    // Czas w ciągłych minutach symulacji; dzień d = minute / MinutesPerDay.
    // Wypożyczenie stoiska to półotwarte okno [IssueMinute, EndMinute); otwarte
    // wypożyczenie jest przeterminowane, gdy dueMinute <= nowMinute, gdzie
    // dueMinute = IssueMinute + MaxRentalMinutes modelu (okno [issue, due)).
    // Kaucja za wypożyczenie = taryfa modelu w dniu wydania (model x dzień).
    // Suma otwartych kaucji klubu nie może przekroczyć Club.LimitGrosz;
    // naliczenie dokładnie do limitu jest dozwolone (przypadek graniczny).
    public static class MarketStallBond
    {
        public const long MinutesPerDay = 24L * 60L;
        public const long GroszPerPln = 100L;

        public enum Outcome { FitBlocked, InvalidData, Infeasible, Settled }
        public enum EventKind { Issue, Return }
        public enum RentalState { Open, Returned, Overdue }

        public readonly struct Club
        {
            public readonly string Id;
            public readonly long LimitGrosz;

            public Club(string id, long limitGrosz)
            {
                Id = id;
                LimitGrosz = limitGrosz;
            }
        }

        public readonly struct DayRate
        {
            public readonly long Day;
            public readonly long DepositGrosz;

            public DayRate(long day, long depositGrosz)
            {
                Day = day;
                DepositGrosz = depositGrosz;
            }
        }

        public readonly struct StallModel
        {
            public readonly string Id;
            public readonly long MaxRentalMinutes;
            public readonly IReadOnlyList<DayRate> Rates;

            public StallModel(string id, long maxRentalMinutes, IReadOnlyList<DayRate> rates)
            {
                Id = id;
                MaxRentalMinutes = maxRentalMinutes;
                Rates = rates;
            }
        }

        public readonly struct Renter
        {
            public readonly string Id;

            public Renter(string id)
            {
                Id = id;
            }
        }

        public readonly struct Stall
        {
            public readonly string Id;
            public readonly string ModelId;

            public Stall(string id, string modelId)
            {
                Id = id;
                ModelId = modelId;
            }
        }

        public readonly struct BondEvent
        {
            public readonly string Id;
            public readonly EventKind Kind;
            public readonly string StallId;
            public readonly string RenterId;
            public readonly long Minute;

            public BondEvent(string id, EventKind kind, string stallId, string renterId, long minute)
            {
                Id = id;
                Kind = kind;
                StallId = stallId;
                RenterId = renterId;
                Minute = minute;
            }
        }

        public sealed class RentalLine
        {
            public readonly string Id;
            public readonly string StallId;
            public readonly string ModelId;
            public readonly string RenterId;
            public readonly long IssueMinute;
            public readonly long Day;
            public readonly long DueMinute;
            public readonly long EndMinute; // long.MinValue gdy wypożyczenie nadal otwarte
            public readonly long DepositGrosz;
            public readonly RentalState State;

            internal RentalLine(string id, string stallId, string modelId, string renterId,
                long issueMinute, long day, long dueMinute, long endMinute, long depositGrosz, RentalState state)
            {
                Id = id;
                StallId = stallId;
                ModelId = modelId;
                RenterId = renterId;
                IssueMinute = issueMinute;
                Day = day;
                DueMinute = dueMinute;
                EndMinute = endMinute;
                DepositGrosz = depositGrosz;
                State = state;
            }
        }

        public sealed class RenterReport
        {
            public readonly string RenterId;
            public readonly long OpenGrosz;
            public readonly long OverdueGrosz;
            public readonly int OverdueCount;
            public readonly IReadOnlyList<RentalLine> Rentals;

            internal RenterReport(string renterId, long openGrosz, long overdueGrosz,
                int overdueCount, List<RentalLine> rentals)
            {
                RenterId = renterId;
                OpenGrosz = openGrosz;
                OverdueGrosz = overdueGrosz;
                OverdueCount = overdueCount;
                Rentals = rentals.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly string ClubId;
            public readonly long LimitGrosz;
            public readonly long ChargedGrosz;
            public readonly long OpenGrosz;
            public readonly int OverdueCount;
            public readonly IReadOnlyList<RenterReport> Renters;

            internal Report(string clubId, long limitGrosz, long chargedGrosz,
                long openGrosz, int overdueCount, List<RenterReport> renters)
            {
                ClubId = clubId;
                LimitGrosz = limitGrosz;
                ChargedGrosz = chargedGrosz;
                OpenGrosz = openGrosz;
                OverdueCount = overdueCount;
                Renters = renters.AsReadOnly();
            }
        }

        private struct OpenRental
        {
            public string EventId;
            public string StallId;
            public string ModelId;
            public string RenterId;
            public long IssueMinute;
            public long Day;
            public long DueMinute;
            public long DepositGrosz;
        }

        public static decimal ToPln(long grosz)
        {
            return grosz / (decimal)GroszPerPln;
        }

        // Zdarzenia są strumieniem uporządkowanym: przetwarzane w kolejności wejścia,
        // minuty muszą być niemalejące. W wyniku remisy (ten sam IssueMinute)
        // rozstrzygane są po ID ordinal. Wejście nie jest modyfikowane.
        // CargoFit sprawdzane przed walidacją; Unknown/Incompatible -> FitBlocked bez wyniku.
        // Błędne dane (ID, odwołania, zakresy, przepełnienia) -> InvalidData bez wyniku.
        // Przekroczenie limitu klubu lub puste okno zwrotu -> Infeasible bez wyniku.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Result) Settle(
            CargoFit.Feature? declared,
            Club club,
            IReadOnlyList<StallModel> models,
            IReadOnlyList<Renter> renters,
            IReadOnlyList<Stall> stalls,
            IReadOnlyList<BondEvent> events,
            long nowMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (nowMinute < 0)
                return Invalid("Now minute is negative.");
            if (!IsValidId(club.Id))
                return Invalid("Club ID is invalid.");
            if (club.LimitGrosz < 0)
                return Invalid("Club limit is negative.");

            if (models == null)
                return Invalid("Models collection is null.");
            if (renters == null)
                return Invalid("Renters collection is null.");
            if (stalls == null)
                return Invalid("Stalls collection is null.");
            if (events == null)
                return Invalid("Events collection is null.");

            var modelById = new Dictionary<string, StallModel>(StringComparer.Ordinal);
            for (int i = 0; i < models.Count; i++)
            {
                var model = models[i];
                if (!IsValidId(model.Id))
                    return Invalid($"Model at index {i} has an invalid ID.");
                if (modelById.ContainsKey(model.Id))
                    return Invalid($"Duplicate model ID '{model.Id}'.");
                if (model.MaxRentalMinutes <= 0)
                    return Invalid($"Model '{model.Id}' has non-positive max rental minutes {model.MaxRentalMinutes}.");
                if (model.Rates == null || model.Rates.Count == 0)
                    return Invalid($"Model '{model.Id}' must declare at least one day rate.");

                var days = new HashSet<long>();
                for (int j = 0; j < model.Rates.Count; j++)
                {
                    var rate = model.Rates[j];
                    if (rate.Day < 0)
                        return Invalid($"Model '{model.Id}' has a rate for negative day {rate.Day}.");
                    if (!days.Add(rate.Day))
                        return Invalid($"Model '{model.Id}' has duplicate rate for day {rate.Day}.");
                    if (rate.DepositGrosz < 0)
                        return Invalid($"Model '{model.Id}' has negative deposit {rate.DepositGrosz} for day {rate.Day}.");
                }

                modelById.Add(model.Id, model);
            }

            var renterIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < renters.Count; i++)
            {
                if (!IsValidId(renters[i].Id))
                    return Invalid($"Renter at index {i} has an invalid ID.");
                if (!renterIds.Add(renters[i].Id))
                    return Invalid($"Duplicate renter ID '{renters[i].Id}'.");
            }

            var stallById = new Dictionary<string, Stall>(StringComparer.Ordinal);
            for (int i = 0; i < stalls.Count; i++)
            {
                var stall = stalls[i];
                if (!IsValidId(stall.Id))
                    return Invalid($"Stall at index {i} has an invalid ID.");
                if (stallById.ContainsKey(stall.Id))
                    return Invalid($"Duplicate stall ID '{stall.Id}'.");
                if (!IsValidId(stall.ModelId) || !modelById.ContainsKey(stall.ModelId))
                    return Invalid($"Stall '{stall.Id}' references unknown model ID '{stall.ModelId}'.");
                stallById.Add(stall.Id, stall);
            }

            var eventIds = new HashSet<string>(StringComparer.Ordinal);
            long previousMinute = 0;
            for (int i = 0; i < events.Count; i++)
            {
                var bondEvent = events[i];
                if (!IsValidId(bondEvent.Id))
                    return Invalid($"Event at index {i} has an invalid ID.");
                if (!eventIds.Add(bondEvent.Id))
                    return Invalid($"Duplicate event ID '{bondEvent.Id}'.");
                if (!Enum.IsDefined(typeof(EventKind), bondEvent.Kind))
                    return Invalid($"Event '{bondEvent.Id}' has an undefined kind.");
                if (!IsValidId(bondEvent.StallId) || !stallById.ContainsKey(bondEvent.StallId))
                    return Invalid($"Event '{bondEvent.Id}' references unknown stall ID '{bondEvent.StallId}'.");
                if (!IsValidId(bondEvent.RenterId) || !renterIds.Contains(bondEvent.RenterId))
                    return Invalid($"Event '{bondEvent.Id}' references unknown renter ID '{bondEvent.RenterId}'.");
                if (bondEvent.Minute < 0)
                    return Invalid($"Event '{bondEvent.Id}' has negative minute {bondEvent.Minute}.");
                if (bondEvent.Minute > nowMinute)
                    return Invalid($"Event '{bondEvent.Id}' is after the settlement minute {nowMinute}.");
                if (bondEvent.Minute < previousMinute)
                    return Invalid($"Event '{bondEvent.Id}' breaks the event order (minute {bondEvent.Minute} < {previousMinute}).");
                previousMinute = bondEvent.Minute;
            }

            var openByStall = new Dictionary<string, OpenRental>(StringComparer.Ordinal);
            var allRentals = new List<(OpenRental Rental, long EndMinute, RentalState State)>();
            long openTotal = 0;
            long chargedTotal = 0;

            for (int i = 0; i < events.Count; i++)
            {
                var bondEvent = events[i];
                var stall = stallById[bondEvent.StallId];
                var model = modelById[stall.ModelId];

                if (bondEvent.Kind == EventKind.Issue)
                {
                    if (openByStall.ContainsKey(bondEvent.StallId))
                        return Invalid($"Event '{bondEvent.Id}' issues stall '{bondEvent.StallId}' that is already out.");

                    long day = bondEvent.Minute / MinutesPerDay;
                    long deposit = -1;
                    for (int j = 0; j < model.Rates.Count; j++)
                    {
                        if (model.Rates[j].Day == day)
                        {
                            deposit = model.Rates[j].DepositGrosz;
                            break;
                        }
                    }
                    if (deposit < 0)
                        return Invalid($"Event '{bondEvent.Id}' has no tariff for model '{model.Id}' on day {day}.");

                    if (model.MaxRentalMinutes > long.MaxValue - bondEvent.Minute)
                        return Invalid($"Event '{bondEvent.Id}' overflows the due minute for stall '{bondEvent.StallId}'.");
                    long dueMinute = bondEvent.Minute + model.MaxRentalMinutes;

                    // Limit klubu jest domknięty: naliczenie dokładnie do limitu jest OK.
                    if (deposit > club.LimitGrosz - openTotal)
                        return (fit.Status, Outcome.Infeasible,
                            $"Event '{bondEvent.Id}' would raise open bonds to {SaturatingAdd(openTotal, deposit)} grosz, " +
                            $"above the club limit {club.LimitGrosz}.", null);

                    openTotal += deposit;
                    chargedTotal = SaturatingAdd(chargedTotal, deposit);
                    var rental = new OpenRental
                    {
                        EventId = bondEvent.Id,
                        StallId = bondEvent.StallId,
                        ModelId = stall.ModelId,
                        RenterId = bondEvent.RenterId,
                        IssueMinute = bondEvent.Minute,
                        Day = day,
                        DueMinute = dueMinute,
                        DepositGrosz = deposit
                    };
                    openByStall.Add(bondEvent.StallId, rental);
                    allRentals.Add((rental, long.MinValue, RentalState.Open));
                }
                else
                {
                    if (!openByStall.TryGetValue(bondEvent.StallId, out var open))
                        return Invalid($"Event '{bondEvent.Id}' returns stall '{bondEvent.StallId}' that is not out.");
                    if (!string.Equals(open.RenterId, bondEvent.RenterId, StringComparison.Ordinal))
                        return Invalid($"Event '{bondEvent.Id}' returns stall '{bondEvent.StallId}' as renter " +
                            $"'{bondEvent.RenterId}' but it was issued to '{open.RenterId}'.");
                    if (bondEvent.Minute <= open.IssueMinute)
                        return (fit.Status, Outcome.Infeasible,
                            $"Event '{bondEvent.Id}' closes an empty rental window " +
                            $"[{open.IssueMinute}, {bondEvent.Minute}).", null);

                    openByStall.Remove(bondEvent.StallId);
                    openTotal -= open.DepositGrosz;
                    for (int k = allRentals.Count - 1; k >= 0; k--)
                    {
                        if (allRentals[k].Rental.EventId == open.EventId)
                        {
                            allRentals[k] = (allRentals[k].Rental, bondEvent.Minute, RentalState.Returned);
                            break;
                        }
                    }
                }
            }

            // Przeterminowanie tylko dla nadal otwartych: dueMinute <= nowMinute.
            for (int k = 0; k < allRentals.Count; k++)
            {
                var entry = allRentals[k];
                if (entry.State == RentalState.Open && entry.Rental.DueMinute <= nowMinute)
                    allRentals[k] = (entry.Rental, entry.EndMinute, RentalState.Overdue);
            }

            var byRenter = new SortedDictionary<string, List<RentalLine>>(StringComparer.Ordinal);
            foreach (var entry in allRentals)
            {
                var line = new RentalLine(entry.Rental.EventId, entry.Rental.StallId, entry.Rental.ModelId,
                    entry.Rental.RenterId, entry.Rental.IssueMinute, entry.Rental.Day, entry.Rental.DueMinute,
                    entry.EndMinute, entry.Rental.DepositGrosz, entry.State);
                if (!byRenter.TryGetValue(entry.Rental.RenterId, out var list))
                {
                    list = new List<RentalLine>();
                    byRenter.Add(entry.Rental.RenterId, list);
                }
                list.Add(line);
            }

            var renterReports = new List<RenterReport>(byRenter.Count);
            int clubOverdueCount = 0;
            foreach (var pair in byRenter)
            {
                var lines = pair.Value;
                // Kolejność wydarzeń zachowana, remisy po minucie rozstrzygane po ID ordinal.
                lines.Sort((a, b) =>
                {
                    int byMinute = a.IssueMinute.CompareTo(b.IssueMinute);
                    return byMinute != 0 ? byMinute : string.CompareOrdinal(a.Id, b.Id);
                });

                long openGrosz = 0, overdueGrosz = 0;
                int overdueCount = 0;
                foreach (var line in lines)
                {
                    if (line.State != RentalState.Returned)
                        openGrosz += line.DepositGrosz;
                    if (line.State == RentalState.Overdue)
                    {
                        overdueGrosz += line.DepositGrosz;
                        overdueCount++;
                        clubOverdueCount++;
                    }
                }
                renterReports.Add(new RenterReport(pair.Key, openGrosz, overdueGrosz, overdueCount, lines));
            }

            return (fit.Status, Outcome.Settled, new Report(club.Id, club.LimitGrosz, chargedTotal,
                openTotal, clubOverdueCount, renterReports));
        }

        private static long SaturatingAdd(long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b)
                return long.MaxValue;
            if (b < 0 && a < long.MinValue - b)
                return long.MinValue;
            return a + b;
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static (CargoFit.Verdict, Outcome, Report) Invalid(string error)
        {
            return (CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
        }
    }
}
