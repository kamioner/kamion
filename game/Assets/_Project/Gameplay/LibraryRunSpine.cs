using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunSpine
    {
        public readonly struct Book
        {
            public readonly string Id;
            public readonly int ThicknessMm;
            public readonly int MassG;

            public Book(string id, int thicknessMm, int massG)
            {
                Id = id;
                ThicknessMm = thicknessMm;
                MassG = massG;
            }
        }

        public sealed class Crate
        {
            public IReadOnlyList<string> BookIds { get; }
            public int UsedWidthMm { get; }
            public int UsedNetMassG { get; }

            internal Crate(List<string> bookIds, int usedWidthMm, int usedNetMassG)
            {
                BookIds = bookIds.AsReadOnly();
                UsedWidthMm = usedWidthMm;
                UsedNetMassG = usedNetMassG;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Crate> Crates { get; }
            public string OversizedBookId { get; }
            public bool IsFeasible => OversizedBookId == null;

            internal Plan(List<Crate> crates, string oversizedBookId)
            {
                Crates = crates.AsReadOnly();
                OversizedBookId = oversizedBookId;
            }
        }

        // Invalid input throws after the cargo fit gate. Oversized books return an infeasible plan.
        public static (CargoFit.Verdict Status, Plan Plan) Pack(
            CargoFit.Feature? declared,
            int innerWidthMm,
            int maxNetMassG,
            IReadOnlyList<Book> books)
        {
            CargoFit.Verdict status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (innerWidthMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(innerWidthMm), "Inner width must be positive.");
            if (maxNetMassG <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxNetMassG), "Maximum net mass must be positive.");
            if (books == null)
                throw new ArgumentNullException(nameof(books));

            // Validate every book before reporting infeasibility so malformed data is never masked.
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var snapshot = new Book[books.Count];
            string oversizedId = null;

            for (int i = 0; i < books.Count; i++)
            {
                Book book = books[i];
                if (string.IsNullOrWhiteSpace(book.Id))
                    throw new ArgumentException("Book ID is missing or blank.", nameof(books));
                if (!seenIds.Add(book.Id))
                    throw new ArgumentException($"Duplicate book ID: {book.Id}", nameof(books));
                if (book.ThicknessMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(books), $"Book thickness must be positive: {book.Id}");
                if (book.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(books), $"Book mass must be positive: {book.Id}");

                if (oversizedId == null && (book.ThicknessMm > innerWidthMm || book.MassG > maxNetMassG))
                    oversizedId = book.Id;

                snapshot[i] = book;
            }

            if (oversizedId != null)
                return (status, new Plan(new List<Crate>(), oversizedId));

            var crates = new List<Crate>();
            if (snapshot.Length == 0)
                return (status, new Plan(crates, null));

            var currentIds = new List<string>();
            int usedWidth = 0;
            int usedMass = 0;

            for (int i = 0; i < snapshot.Length; i++)
            {
                Book book = snapshot[i];
                bool startsNextCrate = currentIds.Count > 0 &&
                    (usedWidth > innerWidthMm - book.ThicknessMm ||
                     usedMass > maxNetMassG - book.MassG);

                if (startsNextCrate)
                {
                    crates.Add(new Crate(currentIds, usedWidth, usedMass));
                    currentIds = new List<string>();
                    usedWidth = 0;
                    usedMass = 0;
                }

                checked
                {
                    usedWidth += book.ThicknessMm;
                    usedMass += book.MassG;
                }
                currentIds.Add(book.Id);
            }

            crates.Add(new Crate(currentIds, usedWidth, usedMass));
            return (status, new Plan(crates, null));
        }
    }
}
