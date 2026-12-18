using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.NewsprintDoorOrder;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic visits and pallets.
    public class B4007Tests
    {
        private static readonly string[] Plan = { "Z", "A", "B" };

        private static void Expect(Verdict status, string[] stops, Pallet[] line,
            string blocked = null, string blocker = null, Feature? declared = Feature.Pallets)
        {
            var result = Check(declared, stops, line);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(blocked, result.BlockedId);
            Assert.AreEqual(blocker, result.BlockerId);
        }

        [Test]
        public void FirstBlockedAndNearestBlocker()
        {
            var stops = (string[])Plan.Clone();
            var line = new[] { new Pallet("a", "A"), new Pallet("z", "B"),
                new Pallet("p", "Z"), new Pallet("q", "B"), new Pallet("r", "A") };
            var original = (Pallet[])line.Clone();
            Expect(Verdict.Blocked, stops, line, "p", "z");
            CollectionAssert.AreEqual(original, line);
            CollectionAssert.AreEqual(Plan, stops);
        }

        [Test]
        public void MultiplePalletsPerVisitAndOrdinalIds()
        {
            Expect(Verdict.Clear, new[] { "z", "Z" }, new[] { new Pallet("x", "z"),
                new Pallet("X", "z"), new Pallet("y", "Z") },
                declared: Feature.Pallets | Feature.Refrigeration);
        }

        [Test]
        public void EqualRanksBeforeDecrease()
        {
            Expect(Verdict.Blocked, Plan, new[] { new Pallet("a", "B"),
                new Pallet("b", "B"), new Pallet("c", "A") }, "c", "b");
        }

        [Test]
        public void SinglePalletWithUnusedStops()
        {
            Expect(Verdict.Clear, Plan, new[] { new Pallet("p", "B") });
        }

        [Test]
        public void MissingDeclarationPrecedesValidation()
        {
            Expect(Verdict.Unknown, null, null, declared: null);
        }

        [Test]
        public void UnknownFlagsPrecedePlanning()
        {
            Expect(Verdict.Unknown, Plan, new[] { new Pallet("p", "Z") }, declared: (Feature)9);
        }

        [Test]
        public void NoPalletSupportPrecedesValidation()
        {
            Expect(Verdict.Incompatible, null, null, declared: Feature.None);
        }

        [Test]
        public void MissingLists()
        {
            var line = new[] { new Pallet("p", "Z") };
            Expect(Verdict.InvalidData, null, line);
            Expect(Verdict.InvalidData, new string[0], line);
            Expect(Verdict.InvalidData, Plan, null);
            Expect(Verdict.InvalidData, Plan, new Pallet[0]);
        }

        [Test]
        public void InvalidVisitDefinitions()
        {
            var line = new[] { new Pallet("p", "Z") };
            Expect(Verdict.InvalidData, new[] { "Z", "Z" }, line);
            Expect(Verdict.InvalidData, new[] { "Z", " " }, line);
            Expect(Verdict.InvalidData, new[] { "Z", null }, line);
        }

        [Test]
        public void InvalidPalletOrReference()
        {
            Expect(Verdict.InvalidData, Plan, new[] { default(Pallet) });
            Expect(Verdict.InvalidData, Plan, new[] { new Pallet(" ", "A") });
            Expect(Verdict.InvalidData, Plan, new[] { new Pallet("p", "") });
            Expect(Verdict.InvalidData, Plan, new[] { new Pallet("p", "a") });
        }

        [Test]
        public void DuplicateAfterBlockInvalidatesWholeLine()
        {
            Expect(Verdict.InvalidData, Plan, new[] { new Pallet("p", "B"),
                new Pallet("q", "Z"), new Pallet("p", "A") });
        }
    }
}
