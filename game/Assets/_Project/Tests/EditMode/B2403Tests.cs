using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Outcome = Game.Gameplay.RailLift.Outcome;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2403Tests
    {
        // WORKING_VALUE: fictional methods and player ranks.
        static readonly string[] Both = { "B", "A" };
        static readonly string[] A = { "A" };
        static readonly string[] B = { "B" };
        static readonly (string, int)[] Prefs = { ("B", 0), ("A", 1) };

        [Test]
        public void Split()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, B, Prefs);
            Assert.AreEqual(Outcome.NoCommonMethod, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Fallback()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, Both, Prefs);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("A", result.MethodId);
        }

        [Test]
        public void Preferred()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, Both, Both, Prefs);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("B", result.MethodId);
        }

        [Test]
        public void Tie()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, Both, Both, new[] { ("B", 1), ("A", 1) });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("A", result.MethodId);
        }

        [Test]
        public void MaxRank()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, Both, Both, new[] { ("B", int.MaxValue) });
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("B", result.MethodId);
        }

        [Test]
        public void TrailerLimits()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, B, Both, A, Prefs);
            Assert.AreEqual(Outcome.NoCommonMethod, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Unknown()
        {
            Assert.AreEqual(Verdict.Unknown, CargoFit.Check(Feature.Pallets, null).Status);
            var result = RailLift.Select(null, Both, A, B, Prefs);
            Assert.AreEqual(Outcome.MissingData, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void None()
        {
            Assert.AreEqual(Verdict.Incompatible, CargoFit.Check(Feature.Pallets, Feature.None).Status);
            var result = RailLift.Select(Feature.None, Both, A, B, Prefs);
            Assert.AreEqual(Outcome.CargoIncompatible, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void BadFlags()
        {
            Assert.AreEqual(Verdict.Unknown, CargoFit.Check(Feature.Pallets, (Feature)8).Status);
            var result = RailLift.Select((Feature)8, Both, A, B, Prefs);
            Assert.AreEqual(Outcome.MissingData, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Missing()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, null, B, Prefs);
            Assert.AreEqual(Outcome.MissingData, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Empty()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, Array.Empty<string>(), Prefs);
            Assert.AreEqual(Outcome.NoCommonMethod, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Duplicate()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, new[] { "B", "B" }, Prefs);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Blank()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, new[] { " " }, B, Prefs);
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Negative()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, B, new[] { ("B", -1) });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Conflict()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, B, new[] { ("A", 1), ("A", 2) });
            Assert.AreEqual(Outcome.InvalidInput, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }

        [Test]
        public void Ordinal()
        {
            Assert.AreEqual(Verdict.Compatible, CargoFit.Check(Feature.Pallets, Feature.Pallets).Status);
            var result = RailLift.Select(Feature.Pallets, Both, A, new[] { "a" }, Prefs);
            Assert.AreEqual(Outcome.NoCommonMethod, result.Status);
            Assert.AreEqual(null, result.MethodId);
        }
    }
}
