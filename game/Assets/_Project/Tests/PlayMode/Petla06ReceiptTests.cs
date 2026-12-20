using System;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Petla06ReceiptTests
    {
        [TestCase("dysp")]
        [TestCase("list")]
        public void ConfirmLeavesReceiptUntilSeparateDismissal(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select(skin, false);
                Assert.AreEqual(skin, SkinCatalog.Current.Info.id);
                int calls = 0;
                using var view = new DeliveryReceiptView(() => calls++);
                var unload = view.Root.Q<Button>("unload");
                Assert.IsFalse(unload.enabledSelf);
                view.ShowReady();
                Submit(unload);
                Assert.AreEqual(1, calls);
                var id = Guid.NewGuid();
                // WORKING_VALUE synthetic receipt and profile balance after fuel.
                view.ShowPaid(id, 42.75m, 136.25m);
                Assert.IsFalse(unload.enabledSelf);
                var receipt = view.Root.Q<Label>("receipt");
                StringAssert.Contains(id.ToString("N"), receipt.text);
                StringAssert.Contains(136.25m.ToString("N2"), receipt.text);
                Assert.AreEqual(DisplayStyle.Flex, receipt.style.display.value);
                Submit(view.Root.Q<Button>("close-receipt"));
                Assert.AreEqual(DisplayStyle.None, receipt.style.display.value);
                Assert.AreEqual(1, calls);
            }
            finally { SkinCatalog.Select(original, false); }
        }

        static void Submit(Button button)
        {
            button.Focus();
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }
    }
}
