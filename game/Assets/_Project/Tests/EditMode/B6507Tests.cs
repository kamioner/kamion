using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B6507Tests
    {
        // WORKING_VALUE: synthetic pallet IDs and layouts, doors first.
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void LastTargetPerRowAndSharedBlocker()
        {
            var rows = new[]
            {
                new[] { "z", "T", "A", "U", "behind" },
                new[] { "z", "a", "V" },
                new[] { "unused" },
                Array.Empty<string>()
            };
            var targets = new[] { "V", "T", "U" };
            var result = CinemaUnload.Check(Fit | CargoFit.Feature.Refrigeration, rows, targets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "A", "a", "z" }, result.Blockers);
            CollectionAssert.AreEqual(result.Blockers, CinemaUnload.Check(Fit, rows, targets).Blockers);
            CollectionAssert.AreEqual(new[] { "z", "T", "A", "U", "behind" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "V", "T", "U" }, targets);
        }

        [Test]
        public void SharedTargetRequiresAccessInBothRows()
        {
            var rows = new[] { new[] { "B", "T" }, new[] { "A", "T" } };
            CollectionAssert.AreEqual(new[] { "A", "B" },
                CinemaUnload.Check(Fit, rows, new[] { "T" }).Blockers);
        }

        [Test]
        public void DirectAccessAndEmptyStop()
        {
            var rows = new[] { new[] { "T", "U", "Z" } };
            Assert.IsEmpty(CinemaUnload.Check(Fit, rows, new[] { "T", "U" }).Blockers);
            Assert.IsEmpty(CinemaUnload.Check(Fit, rows, Array.Empty<string>()).Blockers);
            Assert.IsEmpty(CinemaUnload.Check(Fit, Array.Empty<string[]>(), Array.Empty<string>()).Blockers);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = CinemaUnload.Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Blockers);
            var unsupported = CinemaUnload.Check((CargoFit.Feature)int.MaxValue, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Blockers);
            var incompatible = CinemaUnload.Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Blockers);
        }

        [Test]
        public void RejectsMalformedRowsEvenBeyondTarget()
        {
            var target = new[] { "T" };
            Assert.Throws<ArgumentNullException>(() => CinemaUnload.Check(Fit, null, target));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, new string[][] { null }, target));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, new[] { new[] { "T", null } }, target));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, new[] { new[] { "T", "A", "A" } }, target));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, new[] { new[] { " T" } }, target));
        }

        [Test]
        public void RejectsMissingDuplicateOrBlankTargets()
        {
            var rows = new[] { new[] { "T" } };
            Assert.Throws<ArgumentNullException>(() => CinemaUnload.Check(Fit, rows, null));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, rows, new[] { "t" }));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, rows, new[] { "T", "T" }));
            Assert.Throws<ArgumentException>(() => CinemaUnload.Check(Fit, rows, new[] { " " }));
        }
    }
}
