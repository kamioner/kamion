using Game.Core.Settings;
using Game.Rendering;
using Game.UI.Settings;
using System.Reflection;
using UnityEngine;

var cases = new (string Id, string Gpu, int Vram, int Ram, string Auto)[]
{
    ("D74-1660", "GeForce GTX 1660", 6144, 12000, "High"),
    ("D74-590", "Radeon RX 590", 8192, 12000, "High"),
    ("VRAM-3499", "Fixture dGPU", 3499, 12000, "Low"),
    ("VRAM-3500", "Fixture dGPU", 3500, 12000, "Medium"),
    ("VRAM-5499", "Fixture dGPU", 5499, 12000, "Medium"),
    ("VRAM-5500", "Fixture dGPU", 5500, 12000, "High"),
    ("RAM-10999", "Fixture dGPU", 5500, 10999, "Medium"),
    ("RAM-11000", "Fixture dGPU", 5500, 11000, "High"),
    ("VRAM-0", "Fixture dGPU", 0, 12000, "Medium"),
    ("iGPU-shared", "Intel(R) HD Graphics 630", 6144, 12000, "Low"),
};

using var csv = new StreamWriter(args[0]);
csv.WriteLine("case,gpu,vram_mb,ram_mb,phase,flag,expected,actual,model_tier,saved_tier,cap,vsync");
int count = 0;
foreach (var hardware in cases)
{
    SystemInfo.graphicsDeviceName = hardware.Gpu;
    SystemInfo.graphicsMemorySize = hardware.Vram;
    SystemInfo.systemMemorySize = hardware.Ram;
    PlayerPrefs.ClearFixture();
    Application.persistentDataPath = Path.GetFullPath(Path.Combine(args[1], hardware.Id));
    Directory.CreateDirectory(Application.persistentDataPath);

    string settingsPath = Path.Combine(Application.persistentDataPath, PcSettingsStore.FileName);
    string phase = "";
    string flag = null;

    void Check(string expected, string model, string saved)
    {
        string actual = QualityTiers.Current;
        string modelTier = PcSettingsRuntime.Current.graphicsTier;
        string savedTier = QualityTiers.SavedTier;
        if (actual != expected || modelTier != model || savedTier != saved ||
            Application.targetFrameRate != 60 || QualitySettings.vSyncCount != 0)
            throw new InvalidOperationException($"{hardware.Id}/{phase}: {actual}, {modelTier}, {savedTier}");
        csv.WriteLine($"{hardware.Id},{hardware.Gpu},{hardware.Vram},{hardware.Ram},{phase},{flag},{expected},{actual},{modelTier},{savedTier},{Application.targetFrameRate},{QualitySettings.vSyncCount}");
        count++;
    }

    void Boot(string name, string argument = null, bool newProcess = true)
    {
        phase = name;
        flag = argument;
        if (newProcess)
        {
            foreach (string fieldName in new[] { "s_Store", "s_Current", "s_DisplayApplied", "s_LoadedFrom" })
                typeof(PcSettingsRuntime).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static)!
                    .SetValue(null, null);
            QualitySettings.level = 3;
        }
        BootstrapExcerpt.Awake(new FixtureLaunchArguments(argument));
    }

    Boot("fresh-auto");
    Check(hardware.Auto, "auto", null);
    if (File.Exists(settingsPath)) throw new InvalidOperationException("Fresh start created settings.");

    Boot("fresh-forced-high", "High");
    Check("High", "auto", null);
    if (File.Exists(settingsPath)) throw new InvalidOperationException("Forced start created settings.");

    Boot("fresh-after-forced");
    Check(hardware.Auto, "auto", null);

    var settings = PcSettingsRuntime.Current.Clone();
    settings.graphicsTier = "low";
    PcSettingsRuntime.Commit(settings);
    byte[] lowFile = File.ReadAllBytes(settingsPath);

    Boot("saved-low");
    Check("Low", "low", "Low");

    Boot("forced-high", "High");
    Check("High", "low", "Low");
    if (!File.ReadAllBytes(settingsPath).SequenceEqual(lowFile))
        throw new InvalidOperationException("Flag altered settings file.");

    Boot("return-to-boot", "High", newProcess: false);
    Check("High", "low", "Low");
    if (!File.ReadAllBytes(settingsPath).SequenceEqual(lowFile))
        throw new InvalidOperationException("Return to Boot altered settings file.");

    settings = PcSettingsRuntime.Current.Clone();
    settings.hudScale = 1.1f;
    PcSettingsRuntime.Commit(settings);
    phase = "hud-only";
    Check("High", "low", "Low");
    Boot("restart-without-flag");
    Check("Low", "low", "Low");

    settings = PcSettingsRuntime.Current.Clone();
    settings.graphicsTier = "auto";
    PcSettingsRuntime.Commit(settings);
    Boot("restart-after-menu-auto");
    Check(hardware.Auto, "auto", null);
}
Console.WriteLine($"PASS: {cases.Length} hardware fixtures x 9 test states = {count} verified rows.");

