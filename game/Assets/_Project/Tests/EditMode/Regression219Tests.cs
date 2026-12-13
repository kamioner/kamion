using System;
using NUnit.Framework;

namespace Game.Tests
{
    public class Regression219Tests
    {
        [Test]
        public void ActiveWarning_RespawnIsSilent_NextDriveAwayChimesOnceAndFades()
        {
            // EditMode has no Game.UI reference. Keep the same boxed struct across polls.
            var type = Type.GetType("Game.UI.Driving.ParkingBrakeWarningTracker, Game.UI", true);
            var tracker = Activator.CreateInstance(type);
            var poll = type.GetMethod("Poll");
            var alpha = type.GetProperty("Alpha");
            float fade = (float)type.GetField("FadeSeconds").GetRawConstantValue();
            bool Poll(bool warning, int count, float now) =>
                (bool)poll.Invoke(tracker, new object[] { warning, count, now });
            float Alpha() => (float)alpha.GetValue(tracker);

            Assert.IsFalse(Poll(false, 4, 0f));
            Assert.IsTrue(Poll(true, 5, 1f));
            Assert.AreEqual(1f, Alpha());

            Assert.IsFalse(Poll(false, 0, 2f), "Respawn must synchronise silently");
            Assert.IsFalse(Poll(false, 0, 2f + fade));
            Assert.AreEqual(0f, Alpha());

            float restart = 2f + 2f * fade;
            Assert.IsTrue(Poll(true, 1, restart), "First increment below the previous vehicle's count");
            Assert.AreEqual(1f, Alpha());
            Assert.IsFalse(Poll(true, 1, restart + fade), "No repeat while held");
            Assert.AreEqual(1f, Alpha());

            float cleared = restart + 2f * fade;
            Assert.IsFalse(Poll(false, 1, cleared));
            Assert.AreEqual(1f, Alpha());
            Assert.IsFalse(Poll(false, 1, cleared + fade));
            Assert.AreEqual(0f, Alpha());
            Assert.IsFalse(Poll(false, 1, cleared + 2f * fade));
            Assert.AreEqual(0f, Alpha());
        }
    }
}
