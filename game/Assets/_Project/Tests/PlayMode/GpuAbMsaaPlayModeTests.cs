using System;
using System.Globalization;
using Game.Rendering;
using NUnit.Framework;

namespace Game.Tests
{
    public class GpuAbMsaaPlayModeTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void MsaaArgument_MapsToLowTierForCapture(int samples)
        {
            var low = Array.Find(QualityProfile.Defaults(), tier => tier.name == "Low");
            try
            {
                RenderOverrides.Parse(key => key == "rq_msaa" ? samples.ToString(CultureInfo.InvariantCulture) : null);
                Assert.AreEqual(samples, RenderOverrides.ApplyTo(low).msaa);
            }
            finally
            {
                RenderOverrides.Parse(_ => null);
            }
            Assert.AreEqual(low.msaa, RenderOverrides.ApplyTo(low).msaa);
        }
    }
}
