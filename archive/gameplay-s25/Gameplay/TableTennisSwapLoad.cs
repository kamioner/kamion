using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9710: wymiana stołów na postoju podczas turnieju tenisa stołowego.
    // Dane fikcyjne, wszystkie wartości WORKING_VALUE. Jednostki: czas w ciągłych
    // minutach symulacji (przedziały [od, do)), masa w g, długość w mm.
    public static class TableTennisSwapLoad
    {
        public readonly struct Table
        {
            public readonly string Id;      // ID stołu na palecie
            public readonly long MassG;     // masa stołu w g
            public readonly long LengthMm;  // długość stołu w mm

            public Table(string id, long massG, long lengthMm)
                => (Id, MassG, LengthMm) = (id, massG, lengthMm);
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly double FromMinute, ToMinute;   // postój w przedziale [od, do)
            public readonly IReadOnlyList<string> Unload;  // najpierw zdejmowane stoły
            public readonly IReadOnlyList<Table> Returns;  // potem ładowane zwroty

            public Stop(string id, double fromMinute, double toMinute,
                IReadOnlyList<string> unload, IReadOnlyList<Table> returns)
                => (Id, FromMinute, ToMinute, Unload, Returns) =
                    (id, fromMinute, toMinute, unload, returns);
        }

        public enum Phase { Departure, Load }

        public enum Outcome { Skipped, InvalidData, NoSolution, Simulated }

        [Flags]
        public enum Cause { None = 0, OverMass = 1, OverSlots = 2 }

        public enum Reason
        {
            None, InvalidLimit, InvalidList, InvalidId, DuplicateId, InvalidRange,
            Overflow, Missing, DuplicateUnload, AlreadyLoaded, NoSpace
        }

        // Etap symulacji: 0 = odjazd (stan początkowy, przedział [0, 0)), i+1 = i-ty postój
        // (przedział postoju [od, do)). Przekroczenie może wystąpić tylko na odjeździe
        // albo po załadunku zwrotu — zdejmowanie stołów tylko zmniejsza masę i liczbę miejsc.
        public readonly struct Stage
        {
            public readonly int Index;
            public readonly Phase Kind;
            public readonly string StopId;  // null dla odjazdu
            public readonly double FromMinute, ToMinute;

            internal Stage(int index, Phase kind, string stopId, double fromMinute, double toMinute)
                => (Index, Kind, StopId, FromMinute, ToMinute) =
                    (index, kind, stopId, fromMinute, toMinute);
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly Reason Failure;
            public readonly string StopId;  // postój z błędem danych / niewykonalnością
            public readonly string ItemId;  // wskazany stoół
            public readonly long StartMassG, PeakMassG, FinalMassG;
            public readonly int StartSlots, PeakSlots, FinalSlots;
            public readonly Stage PeakMassStage, PeakSlotsStage;
            public readonly Stage? FirstExceed;       // null = brak przekroczenia limitów
            public readonly Cause FirstExceedCauses;
            public readonly IReadOnlyList<Table> Load; // ładunek na końcu, ordinal po ID

            internal Result(CargoFit.Verdict fit, Outcome status, Reason failure,
                string stopId, string itemId,
                long startMass, long peakMass, long finalMass,
                int startSlots, int peakSlots, int finalSlots,
                Stage peakMassStage, Stage peakSlotsStage,
                Stage? firstExceed, Cause firstExceedCauses, IEnumerable<Table> load)
            {
                Fit = fit;
                Status = status;
                Failure = failure;
                StopId = stopId;
                ItemId = itemId;
                StartMassG = startMass;
                PeakMassG = peakMass;
                FinalMassG = finalMass;
                StartSlots = startSlots;
                PeakSlots = peakSlots;
                FinalSlots = finalSlots;
                PeakMassStage = peakMassStage;
                PeakSlotsStage = peakSlotsStage;
                FirstExceed = firstExceed;
                FirstExceedCauses = firstExceedCauses;
                Load = load == null ? Array.Empty<Table>() : new List<Table>(load).AsReadOnly();
            }
        }

        // Na każdym postoju najpierw zdejmij wskazane stoły, potem załaduj zwroty.
        // Kolejność zdarzeń = kolejność wejściowa; ładunek wynikowy po ID ordinal.
        // Pełna naczepa przyjmuje zwrot dopiero po zdjęciu stołu na tym samym postoju.
        // Przekroczenie limitu masy jest raportowane (szczyt + pierwszy etap z przyczynami),
        // przekroczenie miejsc paletowych przy załadunku jest niewykonalne (NoSpace).
        public static Result Simulate(CargoFit.Feature? declared, long maxMassG, int palletSlots,
            IReadOnlyList<Table> initial, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped, Reason.None, null, null,
                    0, 0, 0, 0, 0, 0, default(Stage), default(Stage), null, Cause.None, null);

            long startMass = 0, peakMass = 0, mass = 0;
            int startSlots = 0, peakSlots = 0, slots = 0;
            var peakMassStage = new Stage(0, Phase.Departure, null, 0, 0);
            var peakSlotsStage = new Stage(0, Phase.Departure, null, 0, 0);
            Stage? firstExceed = null;
            var firstExceedCauses = Cause.None;
            var board = new SortedDictionary<string, Table>(StringComparer.Ordinal);

            Result Done(Outcome status, Reason failure, string stopId, string itemId)
                => new Result(fit, status, failure, stopId, itemId,
                    startMass, peakMass, mass, startSlots, peakSlots, slots,
                    peakMassStage, peakSlotsStage, firstExceed, firstExceedCauses, board.Values);

            Result Invalid(Reason reason, string stopId = null, string itemId = null)
                => Done(Outcome.InvalidData, reason, stopId, itemId);

            if (maxMassG < 0 || palletSlots < 0) return Invalid(Reason.InvalidLimit);
            if (initial == null || stops == null) return Invalid(Reason.InvalidList);

            // Stan początkowy.
            foreach (var table in initial)
            {
                var error = Validate(table);
                if (error != Reason.None) return Invalid(error, null, table.Id);
                if (board.ContainsKey(table.Id)) return Invalid(Reason.DuplicateId, null, table.Id);
                if (!TryAdd(mass, table.MassG, out mass)) return Invalid(Reason.Overflow, null, table.Id);
                board.Add(table.Id, table);
            }
            startMass = mass;
            peakMass = mass;
            startSlots = slots = board.Count;
            peakSlots = slots;
            firstExceedCauses = Causes(mass, slots, maxMassG, palletSlots);
            if (firstExceedCauses != Cause.None) firstExceed = peakMassStage;

            var seenStops = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                int stage = i + 1;
                if (!ValidId(stop.Id)) return Invalid(Reason.InvalidId, stop.Id);
                if (!seenStops.Add(stop.Id)) return Invalid(Reason.DuplicateId, stop.Id);
                if (double.IsNaN(stop.FromMinute) || double.IsInfinity(stop.FromMinute) ||
                    double.IsNaN(stop.ToMinute) || double.IsInfinity(stop.ToMinute) ||
                    stop.FromMinute < 0 || stop.ToMinute <= stop.FromMinute)
                    return Invalid(Reason.InvalidRange, stop.Id);
                if (stop.Unload == null || stop.Returns == null)
                    return Invalid(Reason.InvalidList, stop.Id);

                // Najpierw zdejmij wskazane stoły.
                var outgoing = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in stop.Unload)
                {
                    if (!ValidId(id)) return Invalid(Reason.InvalidId, stop.Id, id);
                    if (!outgoing.Add(id))
                        return Done(Outcome.NoSolution, Reason.DuplicateUnload, stop.Id, id);
                    if (!board.ContainsKey(id))
                        return Done(Outcome.NoSolution, Reason.Missing, stop.Id, id);
                }
                foreach (var id in outgoing)
                {
                    var removed = board[id];
                    board.Remove(id);
                    mass -= removed.MassG; // mass zawierało removed.MassG, więc nie przepełni się
                    slots--;
                }

                // Potem załaduj zwroty.
                var incoming = new HashSet<string>(StringComparer.Ordinal);
                foreach (var table in stop.Returns)
                {
                    var error = Validate(table);
                    if (error != Reason.None) return Invalid(error, stop.Id, table.Id);
                    if ((board.ContainsKey(table.Id) && !outgoing.Contains(table.Id)) ||
                        !incoming.Add(table.Id))
                        return Done(Outcome.NoSolution, Reason.AlreadyLoaded, stop.Id, table.Id);
                    if (slots >= palletSlots)
                        return Done(Outcome.NoSolution, Reason.NoSpace, stop.Id, table.Id);
                    if (!TryAdd(mass, table.MassG, out long next))
                        return Invalid(Reason.Overflow, stop.Id, table.Id);
                    mass = next;
                    slots++;
                    board.Add(table.Id, table);

                    var causes = Causes(mass, slots, maxMassG, palletSlots);
                    if (causes != Cause.None && !firstExceed.HasValue)
                    {
                        firstExceed = new Stage(stage, Phase.Load, stop.Id,
                            stop.FromMinute, stop.ToMinute);
                        firstExceedCauses = causes;
                    }
                    if (mass > peakMass)
                    {
                        peakMass = mass;
                        peakMassStage = new Stage(stage, Phase.Load, stop.Id,
                            stop.FromMinute, stop.ToMinute);
                    }
                    if (slots > peakSlots)
                    {
                        peakSlots = slots;
                        peakSlotsStage = new Stage(stage, Phase.Load, stop.Id,
                            stop.FromMinute, stop.ToMinute);
                    }
                }
            }
            return Done(Outcome.Simulated, Reason.None, null, null);
        }

        static bool ValidId(string id)
            => !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        static Reason Validate(Table table)
        {
            if (!ValidId(table.Id)) return Reason.InvalidId;
            if (table.MassG <= 0 || table.LengthMm <= 0) return Reason.InvalidRange;
            return Reason.None;
        }

        static Cause Causes(long massG, int slots, long maxMassG, int maxSlots)
        {
            var causes = Cause.None;
            if (massG > maxMassG) causes |= Cause.OverMass;
            if (slots > maxSlots) causes |= Cause.OverSlots;
            return causes;
        }

        static bool TryAdd(long a, long b, out long sum)
        {
            try { sum = checked(a + b); return true; }
            catch (OverflowException) { sum = 0; return false; }
        }
    }
}
