using Game.Controls;
using Game.Core.Navigation;
using Game.UI;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic route, names, monitor dimensions, DPI and scale samples.
    public class Wave19VillageLabelTests
    {
        const string Village = "Żółtki-Kolonia nad Narwią";

        [Test]
        public void VisitsFollowSegmentAndClearOnExit()
        {
            var root = new GameObject("GPS");
            try
            {
                var view = root.AddComponent<MiniMapView>();
                var path = new RoutePath(8, 8) { Count = 6 };
                for (int i = 0; i < path.Count; i++) path.Points[i] = Vector2.right * i;
                int visits = 0;
                view.BindTownPassages(path, new[] { "a", "a", null, "b", "a" },
                    id => { visits++; return Village; });
                Assert.AreEqual(3, visits);
                var g = new NavGuidance { HasRoute = true, OnRoute = true };
                foreach (int i in new[] { 0, 1, 2, 3, 4, 2, 0, -1, 5 })
                {
                    g.Segment = i;
                    Assert.AreEqual(i < 0 || i == 2 || i >= 5 ? null : Village, view.ActiveVillage(path, g, true));
                    Assert.IsNull(view.ActiveVillage(path, g, false));
                }
                g.Segment = 0;
                g.OnRoute = false;
                Assert.IsNull(view.ActiveVillage(path, g, true));
                g.OnRoute = true;
                g.Arrived = true;
                Assert.IsNull(view.ActiveVillage(path, g, true));
                g.Arrived = false;
                path.Points[1] = Vector2.up;
                Assert.IsNull(view.ActiveVillage(path, g, true));
                Assert.IsNull(root.GetComponentInChildren<Selectable>());
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(1920)]
        [TestCase(3840)]
        public void LabelFitsBelowTurnAtEachScale(int width)
        {
            foreach (float scale in new[] { 0.85f, 1f, 1.25f })
            {
                HudScaleModel.Solve(new HudScaleInput { SafePx = new Rect(0, 0, width, 1080),
                    Desktop = true, Dpi = 96, UserScale = scale }, out var s);
                DesktopHudLayout.Solve(new DesktopHudInput { Width = s.SizeUnits.x, Height = s.SizeUnits.y,
                    ScreenWidth = width / s.PixelsPerUnit, MirrorLeft = true, MirrorRight = true,
                    Strip = true, Extended = true, Compact = true }, out var hud);
                Assert.IsTrue(hud.ShowNav);
                Assert.IsFalse(hud.Nav.Overlaps(hud.ClearView));
                Assert.IsFalse(hud.Nav.Overlaps(hud.MirrorLeft) || hud.Nav.Overlaps(hud.MirrorRight));
                int w = Mathf.RoundToInt(hud.Nav.width - 6), h = Mathf.RoundToInt(hud.Nav.height - 6);
                Rect label = MiniMapView.VillageBounds(w, h);
                Rect command = new Rect(0, 0, w, MiniMapView.BannerH + MiniMapView.LaneBarH + MiniMapView.RestrH);
                Assert.IsFalse(label.Overlaps(command));
                using (var canvas = new DisplayCanvas("GPS", w, h, s.PixelsPerUnit, 256, UiFonts.Default, 1f))
                {
                    canvas.RequestGlyphs(Village, 19f);
                    float measured = canvas.Measure(Village, 19f);
                    Assert.Greater(measured, 0);
                    Assert.LessOrEqual(measured, label.width);
                    TestContext.WriteLine($"scale={scale} text={measured} label={label} turn={command}");
                }
            }
        }

        [Test]
        public void DayAndNightContrast()
        {
            foreach (var p in new[] { DisplayPalette.NavDay, DisplayPalette.NavNight })
            {
                float ratio = (Luminance(p.BarText) + 0.05f) / (Luminance(p.Bar) + 0.05f);
                TestContext.WriteLine($"contrast={ratio}");
                Assert.GreaterOrEqual(ratio, 4.5f);
            }
        }

        static float Luminance(Color color)
        {
            Color c = color.linear;
            return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        }
    }
}
