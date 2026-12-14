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
