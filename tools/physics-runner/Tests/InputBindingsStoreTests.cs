using System;
using System.IO;
using System.Text.Json;
using Game.Controls;
using Xunit;

namespace PhysicsRunner.Tests
{
    public sealed class InputBindingsStoreTests : IDisposable
    {
        const string Overrides = "{\"bindings\":[{\"id\":\"1f2e\",\"path\":\"<Keyboard>/i\"}]}";

        readonly string DirectoryPath = Path.Combine(Path.GetTempPath(), "kamion-bindings-" + Guid.NewGuid().ToString("N"));
        readonly PadKeyboardFeel Feel = PadKeyboardFeel.Defaults();
        string FilePath => Path.Combine(DirectoryPath, InputBindingsStore.FileName);

        public InputBindingsStoreTests() => Directory.CreateDirectory(DirectoryPath);

        [Fact]
        public void NewerSchema_SurvivesTwoSavesWithEdits()
        {
            File.WriteAllText(FilePath, """
                {
                    "schema": 9,
                    "stickExponent": 2,
                    "futureCalibration": {"curve": [true, null, {"gain": 0.125}]},
                    "futureId": 9007199254740993,
                    "future\"label": "krzywa\tA",
                    "futureOptional": null,
                    "overrides":
                """ + JsonSerializer.Serialize(Overrides) + "}");

            var store = InputBindingsStore.LoadFromFile(FilePath, Feel);
            Assert.Equal(2f, store.Tuning.StickExponent);
            Assert.Equal(Overrides, store.OverridesJson);
            store.Tuning.StickExponent = 2.25f;
            store.SaveToFile(FilePath);
            string firstSave = File.ReadAllText(FilePath);

            store = InputBindingsStore.LoadFromFile(FilePath, Feel);
            store.Tuning.StickExponent = 2.5f;
            store.SaveToFile(FilePath);

            AssertFutureSave(firstSave, 2.25f);
            AssertFutureSave(File.ReadAllText(FilePath), 2.5f);
            Assert.Equal(9, store.Schema);
            Assert.False(File.Exists(FilePath + ".tmp"));
        }

        static void AssertFutureSave(string json, float exponent)
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            Assert.Equal(9, root.GetProperty("schema").GetInt32());
            Assert.Equal(exponent, root.GetProperty("stickExponent").GetSingle());
            Assert.Equal(Overrides, root.GetProperty("overrides").GetString());
            var curve = root.GetProperty("futureCalibration").GetProperty("curve");
            Assert.Equal(3, curve.GetArrayLength());
            Assert.True(curve[0].GetBoolean());
            Assert.Equal(JsonValueKind.Null, curve[1].ValueKind);
            Assert.Equal(0.125, curve[2].GetProperty("gain").GetDouble());
            Assert.Equal("9007199254740993", root.GetProperty("futureId").GetRawText());
            Assert.Equal("krzywa\tA", root.GetProperty("future\"label").GetString());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("futureOptional").ValueKind);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void LegacyDocument_MigratesToCurrentSchema(bool bareOverrides)
        {
            string input = bareOverrides ? Overrides
                : "{\"stickExponent\":2.25,\"overrides\":" + JsonSerializer.Serialize(Overrides) + "}";
            File.WriteAllText(FilePath, input);

            var store = InputBindingsStore.LoadFromFile(FilePath, Feel);
            Assert.Equal(bareOverrides ? Feel.stickExponent : 2.25f, store.Tuning.StickExponent);
            Assert.Equal(Feel.stickDeadZone, store.Tuning.StickDeadZone);
            Assert.Equal(Overrides, store.OverridesJson);
            store.SaveToFile(FilePath);

            using var output = JsonDocument.Parse(File.ReadAllText(FilePath));
            Assert.Equal(InputBindingsStore.CurrentSchema, output.RootElement.GetProperty("schema").GetInt32());
            Assert.Equal(store.Tuning.StickExponent, output.RootElement.GetProperty("stickExponent").GetSingle());
            Assert.Equal(Overrides, output.RootElement.GetProperty("overrides").GetString());
            Assert.False(output.RootElement.TryGetProperty("bindings", out _));
            Assert.False(File.Exists(FilePath + ".bad"));
        }

        public void Dispose() => Directory.Delete(DirectoryPath, recursive: true);
    }
}
