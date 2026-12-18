using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomStops;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic stops and pallet IDs.
    public sealed class B5308Tests
    {
        private static readonly string[] Stops = { "Z", "A", "a" };

        [Test]
        public void SameStopAndNeighbouringRowsDoNotBlock()
        {
            var result = Check(Feature.Pallets | Feature.Refrigeration, Stops, new[]
            {
                new[] { new Pallet("p", "A"), new Pallet("P", "A"), new Pallet("q", "a") },
                Array.Empty<Pallet>(), new[] { new Pallet("r", "Z") }
            });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Feasible));
            Assert.That(result.Pairs, Is.Empty);
        }

        [Test]
        public void EmptyLoadHasNoBlockers()
        {
            var result = Check(Feature.Pallets, Array.Empty<string>(), Array.Empty<Pallet[]>());
            Assert.That(result.Status, Is.EqualTo(Outcome.Feasible));
            Assert.That(result.Pairs, Is.Empty);
        }

        [Test]
        public void AllInversionsAreStableAndOrdinal()
        {
            var stops = (string[])Stops.Clone();
            var row = new[] { new Pallet("b", "a"), new Pallet("B", "A"),
                new Pallet("z", "Z"), new Pallet("X", "Z") };
            var original = (Pallet[])row.Clone();
            var rows = new[] { row };
            var first = Check(Feature.Pallets, stops, rows);
            Assert.That(first.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(first.Pairs, Is.EqualTo(new[] { ("B", "X"), ("B", "z"),
                ("b", "B"), ("b", "X"), ("b", "z") }));
            Assert.That(Check(Feature.Pallets, stops, rows).Pairs, Is.EqualTo(first.Pairs));
            Assert.That(rows[0], Is.EqualTo(original));
            Assert.That(stops, Is.EqualTo(Stops));
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        public void GatePrecedesValidation(int flags, Verdict expected)
        {
            Feature? declared = flags == -1 ? (Feature?)null : (Feature)flags;
            var result = Check(declared, null, null);
            Assert.That(result.Fit, Is.EqualTo(expected));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Pairs, Is.Null);
        }

        private static void Invalid(string[] stops, params Pallet[][] rows)
        {
            var result = Check(Feature.Pallets, stops, rows);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Pairs, Is.Null);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            Invalid(null);
            Invalid(Stops, null);
            Invalid(Stops, new Pallet[][] { null });
            Invalid(new[] { "A", "A" });
            Invalid(new[] { " " });
            Invalid(Stops, new[] { new Pallet(null, "A") });
            Invalid(Stops, new[] { new Pallet("p", "") });
            Invalid(Stops, new[] { new Pallet("p", "unknown") });
            Invalid(Stops, new[] { new Pallet("p", "A") }, new[] { new Pallet("p", "Z") });
        }

        [Test]
        public void PairCountOverflowIsRejectedBeforeAllocation()
        {
            // 65537 * 65536 / 2 exceeds Int32.MaxValue.
            var stops = new string[65537];
            var row = new Pallet[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                stops[i] = i.ToString();
                row[row.Length - 1 - i] = new Pallet(stops[i], stops[i]);
            }
            Invalid(stops, row);
            Array.Reverse(row);
            Assert.That(Check(Feature.Pallets, stops, new[] { row }).Pairs, Is.Empty);
        }
    }
}
