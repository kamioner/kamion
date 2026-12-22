using Game.UI.CabDisplays;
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
    }
}
