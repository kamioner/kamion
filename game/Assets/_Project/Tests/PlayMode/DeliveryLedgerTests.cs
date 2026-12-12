using System;
using System.IO;
using System.Linq;
using Game.Core.Navigation;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using Result = Game.Gameplay.DeliveryLedger.Result;

namespace Game.Tests
{
    public sealed class DeliveryLedgerTests
    {
        const decimal S = 100m, W = 12.25m;
        const string T = "synthetic";
        string directory;
        string PathName => Path.Combine(directory, "ledger");
        DeliveryLedger Open() => new DeliveryLedger(PathName);

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, true);

        void Check(Guid id, decimal balance, decimal? payment)
        {
            var state = Open().Read();
            Assert.AreEqual(balance, state.Balance);
            var entry = state.Deliveries.Single(item => item.Id == id);
            Assert.AreEqual(T, entry.DefinitionId);
            Assert.AreEqual(payment, entry.Payment);
        }

        [Test]
        public void ArrivalDoesNotSettle()
        {
            var id = Open().Accept(T, S);
            Check(id, S, null);
            var path = new RoutePath(2, 1) { Count = 2 };
            path.Points[1] = new Vector2(0, 100);
            path.S[1] = 100;
            var guidance = new NavGuidance();
            new RouteTracker().Update(path, path.Points[1], 0, 0, 0, ref guidance);
            Assert.IsTrue(guidance.Arrived);
            Check(id, S, null);
        }

        [Test]
        public void RetryAfterCommitPreservesOriginalPaymentEvenAfterReopen()
        {
            var ledger = Open();
            var id = ledger.Accept(T, S);
            Assert.AreEqual(Result.Paid, ledger.ConfirmUnload(id, W));
            Check(id, S + W, W);
            Assert.AreEqual(Result.AlreadyPaid, ledger.ConfirmUnload(id, W));
            Check(id, S + W, W);
            Assert.AreEqual(Result.AlreadyPaid, Open().ConfirmUnload(id, W + 1));
            Check(id, S + W, W);
        }

        [Test]
        public void SameDefinitionHasIndependentAcceptances()
        {
            var first = Open().Accept(T, S);
            var second = Open().Accept(T, 0);
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(Result.UnknownDelivery, Open().ConfirmUnload(Guid.NewGuid(), W));
            Assert.AreEqual(Result.Paid, Open().ConfirmUnload(second, W));
            Check(first, S + W, null);
            Assert.AreEqual(Result.Paid, Open().ConfirmUnload(first, W));
            Check(first, S + W + W, W);
            Check(second, S + W + W, W);
        }

        [Test]
        public void FailedWriteCanBeRetried()
        {
            var id = Open().Accept(T, S);
            using (File.Open(PathName + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                Assert.Throws<IOException>(() => Open().ConfirmUnload(id, W));
            Check(id, S, null);
            Assert.AreEqual(Result.Paid, Open().ConfirmUnload(id, W));
            Check(id, S + W, W);
        }

        [Test]
        public void ZeroPaymentStillSettles()
        {
            var id = Open().Accept(T, S);
            Assert.AreEqual(Result.Paid, Open().ConfirmUnload(id, 0));
            Assert.AreEqual(Result.AlreadyPaid, Open().ConfirmUnload(id, W));
            Check(id, S, 0);
        }
    }
}
