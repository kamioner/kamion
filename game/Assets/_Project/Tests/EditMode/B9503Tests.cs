using System;
using Game.Gameplay;
using NUnit.Framework;
using Trays = Game.Gameplay.PotteryRunTrays;
using Row = Game.Gameplay.PotteryRunTrays.Row;

namespace Game.Tests.EditMode
{
    // B-9503: fikcyjne dane zlecenia wypalarni; sztuki i pojemność tacy to
    // całkowite wartości WORKING_VALUE. Kolejność wierszy to kolejność zdarzeń.
    public sealed class B9503Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const long Capacity = 10;

        // Celowo nieposortowane ordinalnie: pierwsze wystąpienie pary wyznacza kolejność grup.
        private static readonly Row[] TypicalRows =
        {
            new Row("r1", "W2", "b", 7),
            new Row("r2", "W1", "a", 25),
            new Row("r3", "W2", "b", 8),  // ta sama para co r1: sumowane do 15
            new Row("r4", "W1", "c", 4)
        };

        [Test]
        public void TypicalRunSumsRowsPerPairAndCountsTraysWithFreeSlotsOnLast()
        {
            var (fit, status, output) = Trays.Pack(Pallets, Capacity, TypicalRows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Trays.Outcome.Packed, status);
            Assert.IsNotNull(output);

            // (W2,b)=15 -> 1 pełna + niepełna(5); (W1,a)=25 -> 2 pełne + niepełna(5); (W1,c)=4 -> niepełna(4)
            Assert.AreEqual(6L, output.TraysNeeded);
            Assert.AreEqual(3, output.Groups.Count);
            Assert.AreEqual(6L, output.FreeSlotsOnLastTray); // ostatnia grupa (W1,c)=4, wolne 10-4

            Assert.AreEqual("W2", output.Groups[0].WorkshopId);
            Assert.AreEqual("b", output.Groups[0].SeriesId);
            Assert.AreEqual(15L, output.Groups[0].Pieces);
            Assert.AreEqual(1L, output.Groups[0].FullTrays);
            Assert.AreEqual(5L, output.Groups[0].PartialPieces);
            Assert.AreEqual(5L, output.Groups[0].FreeOnLastTray);

            Assert.AreEqual(("W1", "a"), (output.Groups[1].WorkshopId, output.Groups[1].SeriesId));
            Assert.AreEqual(25L, output.Groups[1].Pieces);
            Assert.AreEqual(2L, output.Groups[1].FullTrays);
            Assert.AreEqual(5L, output.Groups[1].PartialPieces);

            Assert.AreEqual(("W1", "c"), (output.Groups[2].WorkshopId, output.Groups[2].SeriesId));
            Assert.AreEqual(4L, output.Groups[2].Pieces);
            Assert.AreEqual(0L, output.Groups[2].FullTrays);
            Assert.AreEqual(4L, output.Groups[2].PartialPieces);
            Assert.AreEqual(6L, output.Groups[2].FreeOnLastTray);
        }

        [Test]
        public void ExactMultipleOfCapacityLeavesNoPartialTrayAndSameWorkshopPartialsNeverShare()
        {
            // Granica: n = 2 * capacity dokładnie -> 2 tace, ostatnia pełna (wolne 0).
            var exact = Trays.Pack(Pallets, Capacity, new[] { new Row("r", "W1", "a", 20) });
            Assert.AreEqual(Trays.Outcome.Packed, exact.Status);
            Assert.AreEqual(2L, exact.Output.TraysNeeded);
            Assert.AreEqual(0L, exact.Output.FreeSlotsOnLastTray);
            Assert.AreEqual(0L, exact.Output.Groups[0].PartialPieces);

            // n = capacity - 1 -> jedna niepełna taca, wolne 1.
            var almost = Trays.Pack(Pallets, Capacity, new[] { new Row("r", "W1", "a", 9) });
            Assert.AreEqual(1L, almost.Output.TraysNeeded);
            Assert.AreEqual(1L, almost.Output.FreeSlotsOnLastTray);

            // Dwie niepełne serie jednej pracowni nie dzielą tacy: 5 + 5 przy pojemności 10
            // daje 2 osobne tace (po jednej serii), nie jedną współdzieloną.
            var split = Trays.Pack(Pallets, Capacity, new[]
            {
                new Row("r1", "W1", "a", 5),
                new Row("r2", "W1", "b", 5)
            });
            Assert.AreEqual(2L, split.Output.TraysNeeded);
            Assert.AreEqual(2, split.Output.Groups.Count);
            Assert.AreEqual(("a", 5L, 5L), (split.Output.Groups[0].SeriesId, split.Output.Groups[0].PartialPieces, split.Output.Groups[0].FreeOnLastTray));
            Assert.AreEqual(("b", 5L, 5L), (split.Output.Groups[1].SeriesId, split.Output.Groups[1].PartialPieces, split.Output.Groups[1].FreeOnLastTray));
            Assert.AreEqual(5L, split.Output.FreeSlotsOnLastTray);
        }

