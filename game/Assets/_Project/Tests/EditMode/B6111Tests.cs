using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourLabels;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe stanowiska, okazy i wersje opisów.
    public class B6111Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static Label[] Plan() => new[]
        {
            new Label("a", "X", 2), new Label("B", "Y", 1), new Label("C", "Z", int.MaxValue)
        };

        [Test]
        public void CorrectInPlanOrder()
        {
            var scans = Plan();
            Array.Reverse(scans);
            var check = Check(Load | CargoFit.Feature.LooseBulk, Plan(), scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            CollectionAssert.AreEqual(new[] { ("a", Condition.Correct), ("B", Condition.Correct),
                ("C", Condition.Correct) }, check.Result.Stations);
            Assert.IsEmpty(check.Result.Swaps);
        }

        [Test]
        public void MissingForeignAndOld()
        {
            var report = Check(Load, Plan(), new[] { new Label("B", "y", 1), new Label("C", "Z", 1) }).Result;
            CollectionAssert.AreEqual(new[] { ("a", Condition.Empty), ("B", Condition.Foreign),
                ("C", Condition.Outdated) }, report.Stations);
            Assert.IsEmpty(report.Swaps);
        }

        [Test]
        public void NewerVersionIsDistinct()
        {
            var report = Check(Load, Plan(), new[] { new Label("B", "Y", int.MaxValue) }).Result;
            Assert.AreEqual(Condition.Newer, report.Stations[1].State);
        }

        [Test]
        public void ReciprocalOnlyOnceAndRepeatable()
        {
            var plan = Plan();
            var scans = new[] { new Label("B", "X", 1), new Label("a", "Y", 1) };
            var before = (Label[])scans.Clone();
            var first = Check(Load, plan, scans).Result;
            var second = Check(Load, plan, scans).Result;
            CollectionAssert.AreEqual(new[] { ("B", "a") }, first.Swaps);
            CollectionAssert.AreEqual(first.Swaps, second.Swaps);
            CollectionAssert.AreEqual(first.Stations, second.Stations);
            CollectionAssert.AreEqual(before, scans);
            CollectionAssert.AreEqual(Plan(), plan);
        }

        [Test]
        public void ThreeCycleIsNotAPair()
        {
            var report = Check(Load, Plan(), new[] { new Label("a", "Y", 1),
                new Label("B", "Z", 1), new Label("C", "X", 1) }).Result;
            Assert.IsEmpty(report.Swaps);
            CollectionAssert.AreEqual(new[] { ("a", Condition.Foreign), ("B", Condition.Foreign),
                ("C", Condition.Foreign) }, report.Stations);
        }

        [Test]
        public void CargoBlocksBeforeValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var check = Check(feature, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, check.Status);
                Assert.IsNull(check.Result);
            }
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = Array.Empty<Label>();
            var x = Plan()[0];
            Assert.Throws<ArgumentNullException>(() => Check(Load, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(Load, Plan(), null));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { x, new Label("a", "W", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { x, new Label("D", "X", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Check(Load, Plan(), new[] { x, x }));
            Assert.Throws<ArgumentException>(() => Check(Load, Plan(), new[] { new Label("A", "X", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Label(null, "X", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Check(Load, Plan(), new[] { new Label("a", " ", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, new[] { new Label("a", "X", 0) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, Plan(), new[] { new Label("a", "X", int.MinValue) }));
        }
    }
}
