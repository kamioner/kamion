using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Band = Game.Gameplay.FerryFare.Band;
using Status = Game.Gameplay.FerryFare.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2209Tests
    {
        // WORKING_VALUE
        const Feature p = Feature.Pallets;
        const Feature both = p | Feature.Refrigeration;
        static readonly Band[] tariff = { new Band(16000, 12000), new Band(20000, 15000) };

        [Test]
        public void Equal()
        {
            var result = FerryFare.Quote(p, p, 16000, 1, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Quoted, 16000, 12000)));
        }

        [Test]
        public void Beyond()
        {
            var result = FerryFare.Quote(p, p, 20001, 1, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.OutsideTariff, null, null)));
        }

        [Test]
        public void ThreeDrivers()
        {
            var result = FerryFare.Quote(p, p, 16001, 3, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Quoted, 20000, 16500)));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = FerryFare.Quote(p, null, 16000, 1, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Unknown, null, null)));
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = FerryFare.Quote(p, Feature.None, 16000, 1, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Incompatible, null, null)));
        }

        [Test]
        public void AllFlags()
        {
            var result = FerryFare.Quote(both, both, 20000, 2, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Quoted, 20000, 15750)));
        }

        [Test]
        public void MissingFlag()
        {
            var result = FerryFare.Quote(both, p, 16000, 1, tariff, 750);
            Assert.That(result, Is.EqualTo(Expected(Status.Incompatible, null, null)));
        }

        [Test]
        public void Free()
        {
            var result = FerryFare.Quote(p, p, 1, 2, new[] { new Band(1, 0) }, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Quoted, 1, 0)));
        }

        [Test]
        public void MissingFee()
        {
            var result = FerryFare.Quote(p, p, 1, 2, tariff, null);
            Assert.That(result, Is.EqualTo(Expected(Status.Unknown, null, null)));
        }

        [Test]
        public void MissingLength()
        {
            var result = FerryFare.Quote(p, p, null, 1, tariff, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Unknown, null, null)));
        }

        [Test]
        public void ZeroLength()
        {
            var result = FerryFare.Quote(p, p, 0, 1, tariff, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void ZeroDrivers()
        {
            var result = FerryFare.Quote(p, p, 1, 0, tariff, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void NegativeFee()
        {
            var result = FerryFare.Quote(p, p, 1, 1, tariff, -1);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void Duplicate()
        {
            var result = FerryFare.Quote(p, p, 1, 1, new[] { tariff[0], tariff[0] }, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void Descending()
        {
            var result = FerryFare.Quote(p, p, 1, 1, new[] { tariff[1], tariff[0] }, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void NegativeBase()
        {
            var result = FerryFare.Quote(p, p, 1, 1, new[] { new Band(1, -1) }, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Invalid, null, null)));
        }

        [Test]
        public void MissingBase()
        {
            var result = FerryFare.Quote(p, p, 1, 1, new[] { new Band(1, null) }, 0);
            Assert.That(result, Is.EqualTo(Expected(Status.Unknown, null, null)));
        }

        [Test]
        public void MultiplyOverflow()
        {
            var result = FerryFare.Quote(p, p, 1, 3, tariff, long.MaxValue);
            Assert.That(result, Is.EqualTo(Expected(Status.Overflow, 16000, null)));
        }

        [Test]
        public void AddOverflow()
        {
            var result = FerryFare.Quote(p, p, 1, 2, tariff, long.MaxValue);
            Assert.That(result, Is.EqualTo(Expected(Status.Overflow, 16000, null)));
        }

        static (Status, int?, long?) Expected(Status status, int? limit, long? price)
            => (status, limit, price);
    }
}
