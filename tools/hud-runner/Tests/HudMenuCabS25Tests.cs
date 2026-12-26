using System;
using System.Globalization;
using Game.UI.CabDisplays;
using Game.Controls;
using Game.UI.Skins;
using Xunit;

namespace HudRunner.Tests
{
    public class HudMenuCabS25Tests
    {
        [Fact]
        public void ManeuverStrip_HoldsDirectionChangesAndDoesNotFlicker()
        {
            var strip = new CabManeuverStrip();
            Assert.True(strip.Update(true, 0, 0, false, true, 0));
            Assert.True(strip.Update(true, 12, 0, false, false, 1));
            Assert.False(strip.Update(true, 13, 0, false, false, 2));
            Assert.False(strip.Update(true, 10, 0, false, false, 3));
            Assert.True(strip.Update(true, 9, 0, false, false, 4));
            Assert.True(strip.Update(true, 15, 2, false, false, 5));
            Assert.True(strip.Update(true, 15, 2, false, false, 6));
            Assert.False(strip.Update(true, 15, 2, false, false, 7));
            Assert.True(strip.Update(true, 15, 2, true, false, 8));
            Assert.False(strip.Update(false, 0, 2, true, true, 9));
            Assert.False(strip.Update(true, 50, 1, false, false, 10));
            Assert.True(strip.Update(true, 50, 1, false, true, 11));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) strip.Update(true, i % 60, i % 3, false, false, i);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Theory]
        [InlineData('D', 4, CabDisplayText.GearForward, 0)]
        [InlineData('D', 0, CabDisplayText.GearNeutral, 0)]
        [InlineData('N', 4, CabDisplayText.GearNeutral, 0)]
        [InlineData('R', -1, CabDisplayText.GearReverse, 1)]
        [InlineData('R', 0, CabDisplayText.GearReverse, 1)]
        [InlineData('R', 4, CabDisplayText.GearForward, 0)]
        [InlineData('R', -2, CabDisplayText.GearReverse, 2)]
        public void Cluster_GearFace_DoesNotInventReverseFromSelectorAlone(char selector, int shown, int face, int reverse)
        {
            int kind = CabDisplayText.GearFace(selector, shown, out int n);
            Assert.Equal(face, kind);
            Assert.Equal(reverse, n);
        }

        [Theory]
        [InlineData('R', -1, true)]
        [InlineData('R', 0, true)]
        [InlineData('R', 4, false)]
        [InlineData('D', 4, false)]
        [InlineData('D', -1, true)]
        [InlineData('N', 0, false)]
        public void Hud_ReverseFace_WaitsUntilGearboxIsInReverse(char selector, int gear, bool reverse)
        {
            Assert.Equal(reverse, CabDisplayText.HudShowsReverse(selector, gear));
        }

        [Fact]
        public void Dispatch_CatalogKey_IsNotShownAsClientName()
        {
            Assert.True(DispatchClient.IsCatalogKey("zaklad-wiadukt"));
            Assert.True(DispatchClient.IsCatalogKey("plac-tykocin"));
            Assert.Null(DispatchClient.Label(null, "zaklad-wiadukt"));
            Assert.Equal("Zakład przy węźle Wiadukt", DispatchClient.Label("Zakład przy węźle Wiadukt", "zaklad-wiadukt"));
            Assert.Equal("Magazyn", DispatchClient.Label(null, "Magazyn"));
            Assert.Null(DispatchClient.Label(null, "baza-bialystok"));
        }

        [Fact]
        public void Receipt_UsesPolishDecimalComma_EvenOnEnglishCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                var id = Guid.Parse("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
                string line = ReceiptMoney.Line(id, 243m, 1243.5m);
                var pl = CultureInfo.GetCultureInfo("pl-PL");
                Assert.Contains(243m.ToString("N2", pl), line);
                Assert.Contains(1243.5m.ToString("N2", pl), line);
                Assert.DoesNotContain("243.00", line);
                Assert.DoesNotContain("1243.50", line);
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }
    }
}
