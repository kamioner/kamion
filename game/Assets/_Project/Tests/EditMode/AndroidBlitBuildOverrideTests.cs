using System;
using Game.Editor.Build;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    public class AndroidBlitBuildOverrideTests
    {
        [TestCase("0", AndroidBlitType.Always, 0)]
        [TestCase("2", AndroidBlitType.Auto, 2)]
        public void Parse_UsesExpectedUnityValues(string arg, AndroidBlitType mode, int serialized)
        {
            Assert.AreEqual(mode, AndroidBlitBuildOverride.Parse(arg));
            Assert.AreEqual(serialized, (int)mode);
        }

        [TestCase(null)]
        [TestCase("1")]
        [TestCase("Auto")]
        public void Parse_RejectsUnsupportedArguments(string arg)
        {
            Assert.Throws<ArgumentException>(() => AndroidBlitBuildOverride.Parse(arg));
        }

        [Test]
        public void DuringBuild_RestoresOriginalOnSuccessAndFailure()
        {
            var original = PlayerSettings.Android.blitType;
            var overrideMode = original == AndroidBlitType.Auto ? AndroidBlitType.Always : AndroidBlitType.Auto;
            Assert.AreEqual(original, AndroidBlitBuildOverride.DuringBuild(null, () => PlayerSettings.Android.blitType));
            Assert.AreEqual(overrideMode, AndroidBlitBuildOverride.DuringBuild(overrideMode, () => PlayerSettings.Android.blitType));
            Assert.AreEqual(original, PlayerSettings.Android.blitType);
            Assert.Throws<InvalidOperationException>(() => AndroidBlitBuildOverride.DuringBuild<int>(overrideMode, () =>
            {
                Assert.AreEqual(overrideMode, PlayerSettings.Android.blitType);
                throw new InvalidOperationException();
            }));
            Assert.AreEqual(original, PlayerSettings.Android.blitType);
        }
    }
}
