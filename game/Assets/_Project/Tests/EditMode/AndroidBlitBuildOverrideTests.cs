using System;
using Game.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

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

        [TestCase(AndroidBlitType.Always, false)]
        [TestCase(AndroidBlitType.Auto, true)]
        public void DuringBuild_ForcesGles3AndRestoresOriginal(AndroidBlitType mode, bool failBuild)
        {
            const BuildTarget target = BuildTarget.Android;
            var originalBlit = PlayerSettings.Android.blitType;
            var originalAutomatic = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var originalApis = PlayerSettings.GetGraphicsAPIs(target);

            int Build()
            {
                Assert.AreEqual(mode, PlayerSettings.Android.blitType);
                Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(target));
                CollectionAssert.AreEqual(new[] { GraphicsDeviceType.OpenGLES3 }, PlayerSettings.GetGraphicsAPIs(target));
                if (failBuild) throw new InvalidOperationException();
                return 42;
            }

            if (failBuild)
                Assert.Throws<InvalidOperationException>(() => AndroidBlitBuildOverride.DuringBuild(mode, Build));
            else
                Assert.AreEqual(42, AndroidBlitBuildOverride.DuringBuild(mode, Build));

            Assert.AreEqual(originalBlit, PlayerSettings.Android.blitType);
            Assert.AreEqual(originalAutomatic, PlayerSettings.GetUseDefaultGraphicsAPIs(target));
            CollectionAssert.AreEqual(originalApis, PlayerSettings.GetGraphicsAPIs(target));
            AndroidBlitBuildOverride.DuringBuild(null, () =>
            {
                Assert.AreEqual(originalBlit, PlayerSettings.Android.blitType);
                Assert.AreEqual(originalAutomatic, PlayerSettings.GetUseDefaultGraphicsAPIs(target));
                CollectionAssert.AreEqual(originalApis, PlayerSettings.GetGraphicsAPIs(target));
                return 0;
            });
        }
    }
}
