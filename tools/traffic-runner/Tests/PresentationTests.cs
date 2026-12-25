using System;
using System.IO;
using System.Text.Json;
using Game.Gameplay.Traffic;
using UnityEngine;
using Xunit;

namespace TrafficRunner.Tests
{
    public class PresentationTests
    {
        [Fact]
        public void ActualCarsHaveDedicatedLensesAndFarAtlas()
        {
            var props = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(
                Application.dataPath + "/../../art-source/world/props/props_meta.json"));
            int cars = 0;
            foreach (var model in props.GetProperty("prototypes").EnumerateObject())
            {
                if (!model.Name.StartsWith("car_", StringComparison.Ordinal)) continue;
                cars++;
                var near = model.Value.GetProperty("materials").Deserialize<string[]>();
                Assert.Contains("car_light_head", near);
                Assert.Contains("car_light_tail", near);
                foreach (string lod in new[] { "materials_lod1", "materials_lod2" })
                    Assert.Contains("vehicle_lod_details", model.Value.GetProperty(lod).Deserialize<string[]>());
            }
            Assert.True(cars >= 24);
        }

        [Theory]
        [InlineData(42, 0, 0, false)]
        [InlineData(9, 0, 0.1f, false)]
        [InlineData(-6, 0, 0, true)]
        [InlineData(3, 0, 0, true)]
        [InlineData(42, 0.1f, 0, true)]
        [InlineData(42, 0, 0.5f, true)]
        public void AutomaticLights(float degrees, float rain, float wet, bool on) =>
            Assert.Equal(on, RoadTrafficPresentation.LightsOn(degrees, rain, wet));

        [Fact]
        public void BrakeLampsHoldAcrossControllerCorrectionsAndStop()
        {
            var car = new RoadTrafficPresentation();
            car.StepBrake(-0.02f, 12, 0.02f);
            Assert.False(car.Braking);
            car.StepBrake(-2, 11, 0.02f);
            Assert.True(car.Braking);
            car.StepBrake(0, 11, 0.1f);
            Assert.True(car.Braking);
            car.StepBrake(0, 11, 0.1f);
            Assert.False(car.Braking);
            car.StepBrake(0, 0, 1);
            Assert.True(car.Braking);
            car.StepBrake(1.5f, 1, 0.2f);
            Assert.False(car.Braking);
        }
    }
}
