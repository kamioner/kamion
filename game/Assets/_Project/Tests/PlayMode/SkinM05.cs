using System;
using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.UI.Skins;
using Game.UI.Skins.M05;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class SkinM05
    {
        GameObject owner;
        PanelSettings settings;
        string original;
        VisualElement host;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M05");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = settings;
            host = document.rootVisualElement;
        }

        [TearDown]
        public void Cleanup()
        {
            SkinCatalog.Select(original, false);
            Object.Destroy(owner);
            Object.Destroy(settings);
        }

        void Click(string name)
        {
            var button = host.Q<Button>(name);
            Assert.IsTrue(button.enabledInHierarchy, name);
            button.Focus();
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [Test]
        public void EmptyAndFallback()
        {
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M05/raport-dnia"));
            foreach (Page page in Enum.GetValues(typeof(Page)))
            {
                SkinCatalog.Select("dysp", false);
                using var view = new LogbookView(host, new Logbook(), page);
                SkinCatalog.Select("list", false);
                foreach (var b in host.Query<Button>().ToList())
                    if (b.name.StartsWith("action-") && b.name != "action-filtruj")
                        Assert.IsFalse(b.enabledSelf, b.name);
                Assert.NotNull(host.Q<Button>("back"));
            }
        }

        [UnityTest]
        public IEnumerator CommandsAndReturn()
        {
            int stops = 0, removed = 0, comparisons = 0, day = -1;
            var model = new Logbook { AddStop = () => stops++, RemoveTarget = () => removed++,
                Compare = () => comparisons++, Details = value => day = value };
            using (new LogbookView(host, model, Page.Map))
            {
                yield return null;
                Click("action-dodaj-postoj");
                Click("action-usun-cel");
                Click("action-porownaj");
                Assert.AreEqual((1, 1, 1), (stops, removed, comparisons));
            }
            var close = CashReconciliation.Audit(3, 10m, new[] { 12m },
                Array.Empty<CashReconciliation.CashEvent>())[0];
            model.SetDay(close.SimulationDay, close.ObservedClosingPln);
            using (new LogbookView(host, model, Page.Day))
            {
                SkinCatalog.Select("list", false);
                StringAssert.Contains("12", host.Q<Label>("data-saldo-o-00-00").text);
                Click("action-otworz-szczegoly");
                Assert.AreEqual(3, day);
            }
            model.Periods.Add(new Logbook.Period { Name = "A" });
            model.Periods.Add(new Logbook.Period { Name = "B" });
            using (new LogbookView(host, model, Page.Finance))
            {
                yield return null;
                Click("action-zmien-okres");
                SkinCatalog.Select("dysp", false);
                Assert.AreEqual("B", host.Q<Label>("period").text);
            }
            using (new LogbookView(host, model, Page.Finance))
            {
                yield return null;
                Assert.AreSame(host.Q<Button>("action-zmien-okres"), host.panel.focusController.focusedElement);
            }
        }

        [UnityTest]
        public IEnumerator FilterAndOpenLedger()
        {
            string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString());
            try
            {
                var ledger = new DeliveryLedger(file);
                ledger.Accept("pending", 0);
                var a = ledger.Accept("A", 0);
                var b = ledger.Accept("B", 0);
                ledger.ConfirmUnload(a, 10m);
                ledger.ConfirmUnload(b, 20m);
                var snapshot = ledger.Read();
                Guid opened = Guid.Empty;
                var model = new Logbook { Open = id => opened = id };
                model.ReadLedger(snapshot.Balance, snapshot.Deliveries, x => x.Id, x => x.DefinitionId,
                    x => x.Payment, x => x.Id == b ? "Magazyn" : "Skład");
                Assert.AreEqual(30m, model.Periods[0].Income);
                Assert.AreEqual(2, model.Receipts.Count);
                using var view = new LogbookView(host, model, Page.History);
                yield return null;
                Click("receipt-" + b);
                SkinCatalog.Select("list", false);
                Assert.AreEqual(b, model.Selected);
                host.Q<TextField>("query").value = "magazyn";
                Click("action-filtruj");
                Assert.IsNull(host.Q<Button>("receipt-" + a));
                Click("action-otworz");
                Assert.AreEqual(b, opened);
            }
            finally
            {
                File.Delete(file);
                File.Delete(file + ".lock");
            }
        }
    }
}
