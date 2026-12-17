using Game.Gameplay;
using NUnit.Framework;
using Permit = Game.Gameplay.RailRelease.Authorization;
using Result = Game.Gameplay.RailRelease.Outcome;
using Feature = Game.Gameplay.CargoFit.Feature;
using Fit = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional identifiers and simulation minutes.
    public class B2413Tests
    {
        static Permit Make(string id = "A", long from = 10, long until = 20, bool used = false)
            => new Permit(id, "Firma", "N1", "T1", from, until, used);

        static void Verify(Permit[] permits, Result expected, string id = null, long minute = 10,
            Feature? declared = Feature.Pallets, Fit fit = Fit.Compatible,
            string company = "Firma", string trailer = "N1", string terminal = "T1")
        {
            var before = CargoFit.Check(Feature.Pallets, declared);
            Assert.AreEqual(fit, before.Status);
            var after = RailRelease.TryRelease(company, trailer, terminal, minute, declared, permits);
            Assert.AreEqual(fit, after.Fit);
            Assert.AreEqual(expected, after.Status);
            Assert.AreEqual(id, after.AuthorizationId);
        }

        [Test]
        public void CargoGateDoesNotConsume()
        {
            var permits = new[] { Make() };
            Verify(permits, Result.MissingData, declared: null, fit: Fit.Unknown);
            Verify(permits, Result.MissingData, declared: (Feature)8, fit: Fit.Unknown);
            Verify(permits, Result.Incompatible, declared: Feature.None, fit: Fit.Incompatible);
            Verify(permits, Result.Released, "A");
            Verify(permits, Result.AlreadyUsed, "A");
        }

        [Test]
        public void WindowIsHalfOpen()
        {
            var permits = new[] { Make() };
            Verify(permits, Result.TooEarly, "A", 9);
            Verify(permits, Result.Expired, "A", 20);
            Verify(permits, Result.Released, "A", 19);
            Verify(new[] { Make(used: true) }, Result.AlreadyUsed, "A");
            Verify(new[] { Make(until: long.MaxValue) }, Result.Released, "A", long.MaxValue - 1);
            Verify(new[] { Make(until: long.MaxValue) }, Result.Expired, "A", long.MaxValue);
        }

        [Test]
        public void IdentityMustMatchExactly()
        {
            var permits = new[] { Make() };
            Verify(permits, Result.WrongCompany, "A", company: "firma");
            Verify(permits, Result.WrongTrailer, "A", trailer: "N2");
            Verify(permits, Result.WrongTerminal, "A", terminal: "T2");
            Assert.AreEqual(false, permits[0].Used);
        }

        [Test]
        public void InvalidBatchNeverConsumes()
        {
            var permit = Make();
            Verify(null, Result.MissingData);
            Verify(new Permit[0], Result.NoAuthorization);
            Verify(new[] { permit, null }, Result.MissingData);
            Verify(new[] { permit, Make() }, Result.InvalidInput);
            Verify(new[] { permit }, Result.InvalidInput, minute: -1);
            Verify(new[] { permit }, Result.InvalidInput, terminal: " ");
            Verify(new[] { permit, Make("B", 20, 20) }, Result.InvalidInput);
            Verify(new[] { Make(from: -1) }, Result.InvalidInput);
            Assert.AreEqual(false, permit.Used);
        }

        [Test]
        public void OrdinalTieBreakOnlyAmongEligible()
        {
            var permits = new[] { Make("a"), Make("A", used: true), Make("Z") };
            Verify(permits, Result.Released, "Z");
            Assert.AreEqual(false, permits[0].Used);
            Assert.AreEqual(true, permits[2].Used);
        }
    }
}
