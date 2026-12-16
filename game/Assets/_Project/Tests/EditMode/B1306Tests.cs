using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

namespace Game.Tests.EditMode
{
    public class B1306Tests
    {
        // WORKING_VALUE. Construct immutable receipts without touching the company file.
        static Receipt Make(string start) =>
            (Receipt)Activator.CreateInstance(typeof(Receipt),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { Guid.ParseExact(start.PadRight(32, '0'), "N"),
                    Guid.Parse("abff".PadRight(32, '0')), 5L, 1.25m, 4.12m }, null);

        static void Check(Receipt[] input, string prefix, bool valid, params Receipt[] expected)
        {
            var snapshot = (Receipt[])input.Clone();
            bool accepted = FuelReceiptLookup.TryFind(input, prefix, out var matches);
            Assert.That(accepted, Is.EqualTo(valid));
            Assert.That(matches, Is.EqualTo(expected));
            Assert.That(input, Is.EqualTo(snapshot));
            foreach (var receipt in matches)
                Assert.That(receipt.Cost, Is.EqualTo(5.15m));
        }

        [TestCase("AB")]
        [TestCase("a")]
        [TestCase("Ab0")]
        public void KeepsEveryMatchInInputOrder(string prefix)
        {
            var rows = new[] { Make("ab02"), Make("cdab"), Make("ab01") };
            Check(rows, prefix, true, rows[0], rows[2]);
        }

        [Test]
        public void MatchesOnlyReceiptPrefixIncludingFullNumber()
        {
            var rows = new[] { Make("ab02"), Make("cdab"), Make("ab01") };
            Check(rows, "ab01", true, rows[2]);
            Check(rows, rows[0].ReceiptId.ToString("N").ToUpperInvariant(), true, rows[0]);
            Check(rows, "abff", true);
        }

        [Test]
        public void EmptyInputStillDistinguishesInvalidFilter()
        {
            Check(Array.Empty<Receipt>(), "AB", true);
            Check(Array.Empty<Receipt>(), "", false);
        }

        [Test]
        public void RejectsInvalidPrefixes()
        {
            var rows = new[] { Make("ab02"), Make("cdab"), Make("ab01") };
            foreach (var bad in new[] { "", "G", null, " AB", "ab-", new string('a', 33), "１" })
                Check(rows, bad, false);
        }
    }
}
