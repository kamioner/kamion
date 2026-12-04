using Game.Controls;
using Xunit;
using Xunit.Abstractions;

namespace ControlsRunner.RebindTests
{
    public class RebindPromptTests
    {
        readonly ITestOutputHelper m_Output;

        public RebindPromptTests(ITestOutputHelper output) => m_Output = output;

        [Theory]
        [InlineData(false, "<Keyboard>/backspace", "Backspace", "Naciśnij klawisz")]
        [InlineData(true, "<Gamepad>/start", "środkowy prawy przycisk", "Naciśnij przycisk pada")]
        public void PromptNamesCancelControlOfSelectedPage(bool gamepad, string expectedPath, string expectedLabel, string instruction)
        {
            string path = DrivingActionCatalog.RebindCancelPath(gamepad);
            string label = gamepad ? DrivingActionCatalog.GamepadControlLabel(path) : DrivingActionCatalog.KeyboardControlLabel(path);
            string prompt = DrivingActionCatalog.RebindPromptPl(gamepad);

            Assert.Equal(expectedPath, path);
            Assert.Equal(expectedLabel, label);
            Assert.Equal($"{instruction} ({(gamepad ? "Backspace lub " : "")}{label} = anuluj)…", prompt);
            m_Output.WriteLine(prompt);
        }
    }
}
