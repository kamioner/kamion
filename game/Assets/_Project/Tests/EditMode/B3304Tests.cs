using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LibraryEditionSwap;

namespace Game.Tests.EditMode
{
    public class B3304Tests
    {
        // WORKING_VALUE: synthetic reservation and inventory.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] editions = { "W1", "W2" };

        static Copy Book(string id, string edition = "W1", string format = "druk",
            bool available = true, bool repair = false) =>
            new Copy(id, edition, format, available, repair);

        static void Check((Outcome Status, string CopyId, int? PreferenceIndex) actual,
            Outcome status, string id = null, int? index = null)
        {
            Assert.AreEqual(status, actual.Status);
            Assert.AreEqual(id, actual.CopyId);
            Assert.AreEqual(index, actual.PreferenceIndex);
        }

        [Test]
        public void WrongFormatFallsBackToSecondEdition()
        {
            Check(Select(Pallets, editions, "druk", new[] { Book("A", "W1", "audio"), Book("B", "W2") }),
                Outcome.Selected, "B", 1);
        }

        [Test]
        public void PreferenceBeatsIdAndInputOrder()
        {
            var copies = new[] { Book("A", "W2"), Book("Z") };
            Check(Select(Pallets, editions, "druk", copies), Outcome.Selected, "Z", 0);
            Assert.AreEqual("A", copies[0].Id);
            Assert.AreEqual("W1", editions[0]);
        }

        [Test]
        public void TiesUseOrdinalId()
        {
            Check(Select(Pallets, editions, "druk", new[] { Book("a"), Book("Z") }), Outcome.Selected, "Z", 0);
        }

        [Test]
        public void NoEligibleCopy()
        {
            Check(Select(Pallets, editions, "druk", new[] {
                Book("A", repair: true), Book("B", available: false), Book("C", "W3")
            }), Outcome.NoMatch);
        }

        [Test]
        public void EmptyInventory()
        {
            Check(Select(Pallets, editions, "druk", new Copy[0]), Outcome.NoMatch);
        }

        [Test]
        public void InvalidIdAfterMatch()
        {
            Check(Select(Pallets, editions, "druk", new[] { Book("A"), Book(" ", repair: true) }), Outcome.InvalidInput);
        }

        [Test]
        public void DuplicateCopy()
        {
            Check(Select(Pallets, editions, "druk", new[] { Book("A"), Book("A", "W2") }), Outcome.InvalidInput);
        }

        [Test]
        public void DuplicateEdition()
        {
            Check(Select(Pallets, new[] { "W1", "W1" }, "druk", new Copy[0]), Outcome.InvalidInput);
        }

        [Test]
        public void MissingFormat()
        {
            Check(Select(Pallets, editions, null, new Copy[0]), Outcome.InvalidInput);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            Check(Select(null, null, null, null), Outcome.Unknown);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            Check(Select(CargoFit.Feature.None, null, null, null), Outcome.Incompatible);
        }
    }
}
