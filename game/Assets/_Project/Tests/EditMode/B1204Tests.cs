using System;
using System.Linq;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

namespace Game.Tests.EditMode
{
    public sealed class B1204Tests
    {
        static Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);

        // Receipt construction is internal to Gameplay. Keep fixtures independent of profile files.
        static Receipt Create(int i, long seconds) => (Receipt)Activator.CreateInstance(
            typeof(Receipt), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { Id(i), Id(4), seconds, 1m, 1m }, null);

        [TestCase(3)]
        [TestCase(4)]
        public void OrdersByTimeThenIdAndSkipsIdenticalReplay(int count)
        {
            var input = new[] { Create(3, 90), Create(1, 10), Create(2, 90), Create(3, 90) }
                .Take(count).ToArray();
            var original = input.ToArray();

            var rows = RefuelInterval.Calculate(input);

            Assert.That(rows.Select(r => r.ReceiptId), Is.EqualTo(new[] { Id(1), Id(2), Id(3) }));
            Assert.That(rows.Select(r => r.SecondsSincePrevious), Is.EqualTo(new long?[] { null, 80, 0 }));
            Assert.That(input, Is.EqualTo(original));
        }

        [Test]
        public void EmptyHistoryHasNoIntervals()
        {
            Assert.That(RefuelInterval.Calculate(Array.Empty<Receipt>()), Is.Empty);
        }

        [Test]
        public void RejectsConflictingTimesForOneId()
        {
            Assert.Throws<ArgumentException>(() =>
                RefuelInterval.Calculate(new[] { Create(1, 10), Create(1, 11) }));
        }
    }
}
