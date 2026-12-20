using Game.Cameras;
using Game.Controls;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public class Petla05Tests
    {
        [TestCase(1440)]
        [TestCase(1920)]
        [TestCase(2560)]
        [TestCase(3840)]
        public void ReverseHud(int width)
        {
            var input = new DesktopHudInput { Width = width, Height = 1080, Strip = true,
                MirrorLeft = true, MirrorRight = true, MirrorWide = true, ReverseView = true,
                MirrorAspect = 171f / 384f };
            DesktopHudLayout.Solve(input, out var hud);
            Assert.IsTrue(hud.ShowMirrorLeft && hud.ShowMirrorRight && hud.ShowReverseView);
            var safe = new Rect(37, 19, width * 0.75f, 810);
            var panes = new[] { hud.MirrorLeft, hud.MirrorRight, hud.MirrorWideLeft, hud.MirrorWideRight };
            for (int p = 0; p < (hud.ShowMirrorWide ? 4 : 2); ++p)
            {
                Rect pane = panes[p];
                Assert.IsTrue(MirrorWindowLayout.Inside(MirrorWindowLayout.ToScreenPixels(pane, safe, 0.75f), safe));
                for (int j = 0; j < p; ++j)
                    Assert.IsFalse(DesktopHudLayout.Intersects(pane, panes[j]));
                for (int i = 0; i < DesktopHudResult.ZoneCount; ++i)
                    if (i != 3 && i != 4 && hud.Zone(i, out var zone))
                        Assert.IsFalse(DesktopHudLayout.Intersects(pane, zone), DesktopHudResult.ZoneName(i));
            }
            TestContext.WriteLine($"width={width} wide={hud.ShowMirrorWide} nav={hud.ShowNav}");
            if (width == 1440) Assert.IsTrue(hud.ShowMirrorWide);
        }

        [Test]
        public void HighReverseCreep()
        {
            var entries = new MirrorRefreshSchedule.Entry[6];
            int[] classes = { 2, 2, 4, 4, 5, 6 };
            int[] counts = new int[6];
            for (int i = 0; i < entries.Length; i++)
            {
                float interval = VehicleCameraBudget.ScheduledInterval(2, classes[i], true, true, GearSelector.Reverse);
                entries[i] = new MirrorRefreshSchedule.Entry { candidate = true, main = i < 2,
                    phase = i, interval = interval, fill = classes[i] <= 4 };
            }
            int cap = VehicleCameraBudget.MirrorsPerFrameFor(2);
            for (int frame = 0; frame < 256; frame++)
            {
                int n = MirrorRefreshSchedule.StepDue(entries, entries.Length, cap, VehicleCameraBudget.FillSpare(2, true, true));
                Assert.LessOrEqual(n, 2);
                for (int i = 0; i < entries.Length; ++i)
                    if (frame >= 16 && entries[i].selected) counts[i]++;
            }
            TestContext.WriteLine(string.Join(",", counts));
            CollectionAssert.AreEqual(new[] { 120, 120, 60, 60, 15, 15 }, counts);
            Assert.AreEqual(8f, VehicleCameraBudget.ScheduledInterval(2, 4, true, true, GearSelector.Drive));
            Assert.AreEqual(8f, VehicleCameraBudget.ScheduledInterval(2, 4, true, false, GearSelector.Reverse));
        }
    }
}
