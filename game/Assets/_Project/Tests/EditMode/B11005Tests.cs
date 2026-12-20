using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetStandSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional widths in mm.
    public class B11005Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReportsPairsAndShortagesInWidthOrder()
        {
            var answer = Assign(Pallets, new[] { ("d", 900), ("b", 500), ("c", 700), ("a", 300) },
                new[] { ("wide", 600, 800), ("expired", 350, 400), ("small", 500, 500) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            CollectionAssert.AreEqual(new[] { ("b", "small"), ("c", "wide") }, answer.Result.Pairs);
            CollectionAssert.AreEqual(new[] { "a", "d" }, answer.Result.Missing);
        }

        [Test]
        public void SavesUniversalStandForWiderScreen()
        {
            var plan = Assign(Pallets, new[] { ("wide", 1200), ("small", 600) },
                new[] { ("A", 600, 1200), ("Z", 500, 600) }).Result;
            CollectionAssert.AreEqual(new[] { ("small", "Z"), ("wide", "A") }, plan.Pairs);
            Assert.IsEmpty(plan.Missing);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutMutatingInputs()
        {
            var screens = new[] { ("a", int.MaxValue), ("Z", int.MaxValue), ("z", int.MaxValue) };
            var stands = new[] { ("a", 2, int.MaxValue), ("Z", 1, int.MaxValue) };
            var first = Assign(Pallets, screens, stands).Result;
            var second = Assign(Pallets, screens, stands).Result;
            CollectionAssert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, first.Pairs);
            CollectionAssert.AreEqual(new[] { "z" }, first.Missing);
            CollectionAssert.AreEqual(first.Pairs, second.Pairs);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
            Assert.AreEqual("a", screens[0].Item1);
            Assert.AreEqual("a", stands[0].Item1);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Assign(null, null, null);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var screens = new[] { ("p", 600) };
            var stands = new[] { ("s", 500, 700) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, stands));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, screens, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 600) }, stands));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("p", 0) }, stands));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { screens[0], screens[0] }, stands));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, screens, new[] { stands[0], stands[0] }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, screens, new[] { ("", 1, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, screens, new[] { ("s", 0, 600) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, screens, new[] { ("s", 700, 600) }));
        }
    }
}