        [Test]
        public void CargoFitVerdictsPrecedeValidation()
        {
            var unknownNull = Trays.Pack(null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Trays.Outcome.CargoBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownBits = Trays.Pack((CargoFit.Feature)8, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(Trays.Outcome.CargoBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var incompatible = Trays.Pack(CargoFit.Feature.None, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Trays.Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            // Dodatkowe zadeklarowane bity ponad Pallets są dopuszczalne.
            var extra = Trays.Pack(Pallets | CargoFit.Feature.Refrigeration, Capacity,
                new[] { new Row("r", "W1", "a", 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Fit);
            Assert.AreEqual(Trays.Outcome.Packed, extra.Status);
            Assert.AreEqual(1L, extra.Output.TraysNeeded);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromCargoBlock()
        {
            var rows = new[] { new Row("r", "W1", "a", 1) };
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, 0, rows).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, -5, rows).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity, null).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity, Array.Empty<Row>()).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row(" ", "W1", "a", 1) }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row(" r", "W1", "a", 1) }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { rows[0], rows[0] }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row("r", "", "a", 1) }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row("r", "W1", " ", 1) }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row("r", "W1", "a", 0) }).Status);
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity,
                new[] { new Row("r", "W1", "a", -3) }).Status);
            // Przepełnienie sumy tej samej pary.
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, Capacity, new[]
            {
                new Row("r1", "W1", "a", long.MaxValue),
                new Row("r2", "W1", "a", 1)
            }).Status);
            // Przepełnienie liczby potrzebnych tac (dwie pary po long.MaxValue sztuk, pojemność 1).
            Assert.AreEqual(Trays.Outcome.InvalidData, Trays.Pack(Pallets, 1, new[]
            {
                new Row("r1", "W1", "a", long.MaxValue),
                new Row("r2", "W2", "b", long.MaxValue)
            }).Status);

            foreach (var result in new[]
            {
                Trays.Pack(Pallets, 0, rows),
                Trays.Pack(Pallets, Capacity, null),
                Trays.Pack(Pallets, Capacity, new[] { new Row("r", "W1", "a", 0) })
            })
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.IsNull(result.Output);
            }
        }

        [Test]
        public void RepeatCallsAreDeterministic()
        {
            var first = Trays.Pack(Pallets, Capacity, TypicalRows);
            var second = Trays.Pack(Pallets, Capacity, TypicalRows);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TraysNeeded, second.Output.TraysNeeded);
            Assert.AreEqual(first.Output.FreeSlotsOnLastTray, second.Output.FreeSlotsOnLastTray);
            Assert.AreEqual(first.Output.Groups.Count, second.Output.Groups.Count);
            for (int i = 0; i < first.Output.Groups.Count; i++)
            {
                Assert.AreEqual(first.Output.Groups[i].WorkshopId, second.Output.Groups[i].WorkshopId);
                Assert.AreEqual(first.Output.Groups[i].SeriesId, second.Output.Groups[i].SeriesId);
                Assert.AreEqual(first.Output.Groups[i].Pieces, second.Output.Groups[i].Pieces);
                Assert.AreEqual(first.Output.Groups[i].FullTrays, second.Output.Groups[i].FullTrays);
                Assert.AreEqual(first.Output.Groups[i].PartialPieces, second.Output.Groups[i].PartialPieces);
                Assert.AreEqual(first.Output.Groups[i].FreeOnLastTray, second.Output.Groups[i].FreeOnLastTray);
            }
        }

        [Test]
        public void InputsAreNotMutated()
        {
            var rows = (Row[])TypicalRows.Clone();
            var before = (Row[])rows.Clone();
            var result = Trays.Pack(Pallets, Capacity, rows);
            Assert.AreEqual(Trays.Outcome.Packed, result.Status);
            Assert.AreEqual(before.Length, rows.Length);
            for (int i = 0; i < before.Length; i++)
                Assert.AreEqual(before[i], rows[i]);
            Assert.AreEqual(TypicalRows[0].Id, rows[0].Id); // ten sam obiekt, bez zmian
        }
    }
}
