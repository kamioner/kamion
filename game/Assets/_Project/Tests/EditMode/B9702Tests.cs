using System;
using Game.Gameplay;
using NUnit.Framework;
using Paddle = Game.Gameplay.TableTennisPaddleCases.Paddle;
using Case = Game.Gameplay.TableTennisPaddleCases.Case;
using Outcome = Game.Gameplay.TableTennisPaddleCases.Outcome;

namespace Game.Tests.EditMode
{
    // Fictional tournament paddle masses and case limits in grams (WORKING_VALUE).
    public sealed class B9702Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Paddle[] TypicalPaddles() => new[]
        {
            new Paddle("junior", 158),
            new Paddle("spare", 201),
            new Paddle("match", 176),
            new Paddle("heavy", 188),
            new Paddle("youth", 149)
        };

        private static Case[] TypicalCases() => new[]
        {
            new Case("slim", 160),
            new Case("vault", 210),
            new Case("club", 180),
            new Case("tour", 190)
        };

        [Test]
        public void TypicalHeaviestFirstUsesSmallestSufficientCase()
        {
            var result = TableTennisPaddleCases.Assign(Pallets, TypicalPaddles(), TypicalCases());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(Outcome.Incomplete, result.Assignment.Status);
            CollectionAssert.AreEqual(
                new[] { ("spare", "vault"), ("heavy", "tour"), ("match", "club"), ("junior", "slim") },
                result.Assignment.Pairs);
            CollectionAssert.AreEqual(new[] { "youth" }, result.Assignment.Unsent);
        }

        [Test]
        public void EqualMassFitsCaseLimit()
        {
            var result = TableTennisPaddleCases.Assign(Pallets,
                new[] { new Paddle("edge", 180) },
                new[] { new Case("wide", 200), new Case("exact", 180) });
            Assert.AreEqual(Outcome.Complete, result.Assignment.Status);
            CollectionAssert.AreEqual(new[] { ("edge", "exact") }, result.Assignment.Pairs);
            Assert.AreEqual(0, result.Assignment.Unsent.Count);
        }

        [Test]
        public void HeavierPaddleKeepsTheOnlyTightCase()
        {
            var result = TableTennisPaddleCases.Assign(Pallets,
                new[] { new Paddle("light", 170), new Paddle("heavy", 180) },
                new[] { new Case("tight", 180), new Case("wide", 200) }).Assignment;
            CollectionAssert.AreEqual(new[] { ("heavy", "tight"), ("light", "wide") }, result.Pairs);
            Assert.AreEqual(Outcome.Complete, result.Status);
        }

        [Test]
        public void OrdinalTiesKeepAssignmentOrder()
        {
            var paddles = new[] { new Paddle("a", 170), new Paddle("Z", 170) };
            var cases = new[] { new Case("p2", 170), new Case("p10", 170) };
            var plan = TableTennisPaddleCases.Assign(Pallets, paddles, cases).Assignment;
            CollectionAssert.AreEqual(new[] { ("Z", "p10"), ("a", "p2") }, plan.Pairs);
            Assert.AreEqual(0, plan.Unsent.Count);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = TableTennisPaddleCases.Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Assignment);

            var rejected = TableTennisPaddleCases.Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Assignment);

            var unknownBits = TableTennisPaddleCases.Assign((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Assignment);

            var extra = TableTennisPaddleCases.Assign(Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Paddle>(), Array.Empty<Case>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Status);
            Assert.AreEqual(Outcome.Complete, extra.Assignment.Status);
            Assert.AreEqual(0, extra.Assignment.Pairs.Count);
        }

        [Test]
        public void InvalidDataIsDistinctFromIncomplete()
        {
            var paddle = new Paddle("ok", 160);
            var box = new Case("box", 180);
            var emptyPaddles = Array.Empty<Paddle>();
            var emptyCases = Array.Empty<Case>();

            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, null, emptyCases).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, emptyPaddles, null).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, new[] { paddle, paddle }, emptyCases).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, emptyPaddles, new[] { box, box }).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, new[] { new Paddle(" ", 160) }, emptyCases).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, new[] { new Paddle(" ok", 160) }, emptyCases).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, emptyPaddles, new[] { new Case(null, 180) }).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, new[] { new Paddle("ok", 0) }, emptyCases).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, emptyPaddles, new[] { new Case("box", -1) }).Assignment.Status);
            Assert.AreEqual(Outcome.InvalidData,
                TableTennisPaddleCases.Assign(Pallets, new[] { default(Paddle) }, emptyCases).Assignment.Status);

            var missing = TableTennisPaddleCases.Assign(Pallets,
                new[] { new Paddle("over", 220) }, new[] { box }).Assignment;
            Assert.AreEqual(Outcome.Incomplete, missing.Status);
            Assert.AreEqual(0, missing.Pairs.Count);
            CollectionAssert.AreEqual(new[] { "over" }, missing.Unsent);
        }

        [Test]
        public void RepeatDoesNotMutateInputsAndMaxMassFits()
        {
            var paddles = TypicalPaddles();
            var cases = TypicalCases();
            var originalPaddles = (Paddle[])paddles.Clone();
            var originalCases = (Case[])cases.Clone();
            var first = TableTennisPaddleCases.Assign(Pallets, paddles, cases);
            var second = TableTennisPaddleCases.Assign(Pallets, paddles, cases);
            CollectionAssert.AreEqual(first.Assignment.Pairs, second.Assignment.Pairs);
            CollectionAssert.AreEqual(first.Assignment.Unsent, second.Assignment.Unsent);
            CollectionAssert.AreEqual(originalPaddles, paddles);
            CollectionAssert.AreEqual(originalCases, cases);

            var max = TableTennisPaddleCases.Assign(Pallets,
                new[] { new Paddle("max", long.MaxValue), new Paddle("one", 1) },
                new[] { new Case("cap", long.MaxValue), new Case("tiny", 1) }).Assignment;
            Assert.AreEqual(Outcome.Complete, max.Status);
            CollectionAssert.AreEqual(new[] { ("max", "cap"), ("one", "tiny") }, max.Pairs);
        }
    }
}
