using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotRevision
    {
        public enum Reason
        {
            NoApprovals, ArtworkRevision, DieRevision, RevisionPair, SheetSize, RotationForbidden
        }

        public readonly struct Sheet
        {
            public readonly string Artwork, Die;
            public readonly int WidthMm, HeightMm;

            public Sheet(string artwork, string die, int widthMm, int heightMm)
            {
                Artwork = artwork;
                Die = die;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }

            internal void Validate()
            {
                ValidateId(Artwork);
                ValidateId(Die);
                if (WidthMm <= 0 || HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(WidthMm <= 0 ? nameof(WidthMm) : nameof(HeightMm));
            }
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.");
        }

        // Both collections belong to one order. Rotation is a policy of the approved sheet.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string BatchId, Reason Reason)> Rejected)
            Check(CargoFit.Feature? declared, IReadOnlyList<(Sheet Sheet, bool AllowRotation)> approved,
                IReadOnlyList<(string BatchId, Sheet Sheet)> batches)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (approved == null) throw new ArgumentNullException(nameof(approved));
            if (batches == null) throw new ArgumentNullException(nameof(batches));

            var rules = new Dictionary<(string, string, int, int), bool>();
            var artwork = new HashSet<string>(StringComparer.Ordinal);
            var dies = new HashSet<string>(StringComparer.Ordinal);
            var pairs = new HashSet<(string, string)>();
            foreach (var (sheet, rotate) in approved)
            {
                sheet.Validate();
                var key = (sheet.Artwork, sheet.Die, sheet.WidthMm, sheet.HeightMm);
                if (!rules.TryAdd(key, rotate))
                    throw new ArgumentException("Duplicate approved sheet.", nameof(approved));
                artwork.Add(sheet.Artwork);
                dies.Add(sheet.Die);
                pairs.Add((sheet.Artwork, sheet.Die));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<(string BatchId, Reason Reason)>();
            foreach (var (id, sheet) in batches)
            {
                ValidateId(id);
                if (!ids.Add(id)) throw new ArgumentException("Duplicate batch ID.", nameof(batches));
                sheet.Validate();
                var art = sheet.Artwork;
                var die = sheet.Die;
                int w = sheet.WidthMm, h = sheet.HeightMm;
                if (rules.ContainsKey((art, die, w, h))) continue;
                if (rules.TryGetValue((art, die, h, w), out bool rotate))
                {
                    if (!rotate) rejected.Add((id, Reason.RotationForbidden));
                    continue;
                }

                // Report the first failed condition, independently of rule order.
                Reason reason = rules.Count == 0 ? Reason.NoApprovals :
                    !artwork.Contains(art) ? Reason.ArtworkRevision :
                    !dies.Contains(die) ? Reason.DieRevision :
                    !pairs.Contains((art, die)) ? Reason.RevisionPair : Reason.SheetSize;
                rejected.Add((id, reason));
            }
            rejected.Sort((x, y) => StringComparer.Ordinal.Compare(x.BatchId, y.BatchId));
            return (status, rejected.AsReadOnly());
        }
    }
}
