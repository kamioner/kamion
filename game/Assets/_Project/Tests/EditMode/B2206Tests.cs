using NUnit.Framework;
using Game.Gameplay;
using Ids = Game.Gameplay.FerryBooking.Ids;
using Field = Game.Gameplay.FerryBooking.Field;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B2206Tests
    {
        // WORKING_VALUE
        private static readonly Ids T = new Ids("R", "C", "0");
        private const F P = F.Pallets;
        private const Field M = Field.Match, X = Field.Mismatch, A = Field.Missing;

        [Test] public void AllIdsMatchIncludingZero() =>
            Verify(T, T, P, V.Compatible, M, M, M, true);

        [Test] public void TrailerChanged() =>
            Verify(T, new Ids("R", "C", "2"), P, V.Compatible, M, M, X, false);

        [Test] public void MissingSailing() =>
            Verify(T, new Ids(null , "C", "0"), P, V.Compatible, A, M, M, false);

        [Test] public void CaseMismatchAndMissingTicketFields() =>
            Verify(new Ids("R", " ", ""), new Ids("r", "C", "0"), P, V.Compatible, X, A, A, false);

        [Test] public void TractorChanged() =>
            Verify(T, new Ids("R", "c", "0"), P, V.Compatible, M, X, M, false);

        [Test] public void NoDeclaration() =>
            Verify(T, T, null, V.Unknown);

        [Test] public void EmptyDeclaration() =>
            Verify(T, T, F.None, V.Incompatible);

        [Test] public void InvalidFlag() =>
            Verify(T, T, (F)8, V.Unknown);

        private static void Verify(Ids ticket, Ids actual, F? declared, V expected,
            Field? sailing = null, Field? tractor = null, Field? trailer = null, bool? covered = null)
        {
            var result = FerryBooking.Check(ticket, actual, P, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(covered.HasValue, result.Booking.HasValue);
            Assert.AreEqual(sailing, result.Booking?.Sailing);
            Assert.AreEqual(tractor, result.Booking?.Tractor);
            Assert.AreEqual(trailer, result.Booking?.Trailer);
            Assert.AreEqual(covered, result.Booking?.Covered);
        }
    }
}
