using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BalloonMeetRadios;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture IDs and declarations.
    public class B7310Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Assignment[] Plan = { new Assignment("01", "A"), new Assignment("02", "B") };

        static Suitcase Bag(string id, string team, params string[] serials)
            => new Suitcase(id, team, Seal.Intact, serials);

        [Test]
        public void CompleteDelivery()
        {
            var delivery = Check(Pallets | CargoFit.Feature.LooseBulk, Plan,
                new[] { Bag("b", "B", "02"), Bag("a", "A", "01") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, delivery.Status);
            Assert.IsEmpty(delivery.Result.Missing);
            Assert.IsEmpty(delivery.Result.Misassigned);
            Assert.IsEmpty(delivery.Result.Rejected);
        }

        [Test]
        public void UntrustedContentsNeverCount()
        {
            var report = Check(Pallets, Plan, new[] {
                new Suitcase("z", "B", Seal.Broken, new[] { "01", "02" }),
                new Suitcase("a", "B", Seal.Missing, new[] { "02" }),
                new Suitcase("c", "A", Seal.Missing, null), Bag("b", "A", "01")
            }).Result;
            CollectionAssert.AreEqual(new[] { ("z", Seal.Broken), ("a", Seal.Missing), ("c", Seal.Missing) }, report.Rejected);
            CollectionAssert.AreEqual(new[] { Plan[1] }, report.Missing);
            Assert.IsEmpty(report.Misassigned);
        }

        [Test]
        public void RepeatableScanOrderAndOrdinalMissing()
        {
            var plan = new[] { new Assignment("a", "A"), Plan[0], new Assignment("Z", "B"), Plan[1] };
            var bags = new[] { Bag("z", "B", "01", "00"), Bag("a", "A", "02") };
            var first = Check(Pallets, plan, bags).Result;
            var again = Check(Pallets, plan, bags).Result;
            CollectionAssert.AreEqual(new[] { new Assignment("Z", "B"), new Assignment("a", "A") }, first.Missing);
            CollectionAssert.AreEqual(new[] { ("z", "01", "B", "A"), ("z", "00", "B", (string)null),
                ("a", "02", "A", "B") }, first.Misassigned);
            CollectionAssert.AreEqual(first.Missing, again.Missing);
            CollectionAssert.AreEqual(first.Misassigned, again.Misassigned);
            Assert.AreEqual("a", plan[0].Serial);
            Assert.AreEqual("z", bags[0].Id);
            Assert.AreEqual("01", bags[0].Serials[0]);
        }

        [Test]
        public void BlockedCourses()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var unsupported = Check((CargoFit.Feature)128 | Pallets, Plan, Array.Empty<Suitcase>());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            var blocked = Check(CargoFit.Feature.None, Plan, Array.Empty<Suitcase>());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void DuplicateDefinitionsAndScans()
        {
            var one = Bag("x", "A", "01");
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { Plan[0], new Assignment("01", "B") }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { one, Bag("x", "B") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { Bag("x", "A", "01", "01") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { one, Bag("y", "B", "01") }));
        }

        [Test]
        public void InvalidInputs()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, Array.Empty<Suitcase>()));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Plan, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { default(Assignment) }, Array.Empty<Suitcase>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { Bag(" ", "A") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { Bag("x", null) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { Bag("x", "A", "01 ") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Plan, new[] { Bag("x", "A", null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Plan, new[] { new Suitcase("x", "A", (Seal)99, null) }));
        }
    }
}
