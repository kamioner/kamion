using Game.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Regression076Tests
    {
        [TestCase(-240f)]
        [TestCase(240f)]
        public void Solve_OffCentrePanel_HidesBothBelowMinimumAndRestoresWindows(float offset)
        {
            // Synthetic canvas. A binary-exact aspect keeps the equality case exact.
            var input = new MirrorWindowInput
            {
                Width = 1920f, Height = 1080f, Aspect = 0.5f,
                Centre = new Rect(720f + offset, 880f, 480f, 200f)
            };
            MirrorWindowLayout.Solve(input, out var initial);
            Assert.IsTrue(initial.Fits);
            Assert.Greater(initial.Left.height, MirrorWindowLayout.MinHeight);
            AssertAspect(initial, input.Aspect);

            float limit = 720f - Mathf.Abs(offset) - MirrorWindowLayout.Margin
                - MirrorWindowLayout.Gap - MirrorWindowLayout.MinHeight * input.Aspect;
            foreach (float delta in new[] { -1f, 0f, 1f })
            {
                input.SideReserve = limit + delta;
                MirrorWindowLayout.Solve(input, out var pair);
                // Fits controls both windows, even when only one side runs out of space.
                Assert.AreEqual(delta <= 0f, pair.Fits, $"SideReserve = {input.SideReserve}");
                if (!pair.Fits) continue;

                float expectedHeight = MirrorWindowLayout.MinHeight - delta / input.Aspect;
                Assert.AreEqual(expectedHeight, pair.Left.height);
                Assert.AreEqual(expectedHeight, pair.Right.height);
                AssertAspect(pair, input.Aspect);
            }

            input.SideReserve = 0f;
            MirrorWindowLayout.Solve(input, out var restored);
            Assert.IsTrue(restored.Fits);
            Assert.AreEqual(initial.Left, restored.Left);
            Assert.AreEqual(initial.Right, restored.Right);
        }

        static void AssertAspect(MirrorWindowResult pair, float aspect)
        {
            Assert.AreEqual(pair.Left.height * aspect, pair.Left.width);
            Assert.AreEqual(pair.Right.height * aspect, pair.Right.width);
        }
    }
}
