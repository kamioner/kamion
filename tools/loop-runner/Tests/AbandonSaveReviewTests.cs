using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using Game.Gameplay;
using Xunit;
using Gate = Game.Core.SaveVersionGate.Result;
using Payment = Game.Gameplay.DeliveryLedger.Result;

// Przegląd zapisu kursów (deliveries.bin v1/v2/v3) po dodaniu „Porzuć kurs” (commit 2895cdad30).
// Testy odtwarzające błędy mają suffix _REPRO i pinują AKTUALNE zachowanie z komentarzem,
// jakie zachowanie byłoby poprawne — kodu gry nie zmieniamy (robi to codex-petla-odbior2-s25).
public sealed class AbandonSaveReviewTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    readonly Guid profile = Guid.NewGuid();
    string LedgerPath(string sub = "") => Path.Combine(dir, sub, "deliveries.bin");
    DeliveryLedger Ledger(string sub = "") => new(LedgerPath(sub));
    DeliveryRecovery Recovery(string sub = "") => new(Path.Combine(dir, sub));
    string Sub(string name)
    {
        var path = Path.Combine(dir, name);
        Directory.CreateDirectory(path);
        return name;
    }
    public void Dispose() => Directory.Delete(dir, true);

    sealed class Entry
    {
        public Guid Id;
        public string Def;
        public byte Flag; // 0 = pending, 1 = paid (+Amount), 2 = abandoned (v3 only)
        public decimal Amount;
    }

    // Ręczny writer zgodny z DeliveryLedger.Replay: v1 bez CRC, v2/v3 z CRC na końcu.
    static void WriteLedger(string path, int version, decimal opening, Entry[] entries, int trailingBytes = 0)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream, new UTF8Encoding(false, true));
        writer.Write(version);
        writer.Write(opening);
        writer.Write(entries.Length);
        foreach (var e in entries)
        {
            writer.Write(e.Id.ToByteArray());
            writer.Write(e.Def);
            writer.Write(e.Flag);
            if (e.Flag == 1) writer.Write(e.Amount);
        }
        for (int i = 0; i < trailingBytes; i++) writer.Write((byte)0);
        writer.Flush();
        if (version >= 2)
        {
            long length = stream.Position;
            stream.Position = 0;
            uint crc = uint.MaxValue;
            var buffer = new byte[8192];
            long remaining = length;
            while (remaining > 0)
            {
                int read = stream.Read(buffer, 0, (int)Math.Min(remaining, buffer.Length));
                for (int i = 0; i < read; i++)
                {
                    crc ^= buffer[i];
                    for (int bit = 0; bit < 8; bit++)
                        crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
                }
                remaining -= read;
            }
            stream.Position = length;
            writer.Write(~crc);
            writer.Flush();
        }
    }

    static int VersionOf(string path) => BitConverter.ToInt32(File.ReadAllBytes(path), 0);

    DeliveryRecovery.Binding Terms(string definition, int grosz = 24300) => new()
    {
        profile = profile.ToString("N"), definition = definition,
        grosz = grosz, leg = 0, tractor = "truck", trailer = "box", preset = "Cargo24t"
    };

    DriveCheckpoint Point(Guid id, string road = "road") => new()
    {
        version = DriveCheckpoint.CurrentVersion, tripId = id.ToString(),
        regionId = "r", roadId = road, nextRegionId = ""
    };

    // ---------- zgodność v1 / v2 / v3 ----------

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LegacyPaidHistoryUnlocksMemoryWithoutChangingExistingTerms(int version)
    {
        var pending = Guid.NewGuid();
        WriteLedger(LedgerPath(), version, 17m, new[] {
            new Entry { Id = Guid.NewGuid(), Def = "job", Flag = 1, Amount = 123m },
            new Entry { Id = Guid.NewGuid(), Def = "job", Flag = 1, Amount = 125m },
            new Entry { Id = pending, Def = "job", Flag = 0 }
        });
        var flow = new DeliveryFlow(pending, "job");
        Assert.Equal(Gate.Allowed, Recovery().AutoSave(Point(pending), flow, Terms("job")));
        Assert.Equal(Gate.Allowed, Recovery().Inspect(profile, out _, out var old, out _));
        Assert.False(old.WithoutGps);
        Assert.True(Ledger().Read().KnowsRoute("job", id => id));
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(pending, 243));
        Assert.Equal(508m, Ledger().Read().Balance);
        var fresh = Ledger().Accept("job", 0, id => id);
        Assert.Equal(4, VersionOf(LedgerPath()));
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(fresh, 243));
        Assert.Equal(781m, Ledger().Read().Balance);
        Assert.Null(DeliveryReceipt.Find(Ledger().Read(), pending).MemoryBonus);
    }

    [Fact]
    public void V1PaidEntryLoadsAndUpgradesToV2OnNextWrite()
    {
        var id = Guid.NewGuid();
        WriteLedger(LedgerPath(), 1, 8m, new[] { new Entry { Id = id, Def = "łódź", Flag = 1, Amount = 2m } });
        var snap = Ledger().Read();
        Assert.Equal(10m, snap.Balance);
        var receipt = DeliveryReceipt.Find(snap, id);
        Assert.Equal(DeliveryReceipt.Status.Paid, receipt.State);
        Assert.Equal(2m, receipt.Payment);
        Assert.False(Assert.Single(snap.Deliveries).IsAbandoned);

        var next = Ledger().Accept("nowy", 0m);
        Assert.Equal(2, VersionOf(LedgerPath())); // v1 -> v2 przy pierwszym zapisie
        snap = Ledger().Read();
        Assert.Equal(2, snap.Deliveries.Count);
        Assert.Equal(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(snap, next).State);
        Assert.Equal(10m, snap.Balance);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(255)]
    public void V1RejectsFlagBytesAboveOne(byte flag)
    {
        var sub = Sub("v1flag" + flag);
        WriteLedger(LedgerPath(sub), 1, 0m, new[] { new Entry { Id = Guid.NewGuid(), Def = "job", Flag = flag } });
        Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
    }

    [Fact]
    public void V3RoundTripsPaidAndAbandonedAndStaysV3()
    {
        const decimal opening = 40m;
        var paid = Ledger().Accept("platny", opening);
        Assert.Equal(2, VersionOf(LedgerPath()));
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(paid, 10m));
        Assert.Equal(2, VersionOf(LedgerPath())); // sama wypłata nie podnosi wersji do v3

        var dropped = Ledger().Accept("porzucony", 0m);
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(dropped));
        Assert.Equal(3, VersionOf(LedgerPath()));
        Assert.Equal(3, VersionOf(LedgerPath() + ".bak")); // .bak po rozliczeniu = stan v3

        var snap = Ledger().Read();
        Assert.Equal(opening + 10m, snap.Balance);
        Assert.Equal(2, snap.Deliveries.Count);
        Assert.Equal(DeliveryReceipt.Status.Paid, DeliveryReceipt.Find(snap, paid).State);
        var abandoned = DeliveryReceipt.Find(snap, dropped);
        Assert.Equal(DeliveryReceipt.Status.Abandoned, abandoned.State);
        Assert.Null(abandoned.Payment);

        var third = Ledger().Accept("trzeci", 0m); // v3 zostaje v3, bo wiersz porzucony zostaje w historii
        Assert.Equal(3, VersionOf(LedgerPath()));
        Assert.Equal(3, Ledger().Read().Deliveries.Count);
        Assert.Equal(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(Ledger().Read(), third).State);
    }

    [Fact]
    public void V3RejectsFlagByteThreeEvenWithValidCrc()
    {
        var sub = Sub("v3flag3");
        WriteLedger(LedgerPath(sub), 3, 0m, new[] { new Entry { Id = Guid.NewGuid(), Def = "job", Flag = 3 } });
        Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
    }

    [Fact]
    public void V3RejectsCrcMismatch()
    {
        var sub = Sub("v3crc");
        var id = Ledger(sub).Accept("job", 5m);
        Assert.Equal(Payment.Abandoned, Ledger(sub).Abandon(id));
        Assert.Equal(3, VersionOf(LedgerPath(sub)));
        var data = File.ReadAllBytes(LedgerPath(sub));
        data[30] ^= 1; // bit w treści, CRC nieaktualne
        File.WriteAllBytes(LedgerPath(sub), data);
        File.Delete(LedgerPath(sub) + ".bak");
        Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
    }

    [Fact]
    public void V2RejectsMalformedEntries()
    {
        var dup = Guid.NewGuid();
        var cases = new (string name, Entry[] entries, int trailing)[]
        {
            ("dup", new[] { new Entry { Id = dup, Def = "a", Flag = 0 }, new Entry { Id = dup, Def = "b", Flag = 0 } }, 0),
            ("space", new[] { new Entry { Id = Guid.NewGuid(), Def = " ", Flag = 0 } }, 0),
            ("empty", Array.Empty<Entry>(), 0),
            ("trailing", new[] { new Entry { Id = Guid.NewGuid(), Def = "a", Flag = 0 } }, 1),
        };
        foreach (var (name, entries, trailing) in cases)
        {
            var sub = Sub("v2" + name);
            WriteLedger(LedgerPath(sub), 2, 1m, entries, trailing);
            Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
        }
    }

    [Fact]
    public void LongUnicodeDefinitionRoundTripsV2AndV3AndHitsNameLimit()
    {
        var longDef = new string('ł', 200) + new string('a', 100); // 500 bajtów UTF-8 > 127 -> 2-bajtowy prefix
        var id = Ledger().Accept(longDef, 0m);
        Assert.Equal(longDef, Assert.Single(Ledger().Read().Deliveries).DefinitionId);
        Assert.Equal(2, VersionOf(LedgerPath()));
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(id));
        Assert.Equal(3, VersionOf(LedgerPath()));
        Assert.Equal(longDef, Assert.Single(Ledger().Read().Deliveries).DefinitionId);

        var boundary = Ledger().Accept(new string('x', 4096), 0m); // MaxNameBytes = 4096 bajty
        Assert.NotEqual(Guid.Empty, boundary);
        Assert.Throws<InvalidDataException>(() => Ledger().Accept(new string('x', 4097), 0m));
    }

    // ---------- plik uszkodzony: wersja vs treść ----------

    [Fact]
    public void UnknownVersionFiveThrowsNotSupportedEvenWithValidBak()
    {
        var sub = Sub("v5");
        var id = Ledger(sub).Accept("job", 7m); // tworzy też ważny .bak
        Assert.True(File.Exists(LedgerPath(sub) + ".bak"));
        WriteLedger(LedgerPath(sub), 5, 7m, new[] { new Entry { Id = id, Def = "job", Flag = 0 } });
        var before = File.ReadAllBytes(LedgerPath(sub));
        Assert.Throws<NotSupportedException>(() => Ledger(sub).Read());
        Assert.Equal(before, File.ReadAllBytes(LedgerPath(sub))); // primary nietknięte, brak fallbacku na .bak
    }

    // BUG PK-1 (REPRO): pojedynczy bit w polu wersji (pierwsze 4 bajty) daje NotSupportedException
    // zamiast InvalidDataException, więc Load() NIE odczytuje ważnego .bak — zapis firmy jest
    // nieczytelny mimo poprawnej kopii zapasowej. Poprawne zachowanie: jak przy każdej innej
    // korupcji treści — InvalidDataException + recovery z .bak.
    [Fact]
    public void VersionFieldCorruptionSkipsBakRecovery_REPRO()
    {
        var sub = Sub("verfield");
        Ledger(sub).Accept("a", 0m);
        Ledger(sub).Accept("b", 0m); // .bak = aktualny, ważny v2
        var data = File.ReadAllBytes(LedgerPath(sub));
        data[0] ^= 0x04; // version 2 -> 6
        File.WriteAllBytes(LedgerPath(sub), data);
        Assert.Throws<NotSupportedException>(() => Ledger(sub).Read()); // AKTUALNE (błąd)
        Assert.Equal(6, VersionOf(LedgerPath(sub))); // primary nie zostało naprawione z .bak
    }

    [Fact]
    public void ContentCorruptionRecoversFromBak()
    {
        var sub = Sub("content");
        var id = Ledger(sub).Accept("a", 12m);
        var good = File.ReadAllBytes(LedgerPath(sub));
        var bak = File.ReadAllBytes(LedgerPath(sub) + ".bak");
        var data = (byte[])good.Clone();
        data[30] ^= 1; // bit w treści -> CRC mismatch -> InvalidDataException -> fallback na .bak
        File.WriteAllBytes(LedgerPath(sub), data);
        var snap = Ledger(sub).Read();
        Assert.Equal(12m, snap.Balance);
        Assert.Equal(id, Assert.Single(snap.Deliveries).Id);
        Assert.Equal(bak, File.ReadAllBytes(LedgerPath(sub) + ".bak")); // .bak nietknięty przy recovery
        Assert.Equal(good, File.ReadAllBytes(LedgerPath(sub))); // primary przepisane z .bak
    }

    // ---------- plik ucięty ----------

    [Fact]
    public void TruncatedV2PrimaryRecoversFromBak()
    {
        var sub = Sub("trunc2");
        var first = Ledger(sub).Accept("a", 3m);
        var second = Ledger(sub).Accept("b", 0m);
        File.WriteAllBytes(LedgerPath(sub), File.ReadAllBytes(LedgerPath(sub))[..30]);
        var snap = Ledger(sub).Read();
        Assert.Equal(3m, snap.Balance);
        Assert.Collection(snap.Deliveries, a => Assert.Equal(first, a.Id), b => Assert.Equal(second, b.Id));
        Assert.Equal(2, VersionOf(LedgerPath(sub))); // primary znowu ważne po recovery
        Assert.Collection(Ledger(sub).Read().Deliveries, a => Assert.Equal(first, a.Id), b => Assert.Equal(second, b.Id));
    }

    [Fact]
    public void TruncatedV3PrimaryRecoversAbandonedEntryFromBak()
    {
        var sub = Sub("trunc3");
        var id = Ledger(sub).Accept("a", 9m);
        Assert.Equal(Payment.Abandoned, Ledger(sub).Abandon(id));
        Assert.Equal(3, VersionOf(LedgerPath(sub)));
        File.WriteAllBytes(LedgerPath(sub), new byte[8]); // < 24 bajty -> "Invalid ledger size"
        var snap = Ledger(sub).Read();
        Assert.Equal(3, VersionOf(LedgerPath(sub)));
        var row = Assert.Single(snap.Deliveries);
        Assert.Equal(id, row.Id);
        Assert.True(row.IsAbandoned);
        Assert.Equal(9m, snap.Balance);
    }

    [Fact]
    public void EmptyPrimaryRecoversFromBakButThrowsWithoutIt()
    {
        var sub = Sub("empty");
        var id = Ledger(sub).Accept("a", 4m);
        File.WriteAllBytes(LedgerPath(sub), Array.Empty<byte>());
        Assert.Equal(id, Assert.Single(Ledger(sub).Read().Deliveries).Id); // recovery z .bak
        File.Delete(LedgerPath(sub) + ".bak");
        File.WriteAllBytes(LedgerPath(sub), Array.Empty<byte>());
        Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
    }

    [Fact]
    public void TruncatedCrcTailRecoversFromBakButThrowsWithoutIt()
    {
        var sub = Sub("crctail");
        Ledger(sub).Accept("a", 6m);
        var full = File.ReadAllBytes(LedgerPath(sub));
        File.WriteAllBytes(LedgerPath(sub), full[..^2]); // ucięty CRC
        Assert.Equal(6m, Ledger(sub).Read().Balance); // recovery z .bak
        File.Delete(LedgerPath(sub) + ".bak");
        File.WriteAllBytes(LedgerPath(sub), full[..^2]);
        Assert.Throws<InvalidDataException>(() => Ledger(sub).Read());
    }

    // ---------- dwukrotne porzucenie ----------

    [Fact]
    public void DoubleAbandonIsIdempotentAndDoesNotRewriteFile()
    {
        const decimal opening = 25m;
        var id = Ledger().Accept("job", opening);
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(id));
        var afterFirst = File.ReadAllBytes(LedgerPath());
        Assert.Equal(3, VersionOf(LedgerPath()));

        Assert.Equal(Payment.Abandoned, Ledger().Abandon(id)); // idempotentne
        Assert.Equal(afterFirst, File.ReadAllBytes(LedgerPath())); // brak przepisywania pliku

        Assert.Equal(Payment.UnknownDelivery, Ledger().Abandon(Guid.NewGuid()));
        Assert.Equal(afterFirst, File.ReadAllBytes(LedgerPath())); // nieznany kurs też bez zapisu

        var snap = Ledger().Read();
        Assert.Equal(opening, snap.Balance);
        var row = Assert.Single(snap.Deliveries);
        Assert.True(row.IsAbandoned);
        Assert.Null(row.Payment);
    }

    [Fact]
    public void TwoAbandonedDeliveriesKeepV3OrderAndBlockOnlyTheirOwnPayout()
    {
        const decimal opening = 10m;
        var a = Ledger().Accept("pierwszy", opening);
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(a));
        var b = Ledger().Accept("drugi", 0m);
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(b));
        Assert.Equal(3, VersionOf(LedgerPath()));

        var snap = Ledger().Read();
        Assert.Equal(2, snap.Deliveries.Count);
        Assert.Equal(a, snap.Deliveries[0].Id); // porzucenie przenosi wiersz na koniec, kolejność zachowana
        Assert.Equal(b, snap.Deliveries[1].Id);
        Assert.All(snap.Deliveries, d => Assert.True(d.IsAbandoned));
        Assert.Equal(opening, snap.Balance);

        Assert.Equal(Payment.UnknownDelivery, Ledger().ConfirmUnload(a, 5m));
        Assert.Equal(Payment.UnknownDelivery, Ledger().ConfirmUnload(b, 5m));
        var c = Ledger().Accept("kolejny", 0m);
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(c, 7m));
        snap = Ledger().Read();
        Assert.Equal(opening + 7m, snap.Balance);
        Assert.Equal(3, snap.Deliveries.Count);
        Assert.Equal(DeliveryReceipt.Status.Paid, DeliveryReceipt.Find(snap, c).State);
        Assert.Equal(DeliveryReceipt.Status.Abandoned, DeliveryReceipt.Find(snap, a).State);
    }

    // ---------- porzucenie po rozładunku ----------

    [Fact]
    public void AbandonAfterUnloadReturnsAlreadyPaidAndKeepsV2Untouched()
    {
        const decimal opening = 30m;
        var id = Ledger().Accept("job", opening);
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(id, 100m));
        var afterPay = File.ReadAllBytes(LedgerPath());
        Assert.Equal(2, VersionOf(LedgerPath())); // sama wypłata nie przełącza na v3

        Assert.Equal(Payment.AlreadyPaid, Ledger().Abandon(id));
        Assert.Equal(afterPay, File.ReadAllBytes(LedgerPath())); // brak zapisu przy odmowie

        var snap = Ledger().Read();
        var receipt = DeliveryReceipt.Find(snap, id);
        Assert.Equal(DeliveryReceipt.Status.Paid, receipt.State);
        Assert.Equal(100m, receipt.Payment);
        Assert.False(Assert.Single(snap.Deliveries).IsAbandoned);
        Assert.Equal(opening + 100m, snap.Balance);
    }

    [Fact]
    public void ZeroPaymentUnloadCountsAsSettledAndBlocksAbandon()
    {
        var id = Ledger().Accept("job", 11m);
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(id, 0m)); // zero też rozlicza (Payment.HasValue)
        Assert.Equal(Payment.AlreadyPaid, Ledger().Abandon(id));
        var snap = Ledger().Read();
        Assert.Equal(0m, DeliveryReceipt.Find(snap, id).Payment);
        Assert.Equal(11m, snap.Balance);
    }

    [Fact]
    public void RecoveryRestoresUnloadedStageAfterAbandonAttempt()
    {
        var sub = Sub("rec-unload");
        var id = Ledger(sub).Accept("job", 0m);
        var flow = new DeliveryFlow(id, "job");
        Assert.True(flow.TryApply(id, 0, DeliveryFlow.Event.Coupled));
        Assert.Equal(Gate.Allowed, Recovery(sub).AutoSave(Point(id), flow, Terms("job")));

        Assert.Equal(Payment.Paid, Ledger(sub).ConfirmUnload(id, 80m));
        Assert.Equal(Payment.AlreadyPaid, Ledger(sub).Abandon(id)); // porzucenie po rozładunku = odmowa

        Assert.Equal(Gate.Allowed, Recovery(sub).Restore(out _, out var restored));
        Assert.Equal(DeliveryFlow.Stage.Unloaded, restored.Current);
        Assert.Equal(Gate.Allowed, Recovery(sub).Inspect(profile, out _, out var inspected, out _));
        Assert.Equal(DeliveryFlow.Stage.Unloaded, inspected.Current);
        Assert.Equal(80m, Ledger(sub).Read().Balance);
    }

    // ---------- wypłata po porzuceniu ----------

    [Fact]
    public void PayoutAfterAbandonIsUnknownDeliveryAndBalanceUntouched()
    {
        const decimal opening = 50m;
        var id = Ledger().Accept("job", opening);
        Assert.Equal(Payment.Abandoned, Ledger().Abandon(id));

        Assert.Equal(Payment.UnknownDelivery, Ledger().ConfirmUnload(id, 999m));
        Assert.Equal(Payment.UnknownDelivery, Ledger().ConfirmUnload(id, 0m)); // zero też odrzucone
        var snap = Ledger().Read();
        Assert.Equal(opening, snap.Balance); // saldo bez zmian
        Assert.Equal(3, VersionOf(LedgerPath()));
        Assert.True(Assert.Single(snap.Deliveries).IsAbandoned);

        var next = Ledger().Accept("nastepny", 0m); // po porzuceniu można przyjąć i rozliczyć kolejny kurs
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(next, 10m));
        snap = Ledger().Read();
        Assert.Equal(opening + 10m, snap.Balance);
        Assert.Equal(DeliveryReceipt.Status.Abandoned, DeliveryReceipt.Find(snap, id).State);
        Assert.Equal(DeliveryReceipt.Status.Paid, DeliveryReceipt.Find(snap, next).State);
    }

    [Fact]
    public void RecoveryRestoresAbandonedAfterFailedPayout()
    {
        var sub = Sub("rec-abandon");
        var id = Ledger(sub).Accept("job", 0m);
        var flow = new DeliveryFlow(id, "job");
        Assert.True(flow.TryApply(id, 0, DeliveryFlow.Event.Coupled));
        Assert.Equal(Gate.Allowed, Recovery(sub).AutoSave(Point(id), flow, Terms("job")));

        Assert.Equal(Payment.Abandoned, Ledger(sub).Abandon(id));
        var promoted = new DeliveryFlow(id, "job");
        Assert.True(promoted.TryApply(id, 0, DeliveryFlow.Event.Abandoned));
        Assert.Equal(Gate.Allowed, Recovery(sub).AutoSave(Point(id), promoted, Terms("job")));

        Assert.Equal(Payment.UnknownDelivery, Ledger(sub).ConfirmUnload(id, 999m)); // wypłata po porzuceniu

        Assert.Equal(Gate.Allowed, Recovery(sub).Restore(out _, out var restored));
        Assert.Equal(DeliveryFlow.Stage.Abandoned, restored.Current);
        Assert.Equal(Gate.Allowed, Recovery(sub).Inspect(profile, out _, out var inspected, out _));
        Assert.Equal(DeliveryFlow.Stage.Abandoned, inspected.Current);
    }

    // ---------- znaleziska (REPRO, aktualne zachowanie) ----------

    // BUG PK-2 (REPRO, niski): ConfirmUnload nie waliduje kwoty — ujemna „wypłata” obniża saldo
    // i zostaje zapisana jako Payment. Poprawne zachowanie: odrzucenie kwoty < 0 (zero jest
    // dozwolone — oznacza rozliczenie bez zapłaty).
    [Fact]
    public void NegativePaymentIsAccepted_REPRO()
    {
        var id = Ledger().Accept("job", 100m);
        Assert.Equal(Payment.Paid, Ledger().ConfirmUnload(id, -5m)); // AKTUALNE (błąd): przyjęte
        var snap = Ledger().Read();
        Assert.Equal(-5m, DeliveryReceipt.Find(snap, id).Payment);
        Assert.Equal(95m, snap.Balance);
    }

    [Fact]
    public void AbandonAndPayoutOnMissingFileThrowFileNotFound()
    {
        // Udokumentowane zachowanie: bez pliku ledger rzuca FileNotFoundException (a nie UnknownDelivery).
        // W grze nieosiągalne — Store.Accept/TryDispatch tworzą plik przed porzuceniem;
        // CompanyProfile.ReadDeliveries mapuje FileNotFoundException na pustą migawkę.
        Assert.Throws<FileNotFoundException>(() => Ledger().Abandon(Guid.NewGuid()));
        Assert.Throws<FileNotFoundException>(() => Ledger().ConfirmUnload(Guid.NewGuid(), 1m));
        Assert.Throws<FileNotFoundException>(() => Ledger().Read());
    }
}
