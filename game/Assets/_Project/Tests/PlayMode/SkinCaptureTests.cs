using System.Collections;
using System.IO;
using Game.UI.Driving;
using Game.UI.Settings;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class SkinCaptureTests
    {
        static IEnumerator Capture(string path)
        {
            for (int i = 0; i < 8; i++) yield return null;
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 120 && !File.Exists(path); i++) yield return null;
            Assert.IsTrue(File.Exists(path), path);
        }

        [UnityTest]
        public IEnumerator LivePanels()
        {
            var dir = System.Environment.GetEnvironmentVariable("KAMION_SKIN_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            yield return SceneManager.LoadSceneAsync("DrivingLab");
            for (int i = 0; i < 15; i++) yield return null;
            var hud = Object.FindAnyObjectByType<DrivingHud>();
            Assert.NotNull(hud);
            hud.OverrideDesktop(true);
            var original = SkinCatalog.Current.Info.id;
            try
            {
                foreach (string id in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(id, false);
                    string prefix = Path.Combine(dir, id + "-");
                    yield return Capture(prefix + "hud.png");
                    var model = new DispatchModel();
                    model.Sync(System.Array.Empty<string>(), System.Array.Empty<string>(), null,
                        "Plac treningowy", null);
                    using (var board = new DispatchBoard(model, () => { }))
                    {
                        yield return Capture(prefix + "baza.png");
                        board.ShowOffers();
                        yield return Capture(prefix + "oferty.png");
                    }
                    var settings = PcSettingsPanel.Create(null);
                    settings.ShowTab(PcSettingsTexts.TabGameplay);
                    yield return Capture(prefix + "ustawienia.png");
                    settings.Cancel();
                    yield return null;
                }
            }
            finally { SkinCatalog.Select(original, false); }
        }
    }
}
