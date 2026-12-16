using System;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class B938Tests
    {
        // EditMode has no direct Game.UI reference.
        static Type UI(string name) => Type.GetType("Game.UI." + name + ", Game.UI", true);

        [Test]
        public void SwitchCompanyWithOpenQuote()
        {
            var catalog = UI("Skins.SkinCatalog");
            var select = catalog.GetMethod("Select");
            var original = catalog.GetProperty("Current").GetValue(null);
            var info = original.GetType().GetField("Info").GetValue(original);
            var id = info.GetType().GetField("id").GetValue(info);
            var type = UI("Skins.M06.TruckModel");
            var model = Activator.CreateInstance(type);
            var asset = VehicleDataAsset.LoadDefault();
            var rig = new CombinationModel(asset.CreateModel(), asset.CreateTrailer(), true);
            var cab = Activator.CreateInstance(UI("CabDisplays.CabDisplayState"));
            // WORKING_VALUE fixture, same truck and tank throughout.
            cab.GetType().GetField("FuelLitres").SetValue(cab, 90f);
            cab.GetType().GetField("FuelCapacityLitres").SetValue(cab, 100f);
            var calculate = Delegate.CreateDelegate(UI("Skins.M06.QuoteFuel"), typeof(FuelQuote).GetMethod("Calculate"));
            int calls = 0;
            Action<double, decimal> purchase = (_, __) => calls++;
            void Sample(string company, decimal balance)
            {
                type.GetMethod("SampleCompany").Invoke(model, new object[] { cab, rig, company, balance });
                Assert.AreEqual(balance, type.GetProperty("AvailablePln").GetValue(model));
            }
            void Prepare() => type.GetMethod("PrepareFuel").Invoke(model, new object[] { 20d, 6m, calculate });
            bool CanBuy() => (bool)type.GetProperty("CanBuy").GetValue(model);
            bool Buy() => (bool)type.GetMethod("FinishFuel").Invoke(model, new object[] { true });
            try
            {
                foreach (string skin in new[] { "dysp", "list" })
                {
                    select.Invoke(null, new object[] { skin, false });
                    Sample("A", 60m);
                    type.GetField("Purchase").SetValue(model, purchase);
                    Prepare();
                    Assert.IsTrue(CanBuy());
                    Sample("B", 0m);
                    bool stale = Buy();
                    Assert.IsNull(type.GetField("Purchase").GetValue(model));
                    type.GetField("Purchase").SetValue(model, purchase);
                    Prepare();
                    bool empty = CanBuy();
                    Sample("A", 60m);
                    type.GetField("Purchase").SetValue(model, purchase);
                    Prepare();
                    TestContext.WriteLine($"{skin} WORKING_VALUE 90/100 L 20 L x 6 PLN A60 B0 A60 stale={stale} empty={empty} calls={calls} restored={CanBuy()}");
                    Assert.IsFalse(stale);
                    Assert.IsFalse(empty);
                    Assert.IsTrue(CanBuy());
                    Sample("B", 60m);
                    Assert.IsNull(type.GetProperty("Quote").GetValue(model));
                    type.GetField("Purchase").SetValue(model, purchase);
                    Assert.IsFalse(Buy());
                    Prepare();
                    Assert.IsTrue(CanBuy());
                    Sample("B", 59m);
                    Assert.IsFalse(Buy());
                    Prepare();
                    Assert.IsFalse(Buy());
                }
                Assert.Zero(calls);
            }
            finally { select.Invoke(null, new[] { id, false }); }
        }
    }
}
