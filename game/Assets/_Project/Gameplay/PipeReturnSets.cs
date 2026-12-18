using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeReturnSets
    {
        public sealed class Voice
        {
            public string Id { get; }
            public IReadOnlyList<string> Required { get; }

            public Voice(string id, IReadOnlyList<string> required)
            {
                Id = id;
                Required = required;
            }
        }

        public sealed class BlockedVoice
        {
            public string Id { get; }
            public IReadOnlyList<string> Held { get; }
            public IReadOnlyList<string> Missing { get; }

            internal BlockedVoice(string id, List<string> held, List<string> missing)
            {
                Id = id;
                Held = held.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Ready { get; }
            public IReadOnlyList<BlockedVoice> Blocked { get; }

            internal Report(List<string> ready, List<BlockedVoice> blocked)
            {
                Ready = ready.AsReadOnly();
                Blocked = blocked.AsReadOnly();
            }
        }

        // Invalid definitions throw. A valid course can have no ready voices.
        public static (CargoFit.Verdict Status, Report Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Voice> voices,
            IReadOnlyList<string> received, IReadOnlyList<string> held)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (voices == null) throw new ArgumentNullException(nameof(voices));
            var returned = Index(received, nameof(received));
            var inspection = Index(held, nameof(held));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ready = new List<string>();
            var blocked = new List<BlockedVoice>();
            foreach (var voice in voices)
            {
                if (voice == null || !ValidId(voice.Id) || !ids.Add(voice.Id))
                    throw new ArgumentException("Invalid or duplicate voice ID.", nameof(voices));
                if (voice.Required == null || voice.Required.Count == 0)
                    throw new ArgumentException("A voice must require parts.", nameof(voices));

                var required = new HashSet<string>(StringComparer.Ordinal);
                var onHold = new List<string>();
                var missing = new List<string>();
                foreach (string part in voice.Required)
                {
                    if (!ValidId(part) || !required.Add(part))
                        throw new ArgumentException("Invalid or duplicate required part.", nameof(voices));
                    if (inspection.Contains(part)) onHold.Add(part);
                    else if (!returned.Contains(part)) missing.Add(part);
                }

                if (onHold.Count == 0 && missing.Count == 0) ready.Add(voice.Id);
                else
                {
                    onHold.Sort(StringComparer.Ordinal);
                    missing.Sort(StringComparer.Ordinal);
                    blocked.Add(new BlockedVoice(voice.Id, onHold, missing));
                }
            }

            ready.Sort(StringComparer.Ordinal);
            blocked.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, new Report(ready, blocked));
        }

        // Repeated observations of a part do not change its status.
        private static HashSet<string> Index(IReadOnlyList<string> parts, string parameter)
        {
            if (parts == null) throw new ArgumentNullException(parameter);
            var index = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in parts)
            {
                if (!ValidId(part)) throw new ArgumentException("Invalid part ID.", parameter);
                index.Add(part);
            }
            return index;
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
