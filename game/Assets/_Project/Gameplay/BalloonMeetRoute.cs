using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetRoute
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string MeetId;
            public readonly string DestinationId;
            public readonly bool Issued;

            public Pallet(string id, string meetId, string destinationId, bool issued)
            {
                Id = id;
                MeetId = meetId;
                DestinationId = destinationId;
                Issued = issued;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Pallet> Pallets { get; }
            public IReadOnlyList<string> ChangedIds { get; }
            public IReadOnlyList<string> ContactIds { get; }

            internal Result(List<Pallet> pallets, List<string> changed, List<string> contact)
            {
                Pallets = pallets.AsReadOnly();
                ChangedIds = changed.AsReadOnly();
                ContactIds = contact.AsReadOnly();
            }
        }

        // Preserve manifest order. Contacts remain outstanding until their destination matches.
        public static (CargoFit.Verdict Status, Result Route) Relocate(
            IEnumerable<Pallet> pallets, string meetId, string destinationId, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (pallets == null) throw new ArgumentNullException(nameof(pallets));
            ValidateId(meetId, nameof(meetId));
            ValidateId(destinationId, nameof(destinationId));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var manifest = new List<Pallet>();
            var changed = new List<string>();
            var contact = new List<string>();
            foreach (var pallet in pallets)
            {
                ValidateId(pallet.Id, nameof(Pallet.Id));
                ValidateId(pallet.MeetId, nameof(Pallet.MeetId));
                ValidateId(pallet.DestinationId, nameof(Pallet.DestinationId));
                if (!seen.Add(pallet.Id))
                    throw new ArgumentException("Duplicate pallet ID.", nameof(pallets));

                var next = pallet;
                if (pallet.MeetId == meetId && pallet.DestinationId != destinationId)
                {
                    if (pallet.Issued)
                        contact.Add(pallet.Id);
                    else
                    {
                        next = new Pallet(pallet.Id, meetId, destinationId, false);
                        changed.Add(pallet.Id);
                    }
                }
                manifest.Add(next);
            }

            changed.Sort(StringComparer.Ordinal);
            contact.Sort(StringComparer.Ordinal);
            return (status, new Result(manifest, changed, contact));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.", parameter);
        }
    }
}
