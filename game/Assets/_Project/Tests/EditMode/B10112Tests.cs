using Game.Gameplay;
using NUnit.Framework;
using BallStock = Game.Gameplay.HandballSpareBalls.BallStock;
using Leg = Game.Gameplay.HandballSpareBalls.Leg;
using Status = Game.Gameplay.HandballSpareBalls.Status;
using VariantStatus = Game.Gameplay.HandballSpareBalls.VariantStatus;
using Warehouse = Game.Gameplay.HandballSpareBalls.Warehouse;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament scenario data (WORKING_VALUE).
    // Distances in mm, times in continuous simulation minutes, half-open windows [Open, Close).
    public sealed class B10112Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const long Size3Mm = 580L; // WORKING_VALUE

        private static Warehouse[] TypicalWarehouses() => new[]
        {
            new Warehouse
            {
                Id = "WH-late",
                OpenMinute = 540L,
                CloseMinute = 960L,
                IssueMinutes = 10L,
                ToWarehouse = new Leg(14_000_000L, 15L),
                FromWarehouse = new Leg(14_000_000L, 15L),
                Stock = new[]
                {
                    new BallStock("LOT-1", Size3Mm, 8L, true)
                }
            },
            new Warehouse
            {
                Id = "WH-damaged",
                OpenMinute = 480L,
                CloseMinute = 960L,
                IssueMinutes = 5L,
                ToWarehouse = new Leg(12_000_000L, 10L),
                FromWarehouse = new Leg(13_000_000L, 10L),
                Stock = new[]
                {
                    new BallStock("LOT-1", Size3Mm, 4L, true),
                    new BallStock("LOT-2", Size3Mm, 5L, false),
                    new BallStock("LOT-3", 540L, 8L, true)
                }
            },
            new Warehouse
            {
                Id = "WH-far",
                OpenMinute = 480L,
                CloseMinute = 960L,
                IssueMinutes = 10L,
                ToWarehouse = new Leg(20_000_000L, 12L),
                FromWarehouse = new Leg(21_000_000L, 12L),
                Stock = new[]
                {
                    new BallStock("LOT-1", Size3Mm, 3L, true),
                    new BallStock("LOT-2", Size3Mm, 3L, true)
                }
            },
            new Warehouse
            {
                Id = "WH-closed",
                OpenMinute = 480L,
                CloseMinute = 505L,
                IssueMinutes = 15L,
                ToWarehouse = new Leg(15_000_000L, 15L),
                FromWarehouse = new Leg(15_000_000L, 15L),
                Stock = new[]
                {
                    new BallStock("LOT-1", Size3Mm, 10L, true)
                }
            },
            new Warehouse
            {
                Id = "WH-best",
                OpenMinute = 500L,
                CloseMinute = 960L,
                IssueMinutes = 10L,
                ToWarehouse = new Leg(16_000_000L, 14L),
                FromWarehouse = new Leg(18_000_000L, 20L),
                Stock = new[]
                {
                    new BallStock("LOT-1", Size3Mm, 6L, true),
                    new BallStock("LOT-2", Size3Mm, 2L, false)
                }
            }
        };

        [Test]
        public void TypicalScenarioSelectsShortestOnTimeDetourIgnoringInsufficientAndLate()
        {
            var result = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 6L, 480L, 560L, TypicalWarehouses());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Selected, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.IsTrue(result.HasSelection);
            Assert.IsTrue(result.Selection.HasValue);

            var sel = result.Selection.Value;
            Assert.AreEqual("WH-best", sel.WarehouseId);
            Assert.AreEqual(VariantStatus.Selected, sel.Status);
            Assert.AreEqual(6L, sel.ServiceableStock);
            Assert.AreEqual(2L, sel.DamagedStock);
            Assert.AreEqual(34_000_000L, sel.TotalDistanceMm);
            Assert.AreEqual(494L, sel.ArrivalMinute);
            Assert.AreEqual(6L, sel.WaitMinutes);
            Assert.AreEqual(500L, sel.IssueStartMinute);
            Assert.AreEqual(510L, sel.DepartureMinute);
            Assert.AreEqual(530L, sel.ReturnMinute);

            Assert.AreEqual(5, result.Evaluations.Count);
            Assert.AreEqual("WH-best", result.Evaluations[0].WarehouseId);
            Assert.AreEqual(VariantStatus.Selected, result.Evaluations[0].Status);
            Assert.AreEqual("WH-closed", result.Evaluations[1].WarehouseId);
            Assert.AreEqual(VariantStatus.WindowClosed, result.Evaluations[1].Status);
            Assert.AreEqual(510L, result.Evaluations[1].DepartureMinute);
            Assert.AreEqual("WH-damaged", result.Evaluations[2].WarehouseId);
            Assert.AreEqual(VariantStatus.InsufficientStock, result.Evaluations[2].Status);
            Assert.AreEqual(4L, result.Evaluations[2].ServiceableStock);
            Assert.AreEqual(5L, result.Evaluations[2].DamagedStock);
            Assert.AreEqual("WH-far", result.Evaluations[3].WarehouseId);
            Assert.AreEqual(VariantStatus.Eligible, result.Evaluations[3].Status);
            Assert.AreEqual(41_000_000L, result.Evaluations[3].TotalDistanceMm);
            Assert.AreEqual(514L, result.Evaluations[3].ReturnMinute);
            Assert.AreEqual("WH-late", result.Evaluations[4].WarehouseId);
            Assert.AreEqual(VariantStatus.Late, result.Evaluations[4].Status);
            Assert.AreEqual(45L, result.Evaluations[4].WaitMinutes);
            Assert.AreEqual(565L, result.Evaluations[4].ReturnMinute);
        }

        [Test]
        public void BoundaryWarehouseOpensTooLateForTimelyReturn()
        {
            var lateByOneMinute = new[]
            {
                new Warehouse
                {
                    Id = "WH-open-late",
                    OpenMinute = 531L,
                    CloseMinute = 960L,
                    IssueMinutes = 10L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 20L),
                    Stock = new[] { new BallStock("LOT-A", Size3Mm, 8L, true) }
                }
            };

            var lateResult = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 6L, 480L, 560L, lateByOneMinute);

            Assert.AreEqual(Status.Late, lateResult.State);
            Assert.IsTrue(lateResult.HasResult);
            Assert.IsFalse(lateResult.HasSelection);
            Assert.IsFalse(lateResult.Selection.HasValue);
            Assert.AreEqual(1, lateResult.Evaluations.Count);
            Assert.AreEqual(VariantStatus.Late, lateResult.Evaluations[0].Status);
            Assert.AreEqual(495L, lateResult.Evaluations[0].ArrivalMinute);
            Assert.AreEqual(36L, lateResult.Evaluations[0].WaitMinutes);
            Assert.AreEqual(531L, lateResult.Evaluations[0].IssueStartMinute);
            Assert.AreEqual(541L, lateResult.Evaluations[0].DepartureMinute);
            Assert.AreEqual(561L, lateResult.Evaluations[0].ReturnMinute);

            var exactOnTime = new[]
            {
                new Warehouse
                {
                    Id = "WH-open-exact",
                    OpenMinute = 530L,
                    CloseMinute = 960L,
                    IssueMinutes = 10L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 20L),
                    Stock = new[] { new BallStock("LOT-A", Size3Mm, 8L, true) }
                }
            };

            var okResult = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 6L, 480L, 560L, exactOnTime);

            Assert.AreEqual(Status.Selected, okResult.State);
            Assert.IsTrue(okResult.HasSelection);
            Assert.AreEqual(560L, okResult.Selection.Value.ReturnMinute);
            Assert.AreEqual(35L, okResult.Selection.Value.WaitMinutes);
            Assert.AreEqual(VariantStatus.Selected, okResult.Evaluations[0].Status);
        }

        [Test]
        public void DistinguishesNoStockFromWindowClosedAndExactCloseBoundary()
        {
            var empty = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 6L, 480L, 600L, new Warehouse[0]);
            Assert.AreEqual(Status.NoStock, empty.State);
            Assert.IsTrue(empty.HasResult);
            Assert.IsFalse(empty.HasSelection);
            Assert.AreEqual(0, empty.Evaluations.Count);

            var wrongOrDamaged = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 6L, 480L, 600L,
                new[]
                {
                    new Warehouse
                    {
                        Id = "WH-wrong",
                        OpenMinute = 480L,
                        CloseMinute = 900L,
                        IssueMinutes = 5L,
                        ToWarehouse = new Leg(5_000_000L, 5L),
                        FromWarehouse = new Leg(5_000_000L, 5L),
                        Stock = new[]
                        {
                            new BallStock("L1", 540L, 20L, true),
                            new BallStock("L2", Size3Mm, 5L, true),
                            new BallStock("L3", Size3Mm, 4L, false)
                        }
                    }
                });
            Assert.AreEqual(Status.NoStock, wrongOrDamaged.State);
            Assert.AreEqual(VariantStatus.InsufficientStock, wrongOrDamaged.Evaluations[0].Status);
            Assert.AreEqual(5L, wrongOrDamaged.Evaluations[0].ServiceableStock);
            Assert.AreEqual(4L, wrongOrDamaged.Evaluations[0].DamagedStock);

            var issueEndsAtClose = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 4L, 480L, 540L,
                new[]
                {
                    new Warehouse
                    {
                        Id = "WH-edge-ok",
                        OpenMinute = 480L,
                        CloseMinute = 505L,
                        IssueMinutes = 10L,
                        ToWarehouse = new Leg(8_000_000L, 15L),
                        FromWarehouse = new Leg(8_000_000L, 35L),
                        Stock = new[] { new BallStock("L1", Size3Mm, 4L, true) }
                    }
                });
            Assert.AreEqual(Status.Selected, issueEndsAtClose.State);
            Assert.AreEqual(505L, issueEndsAtClose.Selection.Value.DepartureMinute);
            Assert.AreEqual(540L, issueEndsAtClose.Selection.Value.ReturnMinute);

            var arriveAtCloseZeroIssue = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 4L, 480L, 600L,
                new[]
                {
                    new Warehouse
                    {
                        Id = "WH-at-close",
                        OpenMinute = 480L,
                        CloseMinute = 500L,
                        IssueMinutes = 0L,
                        ToWarehouse = new Leg(8_000_000L, 20L),
                        FromWarehouse = new Leg(8_000_000L, 20L),
                        Stock = new[] { new BallStock("L1", Size3Mm, 4L, true) }
                    }
                });
            Assert.AreEqual(Status.Late, arriveAtCloseZeroIssue.State);
            Assert.AreEqual(VariantStatus.WindowClosed, arriveAtCloseZeroIssue.Evaluations[0].Status);
        }

        [Test]
        public void BreaksTiesByDistanceThenReturnThenOrdinalId()
        {
            var returnTieBreak = new[]
            {
                new Warehouse
                {
                    Id = "WH-a",
                    OpenMinute = 480L,
                    CloseMinute = 900L,
                    IssueMinutes = 10L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 15L),
                    Stock = new[] { new BallStock("L1", Size3Mm, 5L, true) }
                },
                new Warehouse
                {
                    Id = "WH-z",
                    OpenMinute = 480L,
                    CloseMinute = 900L,
                    IssueMinutes = 5L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 15L),
                    Stock = new[] { new BallStock("L1", Size3Mm, 5L, true) }
                }
            };

            var byReturn = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 5L, 480L, 600L, returnTieBreak);
            Assert.AreEqual(Status.Selected, byReturn.State);
            Assert.AreEqual("WH-z", byReturn.Selection.Value.WarehouseId);
            Assert.AreEqual(515L, byReturn.Selection.Value.ReturnMinute);

            var ordinalTieBreak = new[]
            {
                new Warehouse
                {
                    Id = "WH-a",
                    OpenMinute = 480L,
                    CloseMinute = 900L,
                    IssueMinutes = 10L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 15L),
                    Stock = new[] { new BallStock("L1", Size3Mm, 5L, true) }
                },
                new Warehouse
                {
                    Id = "WH-B",
                    OpenMinute = 480L,
                    CloseMinute = 900L,
                    IssueMinutes = 10L,
                    ToWarehouse = new Leg(10_000_000L, 15L),
                    FromWarehouse = new Leg(10_000_000L, 15L),
                    Stock = new[] { new BallStock("L1", Size3Mm, 5L, true) }
                }
            };

            var byOrdinal = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 5L, 480L, 600L, ordinalTieBreak);
            Assert.AreEqual(Status.Selected, byOrdinal.State);
            Assert.AreEqual("WH-B", byOrdinal.Selection.Value.WarehouseId);
            Assert.AreEqual(VariantStatus.Selected, byOrdinal.Evaluations[0].Status);
            Assert.AreEqual("WH-B", byOrdinal.Evaluations[0].WarehouseId);
            Assert.AreEqual(VariantStatus.Eligible, byOrdinal.Evaluations[1].Status);
            Assert.AreEqual("WH-a", byOrdinal.Evaluations[1].WarehouseId);
        }

        [Test]
        public void CargoFitVerdictsReturnWithoutResult()
        {
            var warehouses = TypicalWarehouses();

            var unknownNull = HandballSpareBalls.Plan(
                null, Size3Mm, 6L, 480L, 560L, warehouses);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.IsFalse(unknownNull.HasSelection);
            Assert.IsFalse(unknownNull.Selection.HasValue);
            Assert.AreEqual(0, unknownNull.Evaluations.Count);

            var unknownBits = HandballSpareBalls.Plan(
                (CargoFit.Feature)8, Size3Mm, 6L, 480L, 560L, warehouses);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatibleNone = HandballSpareBalls.Plan(
                CargoFit.Feature.None, Size3Mm, 6L, 480L, 560L, warehouses);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasResult);
            Assert.AreEqual(0, incompatibleNone.Evaluations.Count);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);

            var incompatibleRefrig = HandballSpareBalls.Plan(
                CargoFit.Feature.Refrigeration, Size3Mm, 6L, 480L, 560L, warehouses);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleRefrig.State);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets }, incompatibleRefrig.MissingFeatures);

            var compatibleExtra = HandballSpareBalls.Plan(
                Pallets | CargoFit.Feature.Refrigeration, Size3Mm, 6L, 480L, 560L, warehouses);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Selected, compatibleExtra.State);
            Assert.AreEqual("WH-best", compatibleExtra.Selection.Value.WarehouseId);
        }

        [Test]
        public void RejectsInvalidIdentifiersRangesAndOverflow()
        {
            var valid = TypicalWarehouses();

            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, 480L, 560L, null).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, 0L, 6L, 480L, 560L, valid).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, -580L, 6L, 480L, 560L, valid).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 0L, 480L, 560L, valid).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, -1L, 480L, 560L, valid).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, -1L, 560L, valid).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, 560L, 559L, valid).State);

            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new Warehouse[] { null }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse(" ", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse(" WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[]
                    {
                        MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }),
                        MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) })
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", -1, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 500, 500, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, -1, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, -1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, -1, 1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, -1, 1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, -1, new[] { new BallStock("L1", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, null) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock(" ", Size3Mm, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[]
                    {
                        MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[]
                        {
                            new BallStock("DUP", Size3Mm, 1, true),
                            new BallStock("DUP", Size3Mm, 2, true)
                        })
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", 0, 1, true) }) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballSpareBalls.Plan(Pallets, Size3Mm, 1L, 480L, 560L,
                    new[] { MakeWarehouse("WH-1", 480, 900, 5, 1, 1, 1, 1, new[] { new BallStock("L1", Size3Mm, -1, true) }) }).State);

            var stockOverflow = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 1L, 480L, 560L,
                new[]
                {
                    MakeWarehouse("WH-ovf", 480, 900, 5, 1, 1, 1, 1, new[]
                    {
                        new BallStock("L1", Size3Mm, long.MaxValue, true),
                        new BallStock("L2", Size3Mm, 1L, true)
                    })
                });
            Assert.AreEqual(Status.InvalidData, stockOverflow.State);
            Assert.IsFalse(stockOverflow.HasResult);

            var damagedOverflow = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 1L, 480L, 560L,
                new[]
                {
                    MakeWarehouse("WH-dovf", 480, 900, 5, 1, 1, 1, 1, new[]
                    {
                        new BallStock("L1", Size3Mm, long.MaxValue, false),
                        new BallStock("L2", Size3Mm, 1L, false)
                    })
                });
            Assert.AreEqual(Status.InvalidData, damagedOverflow.State);

            var distanceOverflow = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 1L, 480L, 560L,
                new[]
                {
                    MakeWarehouse("WH-dist", 480, 900, 5, long.MaxValue, 1, 1, 1,
                        new[] { new BallStock("L1", Size3Mm, 1L, true) })
                });
            Assert.AreEqual(Status.InvalidData, distanceOverflow.State);

            var timeOverflow = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 1L, 480L, 560L,
                new[]
                {
                    MakeWarehouse("WH-time", 480, 900, 5, 1, long.MaxValue, 1, 1,
                        new[] { new BallStock("L1", Size3Mm, 1L, true) })
                });
            Assert.AreEqual(Status.InvalidData, timeOverflow.State);

            var invalidAfterValid = HandballSpareBalls.Plan(
                Pallets, Size3Mm, 1L, 480L, 560L,
                new[]
                {
                    MakeWarehouse("WH-ok", 480, 900, 5, 1, 1, 1, 1,
                        new[] { new BallStock("L1", Size3Mm, 2L, true) }),
                    MakeWarehouse("WH-bad", 480, 900, 5, 1, 1, 1, -1,
                        new[] { new BallStock("L1", Size3Mm, 2L, true) })
                });
            Assert.AreEqual(Status.InvalidData, invalidAfterValid.State);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var warehouses = TypicalWarehouses();
            var orderBefore = (Warehouse[])warehouses.Clone();
            var firstStockBefore = (BallStock[])warehouses[0].Stock;
            var firstStockCopy = (BallStock[])firstStockBefore.Clone();

            var reversed = new Warehouse[warehouses.Length];
            for (int i = 0; i < warehouses.Length; i++)
                reversed[i] = warehouses[warehouses.Length - 1 - i];

            var first = HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, 480L, 560L, warehouses);
            var second = HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, 480L, 560L, warehouses);
            var fromReversed = HandballSpareBalls.Plan(Pallets, Size3Mm, 6L, 480L, 560L, reversed);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.Selection, second.Selection);
            CollectionAssert.AreEqual(first.Evaluations, second.Evaluations);

            Assert.AreEqual(first.State, fromReversed.State);
            Assert.AreEqual(first.Selection, fromReversed.Selection);
            CollectionAssert.AreEqual(first.Evaluations, fromReversed.Evaluations);

            CollectionAssert.AreEqual(orderBefore, warehouses);
            CollectionAssert.AreEqual(firstStockCopy, (BallStock[])warehouses[0].Stock);
        }

        private static Warehouse MakeWarehouse(
            string id,
            long openMinute,
            long closeMinute,
            long issueMinutes,
            long outDistMm,
            long outMinutes,
            long backDistMm,
            long backMinutes,
            BallStock[] stock) =>
            new Warehouse
            {
                Id = id,
                OpenMinute = openMinute,
                CloseMinute = closeMinute,
                IssueMinutes = issueMinutes,
                ToWarehouse = new Leg(outDistMm, outMinutes),
                FromWarehouse = new Leg(backDistMm, backMinutes),
                Stock = stock
            };
    }
}
