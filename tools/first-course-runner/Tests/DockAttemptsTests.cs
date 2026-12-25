using Game.Gameplay;
using Xunit;
using Dock = Game.Gameplay.FirstCourseGuide.Dock;

namespace FirstCourseRunner.Tests
{
    public class DockAttemptsTests
    {
        static void Back(DockAttempts a, float m) => a.Tick(Dock.BackUp, -m);

        [Fact]
        public void Retry_opens_at_the_reverse_start_and_not_before()
        {
            var a = new DockAttempts();
            a.Tick(Dock.None, 50f);
            a.Tick(Dock.Setup, 10f);
            Assert.False(a.CanRetry);
            Assert.False(a.Retried());
            a.Tick(Dock.BackUp, 0f);
            Assert.True(a.CanRetry);
            Assert.False(a.CanHandOver);
        }

        [Fact]
        public void Hand_over_opens_after_the_second_failed_try()
        {
            var a = new DockAttempts();
            Back(a, 10f);
            Assert.True(a.Retried());
            Assert.Equal(1, a.Failed);
            Assert.False(a.GivenAway());
            Back(a, 10f);
            a.Tick(Dock.Adjust, DockAttempts.PullOutM);
            Assert.Equal(2, a.Failed);
            Assert.True(a.CanHandOver);
            Assert.True(a.GivenAway());
            Assert.True(a.HandedOver);
            Assert.False(a.CanRetry);
            Assert.False(a.GivenAway());
        }

        [Fact]
        public void Short_corrections_and_clicks_without_reversing_are_not_tries()
        {
            var a = new DockAttempts();
            for (int i = 0; i < 5; i++) { Back(a, 6f); a.Tick(Dock.BackUp, DockAttempts.PullOutM - 1f); }
            Assert.Equal(0, a.Failed);
            a = new DockAttempts();
            a.Tick(Dock.BackUp, 0f);
            for (int i = 0; i < 5; i++) Assert.True(a.Retried());
            Assert.Equal(0, a.Failed);
        }

        [Fact]
        public void One_long_pull_out_counts_once_and_a_new_delivery_starts_clean()
        {
            var a = new DockAttempts();
            Back(a, 5f);
            for (int i = 0; i < 100; i++) a.Tick(Dock.BackUp, 1f);
            Assert.Equal(1, a.Failed);
            a.Reset();
            Assert.Equal(0, a.Failed);
            Assert.False(a.CanRetry);
        }
    }
}
