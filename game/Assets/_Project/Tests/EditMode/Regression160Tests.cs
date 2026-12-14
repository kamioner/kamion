using System;
using System.IO;
using Game.Controls;
using Game.Core.Settings;
using NUnit.Framework;

namespace Game.Tests
{
    public class Regression160Tests
    {
        [Test]
        public void LegacyParkingBrakeAndClearedHorn_SurviveTwoLoadSaveCycles()
        {
            const string map = DrivingActionCatalog.KeyboardMap;
            const string current = map + "/ParkingBrake";
            const string legacy = map + "/LegacyParkingBrake";
            var renames = new[,] { { legacy, current } };
            var feel = PadKeyboardFeel.Defaults();
            string directory = Path.Combine(Path.GetTempPath(), "kamion-b160-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = Path.Combine(directory, InputBindingsStore.FileName);
                string expected;
                using (var initial = new DrivingActions())
                {
                    initial.SetOverride(map, DrivingActionCatalog.ParkingBrake, 0, "<Keyboard>/f8");
                    initial.SetOverride(map, DrivingActionCatalog.Horn, 0, "");
                    expected = initial.SaveOverrides();
                }

                StringAssert.Contains(current, expected);
                File.WriteAllText(path, expected.Replace(current, legacy));

                for (int cycle = 1; cycle <= 2; cycle++)
                {
                    var store = InputBindingsStore.LoadFromFile(path, feel);
                    if (cycle == 2)
                        Assert.AreEqual(expected, store.OverridesJson, "Second load must already be migrated");

                    string migrated = InputBindingsStore.RenameActions(store.OverridesJson, renames);
                    Assert.AreEqual(expected, migrated, $"Complete binding set after migration {cycle}");
                    using var restored = new DrivingActions();
                    Assert.IsTrue(restored.LoadOverrides(migrated));
                    Assert.AreEqual("<Keyboard>/f8", restored.Keyboard.ParkingBrake.bindings[0].effectivePath);
                    Assert.AreEqual("", restored.Keyboard.Horn.bindings[0].overridePath);
                    restored.SaveTo(store, path);
                }

                Assert.AreEqual(expected, InputBindingsStore.LoadFromFile(path, feel).OverridesJson);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
