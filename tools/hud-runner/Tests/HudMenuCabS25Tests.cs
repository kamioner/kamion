using Game.UI.CabDisplays;
using Game.UI.Skins;
using Xunit;

namespace HudRunner.Tests
{
    public class HudMenuCabS25Tests
    {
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
    }
}
