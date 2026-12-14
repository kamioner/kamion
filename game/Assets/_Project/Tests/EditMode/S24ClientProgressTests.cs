using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class S24ClientProgressTests
    {
        // Snapshot and Delivery constructors are internal to Gameplay.
        const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

        static T Create<T>(params object[] args) =>
            (T)Activator.CreateInstance(typeof(T), Internal, null, args, null);

        // WORKING_VALUE: synthetic IDs, payments, sequence and alternative threshold.
        [TestCase(3, new int[] { 3, 2, 1, 0, 0 })] // D102
        [TestCase(2, new int[] { 2, 1, 0, 0, 0 })]
        public void Remaining_CountsSettlementsAcrossDefinitionsAndStopsAtZero(int threshold, int[] expected)
        {
            var map = new Dictionary<string, string> { ["a1"] = "A", ["a2"] = "A", ["b"] = "B" };
            var snapshot = Create<DeliveryLedger.Snapshot>(0m);
            var entries = (List<DeliveryLedger.Delivery>)typeof(DeliveryLedger.Snapshot)
                .GetField("Entries", Internal).GetValue(snapshot);
            void Add(string id, decimal? amount) =>
                entries.Add(Create<DeliveryLedger.Delivery>(Guid.NewGuid(), id, amount));

            Add("a1", null);
            Add("removed", 1m);
            for (int paid = 0; paid < expected.Length; paid++)
            {
                if (paid > 0) Add(paid == 1 ? "a1" : "a2", paid == 1 ? 0m : 1m);
                var history = new PaidClients(snapshot, map);
                int remaining = ClientProgress.Remaining(history, "A", threshold);
                TestContext.WriteLine($"threshold={threshold}, paid={paid}, remaining={remaining}");
                Assert.AreEqual(expected[paid], remaining);
                Assert.AreEqual(threshold, ClientProgress.Remaining(history, "B", threshold));
                Assert.AreEqual(1, history.Orphans.Count);
                Assert.AreEqual(paid == 0 ? 0 : 1, history.Clients.Count);
            }
        }
    }
}
