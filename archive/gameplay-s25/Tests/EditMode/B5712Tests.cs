using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.LaneSpareSwap;

namespace Game.Tests.EditMode
{
    public class B5712Tests
    {
        // WORKING_VALUE: synthetic serials, revisions and report IDs.
        private static readonly Part A = new Part("A", 0);
        private static readonly Part B = new Part("B", int.MaxValue);
        private const Feature Pallets = Feature.Pallets;

        private static (string Id, IReadOnlyList<Part> Allowed) Request(string id, params Part[] options)
            => (id, options);

        [Test]
        public void PriorityFallbackAndOrdinalSerialAreRepeatable()
        {
            var stock = new[] { ("a", A), ("1", B), ("Z", A) };
            var options = new[] { new Part("A", 1), A, B };
            var reports = new[] { Request("z", options), Request("x", A), Request("a", A, B) };
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Allocate(Pallets | Feature.Refrigeration, stock, reports);
                Assert.AreEqual(Verdict.Compatible, result.Status);
                Assert.AreEqual(new[] { ("z", "Z"), ("x", "a"), ("a", "1") }, result.Outcome.Issued);
                Assert.IsEmpty(result.Outcome.Open);
            }
            Assert.AreEqual(new[] { ("a", A), ("1", B), ("Z", A) }, stock);
            Assert.AreEqual(new[] { new Part("A", 1), A, B }, options);
            Assert.AreEqual("z", reports[0].Id);
        }

        [Test]
        public void FirstReportWinsAndOpenReplayStaysSingle()
        {
            var result = Allocate(Pallets, new[] { ("S", A) },
                new[] { Request("z", A), Request("b", A), Request("a"), Request("b", A) }).Outcome;
            Assert.AreEqual(new[] { ("z", "S") }, result.Issued);
            Assert.AreEqual(new[] { "b", "a" }, result.Open);
        }

        [Test]
        public void IssuedReplayDoesNotTakeSecondSerial()
        {
            var result = Allocate(Pallets, new[] { ("1", A), ("2", A) },
                new[] { Request("x", A), Request("x", A), Request("X", A) }).Outcome;
            Assert.AreEqual(new[] { ("x", "1"), ("X", "2") }, result.Issued);
            Assert.IsEmpty(result.Open);
        }

        [Test]
        public void ExactCodeAndRevisionRequired()
        {
            var result = Allocate(Pallets, new[] { ("S", B) },
                new[] { Request("x", new Part("b", int.MaxValue), new Part("B", 0)) }).Outcome;
            Assert.IsEmpty(result.Issued);
            Assert.AreEqual(new[] { "x" }, result.Open);
        }

        [Test]
        public void EmptyStockIsFeasibleInput()
        {
            var result = Allocate(Pallets, Array.Empty<(string, Part)>(), new[] { Request("x", A) }).Outcome;
            Assert.IsEmpty(result.Issued);
            Assert.AreEqual(new[] { "x" }, result.Open);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (var declaration in new Feature?[] { null, (Feature)8 | Pallets })
            {
                var result = Allocate(declaration, null, null);
                Assert.AreEqual(Verdict.Unknown, result.Status);
                Assert.IsNull(result.Outcome);
            }
            var missing = Allocate(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Outcome);
        }

        [Test]
        public void RejectsMissingData()
        {
            var stock = new[] { ("S", A) };
            var reports = new[] { Request("x", A) };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, reports));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, stock, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { (" ", A) }, reports));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { Request(null, A) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { Request("x", null) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { ("S", default(Part)) }, reports));
        }

        [Test]
        public void RejectsDuplicatesConflictsAndInvalidTailEvenAfterMatch()
        {
            var stock = new[] { ("S", A) };
            var reports = new[] { Request("x", A) };
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { ("S", A), ("S", B) }, reports));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { Request("x", A, A) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock,
                new[] { Request("x", A, B), Request("x", B, A) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock,
                new[] { Request("x", A, new Part("B", -1)) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock,
                new[] { Request("x", A, new Part(" ", 0)) }));
        }
    }
}
