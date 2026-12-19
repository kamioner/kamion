using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Labels = Game.Gameplay.EventHireLabels;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjne ID palet i miejscowości scenariusza.
    public class B9104Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Labels.Pallet Pallet(string id, string locality) => new Labels.Pallet(id, locality);
        static Labels.Scan Scan(string id, string locality) => new Labels.Scan(id, locality);

        [Test]
        public void TypicalReportListsMissingForeignAndWrongLocality()
        {
            var manifest = new[]
            {
                Pallet("P-03", "Knyszyn"),
                Pallet("P-01", "Wasilkow"),
                Pallet("P-02", "Lapy"),
                Pallet("P-04", "Bielsk")
            };
            var scans = new[]
            {
                Scan("P-02", "Lapy"),        // zgodny
                Scan("P-09", "Hajnowka"),    // obce ID
                Scan("P-01", "Bielsk"),      // znane ID, zła miejscowość
                Scan("P-08", "Knyszyn")      // obce ID
            };

            var (fit, report) = Labels.Compare(Pallets, manifest, scans);

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Labels.Status.Complete, report.State);
            Assert.AreEqual(Labels.ErrorReason.None, report.Error);
            // Brakujące: P-03 i P-04 bez skanu, porządek ordinal po ID.
            Assert.AreEqual(new[] { "P-03", "P-04" }, report.MissingIds);
            // Obce: kolejność pierwszego zdarzenia skanu.
            Assert.AreEqual(new[] { "P-09", "P-08" }, report.ForeignIds);
            // Zła miejscowość: P-01 (manifest Wasilkow, skan Bielsk).
            Assert.AreEqual(1, report.WrongLocality.Count);
            Assert.AreEqual("P-01", report.WrongLocality[0].Id);
            Assert.AreEqual("Wasilkow", report.WrongLocality[0].ManifestLocality);
            Assert.AreEqual("Bielsk", report.WrongLocality[0].ScannedLocality);
            Assert.AreEqual(0, report.Conflicts.Count);
        }

        [Test]
        public void RepeatedIdenticalScanIsSkippedAndConflictingScanIsReported()
        {
            var manifest = new[] { Pallet("P-1", "Lapy"), Pallet("P-2", "Knyszyn") };
            var identical = new[]
            {
                Scan("P-1", "Lapy"), Scan("P-1", "Lapy"), Scan("P-2", "Knyszyn")
            };
            var ok = Labels.Compare(Pallets, manifest, identical).Report;
            Assert.AreEqual(Labels.Status.Complete, ok.State);
            Assert.AreEqual(0, ok.MissingIds.Count);
            Assert.AreEqual(0, ok.ForeignIds.Count);
            Assert.AreEqual(0, ok.WrongLocality.Count);
            Assert.AreEqual(0, ok.Conflicts.Count);

            // Granica: sprzeczny skan tego samego ID (inna miejscowość) = błąd.
            var conflicting = new[]
            {
                Scan("P-1", "Lapy"), Scan("P-2", "Knyszyn"), Scan("P-1", "Bielsk")
            };
            var bad = Labels.Compare(Pallets, manifest, conflicting).Report;
            Assert.AreEqual(Labels.Status.NoSolution, bad.State);
            Assert.AreEqual(Labels.ErrorReason.ConflictingScan, bad.Error);
            Assert.AreEqual(1, bad.Conflicts.Count);
            Assert.AreEqual("P-1", bad.Conflicts[0].Id);
            Assert.AreEqual("Lapy", bad.Conflicts[0].FirstLocality);
            Assert.AreEqual("Bielsk", bad.Conflicts[0].ConflictingLocality);
            // Sprzeczne ID nie trafia do WrongLocality.
            Assert.AreEqual(0, bad.WrongLocality.Count);
        }

        [Test]
        public void AllThreeCargoFitVerdictsReturnVerdictWithoutResult()
        {
            var manifest = new[] { Pallet("P-1", "Lapy") };
            var scans = new[] { Scan("P-1", "Lapy") };

            var unknownNull = Labels.Compare(null, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Report);

            var unknownBit = Labels.Compare((CargoFit.Feature)8, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.IsNull(unknownBit.Report);

            var incompatible = Labels.Compare(CargoFit.Feature.None, manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Report);

            // Werdykt liczony przed walidacją danych.
            var unknownFirst = Labels.Compare(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFirst.Fit);
            Assert.IsNull(unknownFirst.Report);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromNoSolution()
        {
            var manifest = new[] { Pallet("P-1", "Lapy") };
            var scans = new[] { Scan("P-1", "Lapy") };

            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, null, scans).Report.State);
            Assert.AreEqual(Labels.ErrorReason.NullManifest,
                Labels.Compare(Pallets, null, scans).Report.Error);
            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, manifest, null).Report.State);
            Assert.AreEqual(Labels.ErrorReason.NullScans,
                Labels.Compare(Pallets, manifest, null).Report.Error);
            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, new[] { Pallet(" ", "Lapy") }, scans).Report.State);
            Assert.AreEqual(Labels.ErrorReason.BlankId,
                Labels.Compare(Pallets, new[] { Pallet(" ", "Lapy") }, scans).Report.Error);
            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, new[] { Pallet("P-1", " Lapy ") }, scans).Report.State);
            Assert.AreEqual(Labels.ErrorReason.BlankLocality,
                Labels.Compare(Pallets, new[] { Pallet("P-1", " Lapy ") }, scans).Report.Error);
            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, new[] { Pallet("P-1", "Lapy"), Pallet("P-1", "Bielsk") }, scans).Report.State);
            Assert.AreEqual(Labels.ErrorReason.DuplicateManifestId,
                Labels.Compare(Pallets, new[] { Pallet("P-1", "Lapy"), Pallet("P-1", "Bielsk") }, scans).Report.Error);
            Assert.AreEqual(Labels.Status.InvalidData,
                Labels.Compare(Pallets, manifest, new[] { Scan("P-2", "") }).Report.State);
            Assert.AreEqual(Labels.ErrorReason.BlankLocality,
                Labels.Compare(Pallets, manifest, new[] { Scan("P-2", "") }).Report.Error);

            // Błąd danych ma wyzerowane listy; NoSolution to sprzeczne skany.
            var invalid = Labels.Compare(Pallets, null, scans).Report;
            Assert.AreEqual(0, invalid.MissingIds.Count);
            Assert.AreEqual(0, invalid.ForeignIds.Count);
            Assert.AreEqual(0, invalid.WrongLocality.Count);
            Assert.AreEqual(0, invalid.Conflicts.Count);
        }

        [Test]
        public void RepeatIsDeterministicAndInputIsNotMutated()
        {
            var manifest = new[]
            {
                Pallet("P-2", "Knyszyn"), Pallet("P-1", "Lapy"), Pallet("P-3", "Bielsk")
            };
            var scans = new[]
            {
                Scan("P-9", "Hajnowka"), Scan("P-1", "Bielsk"), Scan("P-1", "Bielsk"), Scan("P-2", "Knyszyn")
            };
            var manifestSnapshot = (Labels.Pallet[])manifest.Clone();
            var scansSnapshot = (Labels.Scan[])scans.Clone();

            var first = Labels.Compare(Pallets, manifest, scans).Report;
            var second = Labels.Compare(Pallets, manifest, scans).Report;

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.Error, second.Error);
            Assert.AreEqual(first.MissingIds, second.MissingIds);
            Assert.AreEqual(first.ForeignIds, second.ForeignIds);
            Assert.AreEqual(first.WrongLocality.Count, second.WrongLocality.Count);
            Assert.AreEqual(first.Conflicts.Count, second.Conflicts.Count);
            // Konkretne wartości: brakujące P-3 (ordinal), obce P-9, zła miejscowość P-1.
            Assert.AreEqual(Labels.Status.Complete, first.State);
            Assert.AreEqual(new[] { "P-3" }, first.MissingIds);
            Assert.AreEqual(new[] { "P-9" }, first.ForeignIds);
            Assert.AreEqual(1, first.WrongLocality.Count);
            Assert.AreEqual("P-1", first.WrongLocality[0].Id);
            Assert.AreEqual("Lapy", first.WrongLocality[0].ManifestLocality);
            Assert.AreEqual("Bielsk", first.WrongLocality[0].ScannedLocality);

            Assert.AreEqual(manifestSnapshot, manifest);
            Assert.AreEqual(scansSnapshot, scans);
        }

        [Test]
        public void ScanEventOrderIsKeptAndMissingIdsAreOrdinal()
        {
            var manifest = new[]
            {
                Pallet("P-B", "Lapy"), Pallet("P-A", "Knyszyn"), Pallet("P-C", "Bielsk")
            };
            var scans = new[]
            {
                Scan("P-Z", "Lapy"),          // obce, pierwsze zdarzenie
                Scan("P-B", "Knyszyn"),       // znane, zła miejscowość
                Scan("P-Y", "Lapy"),          // obce, kolejne zdarzenie
                Scan("P-A", "Knyszyn")        // zgodny
            };
            var report = Labels.Compare(Pallets, manifest, scans).Report;

            Assert.AreEqual(Labels.Status.Complete, report.State);
            // Obce i złe miejscowości w kolejności zdarzeń, nie ordinal.
            Assert.AreEqual(new[] { "P-Z", "P-Y" }, report.ForeignIds);
            Assert.AreEqual(1, report.WrongLocality.Count);
            Assert.AreEqual("P-B", report.WrongLocality[0].Id);
            // Brakujące (P-C) bez zdarzenia — ordinal po ID.
            Assert.AreEqual(new[] { "P-C" }, report.MissingIds);

            // Pusty manifest i puste skany to poprawny, pusty raport.
            var empty = Labels.Compare(Pallets, new Labels.Pallet[0], new Labels.Scan[0]).Report;
            Assert.AreEqual(Labels.Status.Complete, empty.State);
            Assert.AreEqual(0, empty.MissingIds.Count);
            Assert.AreEqual(0, empty.ForeignIds.Count);
            Assert.AreEqual(0, empty.WrongLocality.Count);
        }
    }
}
