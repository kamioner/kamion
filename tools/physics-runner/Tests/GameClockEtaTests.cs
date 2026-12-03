using Game.Controls;
using Game.UI.CabDisplays;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class GameClockEtaTests
    {
        readonly ITestOutputHelper output;

        public GameClockEtaTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData(872, 873, "15:17", "15:28", "15:17", "15:28", 0)]
        [InlineData(872, 874, "15:17", "15:28", "14:34", "14:45", -43)]
        [InlineData(1439, 0, "00:44", "00:55", "00:44", "00:55", 0)]
        [InlineData(1439, 1, "00:44", "00:55", "00:01", "00:12", -43)]
        [InlineData(1, 0, "00:46", "00:57", "00:46", "00:57", 0)]
        [InlineData(1, 1439, "00:46", "00:57", "23:59", "00:10", -47)]
        public void SolarChangeAfterDriving(int lastSun, int newSun, string expectedBefore, string expectedEtaBefore,
            string expectedAfter, string expectedEtaAfter, int expectedJump)
        {
            const int dayMinutes = 24 * 60;
            const float remainingMinutes = 601f / 60f;
            var clock = new GameClock();
            var text = new TextBuffer();
            int before = clock.Advance(0, lastSun);
            for (int second = 0; second < 2730; second++)
                before = clock.Advance(1, lastSun);

            var clockBefore = text.AppendClock(before).ToString();
            var etaBefore = text.Clear().AppendArrivalClock(before, remainingMinutes).ToString();
            double minutesBefore = clock.Minutes;

            int after = clock.Advance(1, newSun);
            var clockAfter = text.Clear().AppendClock(after).ToString();
            var etaAfter = text.Clear().AppendArrivalClock(after, remainingMinutes).ToString();
            int jump = (after - before + dayMinutes + dayMinutes / 2) % dayMinutes - dayMinutes / 2;

            output.WriteLine($"B168|{text.Clear().AppendClock(lastSun)}|{text.Clear().AppendClock(newSun)}|" +
                $"{clockBefore}|{etaBefore}|{clockAfter}|{etaAfter}|{jump}");
            Assert.Equal(expectedBefore, clockBefore);
            Assert.Equal(expectedEtaBefore, etaBefore);
            Assert.Equal(expectedAfter, clockAfter);
            Assert.Equal(expectedEtaAfter, etaAfter);
            Assert.Equal(expectedJump, jump);
            Assert.Equal(expectedJump == 0 ? minutesBefore + 1.0 / 60.0 : newSun, clock.Minutes, 8);
        }

        [Fact]
        public void OneMinuteSampleDoesNotReplaceLastAcceptedAnchor()
        {
            var clock = new GameClock();
            clock.Advance(0, 1439);
            clock.Advance(2730, 1439);

            Assert.Equal(44, clock.Advance(1, 0));
            Assert.Equal(1, clock.Advance(1, 1));
            Assert.Equal(2, clock.Advance(60, 1));
        }

        [Fact]
        public void ArrivalClockRoundsTravelTimeAndWrapsAcrossMidnight()
        {
            var text = new TextBuffer();
            Assert.Equal("23:59", text.AppendArrivalClock(1439, 0f).ToString());
            Assert.Equal("00:00", text.Clear().AppendArrivalClock(1439, 60f / 60f).ToString());
            Assert.Equal("00:01", text.Clear().AppendArrivalClock(1439, 61f / 60f).ToString());
        }
    }
}
