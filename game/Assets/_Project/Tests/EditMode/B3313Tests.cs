using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LibraryRepairSort;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample codes, destinations, IDs and capacities.
    public class B3313Tests
    {
        static readonly (string Code, string WorkshopId)[] Rules =
            { ("Z", "binding"), ("A", "paper"), ("B", "binding") };

        static (string Id, IReadOnlyList<string> Codes) Book(string id, params string[] codes)
            => (id, codes);

        [Test]
        public void PriorityBeatsScanOrder()
        {
            var codes = new[] { "A", "Z" };
            var books = new[] { Book("a", codes), Book("Z", "Z", "A"), Book("b", "B", "B") };
            var result = Sort(Feature.Pallets, Rules, books, "manual", "shelf");
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(1, result.Groups.Count);
            Assert.AreEqual(new[] { "Z", "a", "b" }, result.Groups["binding"]);
            Assert.AreEqual(new[] { "A", "Z" }, codes);
            Assert.AreEqual("a", books[0].Id);
        }

        [Test]
        public void UnknownOverridesKnownAndCleanBooksGoToShelf()
        {
            var books = new[] { Book("1", "Z", "?"), Book("2", "?", "A"), Book("3"), Book("4", "A") };
            var result = Sort(Feature.Pallets, Rules, books, "manual", "shelf", 2);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(new[] { "1", "2" }, result.Groups["manual"]);
            Assert.AreEqual(new[] { "3" }, result.Groups["shelf"]);
            Assert.AreEqual(new[] { "4" }, result.Groups["paper"]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Sort(null, null, null, null, null).Outcome);
            Assert.AreEqual(Status.Incompatible, Sort(Feature.None, null, null, null, null).Outcome);
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, null, null, null, null).Outcome);
        }

        [Test]
        public void RejectsAmbiguousOrMissingData()
        {
            var books = new[] { Book("1") };
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, Rules, books, "m", "s", -1).Outcome);
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, Rules, new[] { Book(" ") }, "m", "s").Outcome);
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, Rules, new[] { Book("1", "?", "") }, "m", "s").Outcome);
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, Rules, new[] { Book("1"), Book("1") }, "m", "s", 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Sort(Feature.Pallets, new[] { ("A", "x"), ("A", "y") }, books, "m", "s").Outcome);
        }

        [Test]
        public void CapacityFailureIsAtomic()
        {
            var books = new[] { Book("1", "Z"), Book("2", "B"), Book("3") };
            var result = Sort(Feature.Pallets, Rules, books, "m", "s", 1);
            Assert.AreEqual(Status.NoSolution, result.Outcome);
            Assert.AreEqual(0, result.Groups.Count);
            Assert.AreEqual(Status.Success, Sort(Feature.Pallets, Rules, books, "m", "s", int.MaxValue).Outcome);
        }
    }
}
