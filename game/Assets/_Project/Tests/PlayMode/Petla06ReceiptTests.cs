using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Petla06ReceiptTests
    {
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator PayoutReservesHudUntilDismissed()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var host = new GameObject("Payout test");
            try
            {
                var store = new CompanyProfile.Store(root, EconomySettings.Load(Path.Combine(root, "economy.json")));
                var company = store.Create("Test");
                var id = company.Ledger.Accept("job", 0m);
                Assert.AreEqual(DeliveryLedger.Result.Paid, company.Ledger.ConfirmUnload(id, 246m));
                var nav = host.AddComponent<NavigationService>();
                var follower = host.AddComponent<NavStreamFollower>();
                follower.nav = nav;
                follower.enabled = nav.enabled = false;
                var finale = host.AddComponent<CourseFinale>();
                finale.Initialize(follower, null);
                var receipt = DeliveryReceipt.Find(company.Ledger.Read(), id);
                finale.Show(company, receipt, null, "Opakowania zwrotne");
                Assert.IsTrue(nav.ShowingFinale);
                finale.Confirm();
                Assert.IsTrue(nav.ShowingFinale);
                yield return null;
                finale.Confirm();
                Assert.IsFalse(nav.ShowingFinale);
                finale.Show(company, receipt, null, "Opakowania zwrotne");
                finale.enabled = false;
                Assert.IsFalse(nav.ShowingFinale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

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
