using System;

namespace Game.Gameplay
{
    public static class FerryBooking
    {
        public readonly struct Ids
        {
            public readonly string Sailing, Tractor, Trailer;

            public Ids(string sailing, string tractor, string trailer)
            {
                Sailing = sailing;
                Tractor = tractor;
                Trailer = trailer;
            }
        }

        public enum Field { Missing, Match, Mismatch }

        public readonly struct Comparison
        {
            public readonly Field Sailing, Tractor, Trailer;
            public bool Covered => Sailing == Field.Match && Tractor == Field.Match && Trailer == Field.Match;

            internal Comparison(Ids ticket, Ids actual)
            {
                Sailing = Compare(ticket.Sailing, actual.Sailing);
                Tractor = Compare(ticket.Tractor, actual.Tractor);
                Trailer = Compare(ticket.Trailer, actual.Trailer);
            }
        }

        // A missing comparison means the cargo check prevented ID verification.
        public static (CargoFit.Verdict Status, Comparison? Booking) Check(
            Ids ticket, Ids actual, CargoFit.Feature? required, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            return (fit.Status, new Comparison(ticket, actual));
        }

        private static Field Compare(string expected, string actual)
        {
            if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(actual))
                return Field.Missing;

            return string.Equals(expected, actual, StringComparison.Ordinal) ? Field.Match : Field.Mismatch;
        }
    }
}
