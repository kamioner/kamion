using System;
using System.IO;
using Game.Gameplay;
using Xunit;
using Step = Game.Gameplay.DeliveryFiles.Step;

public sealed class DeliveryCrashTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(dir, true);
    string Book => Path.Combine(dir, "deliveries.bin");
    DeliveryLedger Ledger => new(Book);

    static void Interrupt(string file, Step step, Action write)
    {
        DeliveryFiles.Probe = (path, at) =>
        {
            if (path == file && at == step)
                throw new IOException("Brak miejsca na dysku", unchecked((int)0x80070070));
        };
        try { Assert.Equal(0x70, Assert.Throws<IOException>(write).HResult & 0xffff); }
        finally { DeliveryFiles.Probe = null; }
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5)]
    public void InterruptPaymentAndRetry(int cut)
    {
        var id = Ledger.Accept("job", 80);
        Interrupt(Book, (Step)cut, () => Ledger.ConfirmUnload(id, 120));
        bool paid = cut >= (int)Step.Published;
        Assert.Equal(paid ? 200 : 80, Ledger.Read().Balance);
        Assert.Equal(File.ReadAllBytes(Book), File.ReadAllBytes(Book + ".bak"));
        Assert.Equal(paid ? DeliveryLedger.Result.AlreadyPaid : DeliveryLedger.Result.Paid,
            Ledger.ConfirmUnload(id, 120));
        File.Delete(Book);
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, Ledger.ConfirmUnload(id, 999));
        Assert.Equal(200, Ledger.Read().Balance);
        Assert.Equal(120, Assert.Single(Ledger.Read().Deliveries).Payment);
    }

    [Fact]
    public void CannotAcknowledgePaymentUntilBackupPublished()
    {
        var id = Ledger.Accept("job", 0);
        using (File.Open(Book + ".bak", FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(() => Ledger.ConfirmUnload(id, 120));
            Assert.ThrowsAny<IOException>(() => Ledger.ConfirmUnload(id, 120));
        }
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, Ledger.ConfirmUnload(id, 120));
        Assert.Equal(File.ReadAllBytes(Book), File.ReadAllBytes(Book + ".bak"));
    }
}
