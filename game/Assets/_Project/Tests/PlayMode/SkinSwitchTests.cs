using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinSwitchTests
    {
        [Test]
        public void SwitchInMemoryAndRestoreDefault()
        {
            string original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select("list", false);
                Assert.AreEqual("list", SkinCatalog.Current.Info.id);
                Assert.NotNull(SkinCatalog.Current.Create("Base").Q<Button>("offers"));
                Assert.NotNull(SkinCatalog.Current.Create("Offers").Q<ScrollView>("choices"));
                SkinCatalog.Select("missing", false);
                Assert.AreEqual("dysp", SkinCatalog.Current.Info.id);
            }
            finally { SkinCatalog.Select(original, false); }
        }

        [Test]
        public void ReadoutDoesNotAllocateAfterWarmup()
        {
            var model = new HudReadout();
            model.SetSpeed(0);
            model.SetGear("N");
            System.Action update = () =>
            {
                for (int i = 0; i < 500; i++)
                {
                    model.SetGear((i & 1) == 0 ? "R" : "N");
                    model.SetSpeed(i % 90);
                }
            };
            GcAllocCounter.AssertZero(update, update);
        }

        [Test]
        public void PreviewIsReversible()
        {
            var choice = new SkinChoice();
            string before = SkinCatalog.Current.Info.id;
            choice.Begin();
            try
            {
                choice.Step(1);
                Assert.IsTrue(choice.Dirty);
                Assert.AreNotEqual(before, SkinCatalog.Current.Info.id);
            }
            finally { choice.Cancel(); }
            Assert.AreEqual(before, SkinCatalog.Current.Info.id);
        }

        [Test]
        public void DefaultIsDeferredUntilApply()
        {
            var choice = new SkinChoice();
            string original = SkinCatalog.Current.Info.id;
            int changedCount = 0;
            System.Action onChanged = () => changedCount++;
            try
            {
                SkinCatalog.Select("list", false);
                SkinCatalog.Changed += onChanged;
                choice.Begin();
                choice.Default();
                Assert.AreEqual("list", SkinCatalog.Current.Info.id);
                Assert.AreEqual("dysp", choice.SelectedId);
                Assert.IsTrue(choice.Dirty);
                Assert.AreEqual(0, changedCount);
                choice.Cancel();
                Assert.AreEqual("list", SkinCatalog.Current.Info.id);
                Assert.AreEqual(0, changedCount);

                choice.Begin();
                choice.Default();
                choice.Apply();
                Assert.AreEqual("dysp", SkinCatalog.Current.Info.id);
                Assert.IsFalse(choice.Dirty);
                Assert.AreEqual(1, changedCount);
            }
            finally
            {
                SkinCatalog.Changed -= onChanged;
                SkinCatalog.Select(original, false);
            }
        }

        [Test]
        public void RejectMissingOrDuplicateBindings()
        {
            var root = new VisualElement();
            Assert.Throws<System.FormatException>(() => Skin.Require<Button>(root, "back"));
            root.Add(new Button { name = "back" });
            root.Add(new Label { name = "back" });
            Assert.Throws<System.FormatException>(() => Skin.Require<Button>(root, "back"));
        }
    }
}
