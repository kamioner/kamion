using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rows and route, first pallet nearest the doors.
    public class B10411Tests
    {
        const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void RouteRestoresRowsAndRepeatsWithoutMutatingInputs()
        {
            var rows = new Dictionary<string, string[]>
            {
                ["a"] = new[] { "K", "L" },
                ["Z"] = new[] { "Y", "B", "A", "C", "T" },
                ["b"] = new[] { "H" }
            };
            var route = new[]
            {
                ("z", new[] { "L", "C", "B" }),
                ("a", new[] { "T" }),
                ("end", new[] { "A", "Y" })
            };
            for (int pass = 0; pass < 2; pass++)
            {
                var plan = Plan(Equipment, rows, route);
                Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Fit);
                Assert.AreEqual(Outcome.Success, plan.Status);
                Assert.AreEqual(3, plan.Stops.Count);
                Check(plan.Stops[0], "z", "Y,A,K", "B,C,L");
                Check(plan.Stops[1], "a", "Y,A", "T");
                Check(plan.Stops[2], "end", "", "Y,A");
                Assert.AreEqual("Y,B,A,C,T", string.Join(",", rows["Z"]));
                Assert.AreEqual("K,L", string.Join(",", rows["a"]));
                Assert.AreEqual("L,C,B", string.Join(",", route[0].Item2));
            }
        }

        static void Check(Unload step, string stop, string temporary, string delivered)
        {
            Assert.AreEqual(stop, step.StopId);
            Assert.AreEqual(temporary, string.Join(",", step.Temporary));
            Assert.AreEqual(delivered, string.Join(",", step.Delivered));
        }

        [Test]
        public void SharedBlockerIsRemovedOnce()
        {
            var rows = new Dictionary<string, string[]> { ["R"] = new[] { "X", "P", "Q" } };
            var plan = Plan(Equipment, rows, new[] { ("S", new[] { "Q", "P" }) });
            Check(plan.Stops[0], "S", "X", "P,Q");
        }

        [Test]
        public void InvalidManifestAndDuplicateRequestsGiveNoPlan()
        {
            var rows = new Dictionary<string, string[]> { ["R"] = new[] { "P" } };
            var route = new[] { ("S", new[] { "P" }) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { (" ", new[] { "P" }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { route[0], ("T", new[] { "P" }) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { route[0], ("S", new string[0]) }).Status);
            rows.Add("B", new[] { "P" });
            var duplicate = Plan(Equipment, rows, route);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Stops);
        }

        [Test]
        public void MissingPalletRejectsWholeRoute()
        {
            var rows = new Dictionary<string, string[]> { ["R"] = new[] { "P" } };
            var plan = Plan(Equipment, rows, new[] { ("S", new[] { "P" }), ("T", new[] { "Q" }) });
            Assert.AreEqual(Outcome.Infeasible, plan.Status);
            Assert.IsNull(plan.Stops);
        }

        [Test]
        public void CargoFitPrecedesManifestValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknown.Status);
            Assert.IsNull(unknown.Stops);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Stops);
        }
    }
}
