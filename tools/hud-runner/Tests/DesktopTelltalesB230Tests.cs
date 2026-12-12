using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Controls;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace HudRunner.Tests
{
    public class DesktopTelltalesB230Tests
    {
        readonly ITestOutputHelper m_Output;

        public DesktopTelltalesB230Tests(ITestOutputHelper output) => m_Output = output;

        [Theory]
        [InlineData(1280, 720, HudScaleModel.UserScaleMin)]
        [InlineData(1280, 720, HudScaleModel.UserScaleMax)]
        [InlineData(640, 360, HudScaleModel.UserScaleMin)]
        [InlineData(640, 360, HudScaleModel.UserScaleMax)]
        public void TelltaleRowFitsAtWindowAndScaleExtremes(int width, int height, float scale)
        {
            var window = new Rect(0, 0, width, height);
            HudScaleModel.Solve(new HudScaleInput { SafePx = window, Desktop = true, Dpi = 96f, UserScale = scale }, out var viewport);
            float ppu = viewport.PixelsPerUnit;
            m_Output.WriteLine(FormattableString.Invariant($"{width}x{height} scale={scale:F1} px/unit={ppu:F4}; best-fit font={16 * ppu:F2}–{20 * ppu:F2} nominal px"));

            foreach (var mode in new[] { "warnings", "strip", "extended", "compact" })
            {
                DesktopHudLayout.Solve(new DesktopHudInput
                {
                    Width = viewport.SizeUnits.x,
                    Height = viewport.SizeUnits.y,
                    Strip = mode != "warnings",
                    Extended = mode == "extended" || mode == "compact",
                    Compact = mode == "compact",
                    DevToggle = mode == "extended" || mode == "compact",
                    MirrorLeft = true,
                    MirrorRight = true,
                }, out var layout);

                Rect row = layout.Telltales;
                Assert.True(DesktopHudLayout.Inside(ToPixels(row, viewport), window, 0.01f));
                for (int i = 0; i < DesktopHudResult.ZoneCount; i++)
                {
                    if (layout.Zone(i, out var zone) && DesktopHudResult.ZoneName(i) != "Telltales")
                        Assert.False(DesktopHudLayout.Intersects(row, zone), DesktopHudResult.ZoneName(i));
                }

                // Expected child geometry from BuildDesktop, ArrowSlot and RefreshDesktop. The offline runner cannot construct uGUI.
                var left = new Rect(row.x, row.y, 64f, row.height);
                var right = new Rect(row.xMax - 64f, row.y, 64f, row.height);
                m_Output.WriteLine($"{mode}: row={Format(ToPixels(row, viewport))}; left slot={Format(ToPixels(left, viewport))}; right slot={Format(ToPixels(right, viewport))}");
                Assert.True(DesktopHudLayout.Inside(left, row, 0.01f));
                Assert.True(DesktopHudLayout.Inside(right, row, 0.01f));
                foreach (int count in new[] { 2, HudWarnings.MaxShown })
                {
                    const float tileWidth = 184f, pitch = 192f, labelInset = 10f;
                    float start = row.center.x - (tileWidth + (count - 1) * pitch) * 0.5f;
                    var labels = new List<string>(count);
                    Rect previous = left;
                    for (int slot = 0; slot < count; slot++)
                    {
                        var tile = new Rect(start + slot * pitch, row.y, tileWidth, row.height);
                        Assert.True(tile.xMin > previous.xMax && tile.xMax < right.xMin);
                        var label = new Rect(tile.x + labelInset, tile.y, tile.width - 2f * labelInset, tile.height);
                        labels.Add(Format(ToPixels(label, viewport)));
                        previous = tile;
                    }
                    m_Output.WriteLine($"  {count} labels: {string.Join("; ", labels)}");
                }
            }
        }

        [Fact]
        public void PressureRecoveryLeavesOnlyParkingBrake()
        {
            var input = new HudWarningInput { AirLow = true, ParkingBrake = true };
            var warnings = new HudWarning[HudWarnings.MaxShown];
            Assert.Equal(2, HudWarnings.Collect(input, warnings));
            Assert.Equal(HudWarning.ParkingBrake, warnings[1]);

            input.AirLow = false;
            Assert.Equal(1, HudWarnings.Collect(input, warnings));
            Assert.Equal(new[] { HudWarning.ParkingBrake, HudWarning.None, HudWarning.None }, warnings);
            Assert.Equal("POSTOJOWY", HudTexts.Warning(warnings[0], input));
        }

        [Fact]
        public void SimultaneousWarningsRespectPriorityAndReleaseClearsSlots()
        {
            var input = new HudWarningInput { AirLow = true, ParkingBrake = true };
            var warnings = new HudWarning[HudWarnings.MaxShown];

            Assert.Equal(2, HudWarnings.Collect(input, warnings));
            Assert.Equal(new[] { HudWarning.AirLow, HudWarning.ParkingBrake, HudWarning.None }, warnings);
            Assert.Equal("NISKIE CIŚNIENIE", HudTexts.Warning(warnings[0], input));
            Assert.Equal("POSTOJOWY", HudTexts.Warning(warnings[1], input));

            input.AbsFault = true;
            input.AbsActive = true;
            Assert.Equal(3, HudWarnings.Collect(input, warnings));
            Assert.Equal(new[] { HudWarning.AirLow, HudWarning.ParkingBrake, HudWarning.AbsFault }, warnings);

            input.ParkDriveAway = true;
            input.TrailerEmergency = true;
            Assert.Equal(3, HudWarnings.Collect(input, warnings));
            Assert.Equal(new[] { HudWarning.ParkDriveAway, HudWarning.AirLow, HudWarning.TrailerEmergency }, warnings);
            Assert.Equal("ZWOLNIJ POSTOJOWY", HudTexts.Warning(warnings[0], input));

            Assert.Equal(0, HudWarnings.Collect(default, warnings));
            Assert.All(warnings, warning => Assert.Equal(HudWarning.None, warning));
        }

        static Rect ToPixels(Rect rect, HudScaleResult viewport)
        {
            float ppu = viewport.PixelsPerUnit;
            return new Rect(viewport.ContentPx.x + rect.x * ppu, viewport.ContentPx.y + rect.y * ppu,
                rect.width * ppu, rect.height * ppu);
        }

        static string Format(Rect rect) => string.Format(CultureInfo.InvariantCulture,
            "({0:F2},{1:F2},{2:F2},{3:F2})", rect.x, rect.y, rect.width, rect.height);
    }
}
