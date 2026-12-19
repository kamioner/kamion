using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.LibraryRunRedirect;

namespace Game.Tests.EditMode
{
    public class B8611Tests
    {
        // WORKING_VALUE: fictional branches, reservations and branch-local lockers.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static R.Assignment[] Manifest() => new[]
        {
            new R.Assignment("a", "A", "1"),
            new R.Assignment("K", "B", "3"),
            new R.Assignment("Z", "A", "2"),
            new R.Assignment("M", "A", "4")
        };

        [Test]
        public void ExactFitUsesOrdinalIdsAndKeepsManifestOrder()
        {
            var original = Manifest();
            var ids = new[] { "a", "Z" };
            var free = new[] { "2", "10" };
            var result = R.Apply(Pallets, "A", "B", original, ids, free);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(R.Outcome.Redirected, result.Status);
            Assert.AreEqual(new[]
            {
                new R.Assignment("a", "B", "2"),
                new R.Assignment("K", "B", "3"),
                new R.Assignment("Z", "B", "10"),
                new R.Assignment("M", "A", "4")
            }, result.Assignments);
            Assert.AreEqual(Manifest(), original);
            Assert.AreEqual(new[] { "a", "Z" }, ids);
            Assert.AreEqual(new[] { "2", "10" }, free);
        }

        [Test]
        public void OneShortPreservesEveryAssignment()
        {
            var original = Manifest();
            var result = R.Apply(Pallets, "A", "B", original, new[] { "a", "Z" }, new[] { "2" });
            Assert.AreEqual(R.Outcome.InsufficientLockers, result.Status);
            Assert.AreEqual(Manifest(), original);
            original[0] = default;
            Assert.AreEqual(Manifest(), result.Assignments);
        }

        [Test]
        public void InvalidDataPrecedesCapacityCheck()
        {
            void Invalid(R.Assignment[] rows, string[] ids, string[] free, string target = "B")
            {
                var result = R.Apply(Pallets, "A", target, rows, ids, free);
                Assert.AreEqual(R.Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Assignments);
            }

            var one = new[] { "Z" };
            var none = System.Array.Empty<string>();
            Invalid(null, one, none);
            Invalid(Manifest(), null, none);
            Invalid(Manifest(), one, null);
            Invalid(Manifest(), none, none);
            Invalid(Manifest(), one, none, "A");
            Invalid(Manifest(), one, none, " ");
            Invalid(Manifest(), new[] { "Z", "Z" }, none);
            Invalid(Manifest(), new[] { "z" }, none);
            Invalid(Manifest(), new[] { "K" }, none);
            Invalid(Manifest(), one, new[] { "3" });
            Invalid(Manifest(), one, new[] { "2", "2" });
            Invalid(Manifest(), one, new[] { " " });
            var rows = Manifest();
            rows[0] = new R.Assignment("Z", "A", "1");
            Invalid(rows, one, none);
            rows[0] = new R.Assignment("a", "A", "2");
            Invalid(rows, one, none);
            rows[0] = default;
            Invalid(rows, one, none);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = R.Apply(null, null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Assignments);
            var blocked = R.Apply(CargoFit.Feature.None, null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Assignments);
        }

        [Test]
        public void RepeatedAndReversedRequestsUseSameLockers()
        {
            var rows = Manifest();
            var ids = new[] { "Z", "a" };
            var free = new[] { "9", "2", "1" };
            var first = R.Apply(Pallets, "A", "B", rows, ids, free);
            Assert.AreEqual("1", first.Assignments[2].LockerId);
            Assert.AreEqual("2", first.Assignments[0].LockerId);
            Assert.AreEqual(first.Assignments, R.Apply(Pallets, "A", "B", rows, ids, free).Assignments);
            System.Array.Reverse(ids);
            System.Array.Reverse(free);
            Assert.AreEqual(first.Assignments, R.Apply(Pallets, "A", "B", rows, ids, free).Assignments);
        }
    }
}
