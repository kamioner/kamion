using System;
using System.Collections.Generic;
using System.IO;
using Game.Core.Settings;
using NUnit.Framework;

namespace SettingsRunner.Tests
{
    public sealed class SettingsSaveFailureTests
    {
        const string Corrupt = "{\"schemaVersion\":1,\"fpsCap\":";
        const string Future = "{\"schemaVersion\":9,\"fpsCap\":75,\"graphicsTier\":\"future-tier\"," +
            "\"volumes\":{\"master\":0.4,\"futureChannel\":0.25},\"extra\":[9007199254740993]}";

        string m_Directory;

        [SetUp]
        public void SetUp()
        {
            m_Directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(m_Directory, true);

        [TestCase(true)]
        [TestCase(false)]
        public void DeniedReplacementKeepsLastValidSettings(bool corruptPrimary)
        {
            var store = new PcSettingsStore(m_Directory);
            File.WriteAllText(store.FilePath, corruptPrimary ? Corrupt : Future);
            File.WriteAllText(store.BackupPath, corruptPrimary ? Future : "{\"schemaVersion\":1,\"fpsCap\":30}");
            // Block quarantine during Load so the corrupt main still exists when Save starts.
            Directory.CreateDirectory(store.CorruptPath);
            var data = store.Load(out var initial);
            Directory.Delete(store.CorruptPath);
            Assert.That(File.Exists(store.FilePath), Is.True);
            Assert.That(initial.Source, Is.EqualTo(corruptPrimary
                ? PcSettingsLoadReport.Origin.Backup : PcSettingsLoadReport.Origin.File));
            Assert.That(data.fpsCap, Is.EqualTo(75));
            data.fpsCap = 120;
            using (File.Open(store.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => store.Save(data));
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(corruptPrimary ? Corrupt : Future));
            var reopened = new PcSettingsStore(m_Directory);
            var recovered = reopened.Load(out var report);
            Assert.That(report.Source, Is.EqualTo(corruptPrimary
                ? PcSettingsLoadReport.Origin.Backup : PcSettingsLoadReport.Origin.File));
            Assert.That(recovered.fpsCap, Is.EqualTo(75));
            Assert.That(report.FileSchemaVersion, Is.EqualTo(9));

            if (corruptPrimary) Assert.That(File.ReadAllText(reopened.CorruptPath), Is.EqualTo(Corrupt));

            recovered.fpsCap = 120;
            reopened.Save(recovered);
            Assert.That(reopened.Load(out report).fpsCap, Is.EqualTo(120));
            Assert.That(report.Source, Is.EqualTo(PcSettingsLoadReport.Origin.File));
            Assert.That(report.FileSchemaVersion, Is.EqualTo(9));
            var saved = UserJson.ReadRawObjectOrNull(File.ReadAllText(reopened.FilePath));
            Assert.That(saved["graphicsTier"], Is.EqualTo("\"future-tier\""));
            Assert.That(saved["extra"], Is.EqualTo("[9007199254740993]"));
            var volumes = (Dictionary<string, object>)saved["volumes"];
            Assert.That(volumes["futureChannel"], Is.EqualTo("0.25"));
            Assert.That(File.ReadAllText(reopened.BackupPath), Is.EqualTo(Future));
            Assert.That(File.Exists(reopened.TempPath), Is.False);
        }

        [Test]
        public void SuccessfulReplaceKeepsValidBackupAndQuarantinesCorruptPrimary()
        {
            var store = new PcSettingsStore(m_Directory);
            File.WriteAllText(store.FilePath, Corrupt);
            File.WriteAllText(store.BackupPath, Future);
            var data = PcSettingsData.Defaults();
            data.fpsCap = 120;
            store.Save(data);

            Assert.That(store.Load(out var report).fpsCap, Is.EqualTo(120));
            Assert.That(report.FileSchemaVersion, Is.EqualTo(9));
            Assert.That(File.ReadAllText(store.BackupPath), Is.EqualTo(Future));
            Assert.That(File.ReadAllText(store.CorruptPath), Is.EqualTo(Corrupt));
        }
    }
}

