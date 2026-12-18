using Game.Gameplay;
using static Game.Gameplay.BookCartons;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic editions and carton specifications.
    public partial class Probe
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Carton Standard = new Carton("S", 100, 1100, 8, 3);


        public void GrossLimitAndPartialLastCarton()
        {
            var result = Pack(Pallets | CargoFit.Feature.Refrigeration, "E", 11, 200,
                new[] { new Carton("Light", 1, 2000, 3, 5), Standard });
            Equal(CargoFit.Verdict.Compatible, result.Verdict);
            Equal(Outcome.Packed, result.Status);
            var plan = result.Packing.Value;
            Equal("S", plan.CartonId);
            Equal(3, plan.Count);
            Equal(300L, plan.TotalTareG);
            Equal(300, plan.LastGrossG);
        }


        public void CopyLimitAndExactMultiple()
        {
            var plan = Pack(Pallets, "E", 16, 50, new[] { Standard }).Packing.Value;
            Equal(2, plan.Count);
            Equal(500, plan.LastGrossG);
        }


        public void TareConsumesGrossLimit()
        {
            var result = Pack(Pallets, "E", 1, 1, new[] { new Carton("A", 100, 100, 1, 1) });
            Equal(Outcome.Infeasible, result.Status);
            Equal(null, result.Packing);
        }


        public void InsufficientStockFallsBackWithoutMixing()
        {
            var large = new Carton("L", 100, 2100, 10, 1);
            var empty = new Carton("XL", 100, 4100, 20, 0);
            var plan = Pack(Pallets, "E", 11, 200, new[] { large, empty, Standard }).Packing.Value;
            Equal("S", plan.CartonId);
            Equal(3, plan.Count);
            var result = Pack(Pallets, "E", 11, 200, new[] { large, new Carton("B", 1, 201, 1, 1) });
            Equal(Outcome.Infeasible, result.Status);
            Equal(null, result.Packing);
            Equal(Outcome.Infeasible, Pack(Pallets, "E", 1, 1, new Carton[0]).Status);
        }


        public void TareThenOrdinalIdIsRepeatable()
        {
            var lower = new Carton("a", 50, 1050, 5, 3);
            var upper = new Carton("Z", 50, 1050, 5, 3);
            var heavy = new Carton("A", 100, 1100, 5, 3);
            var input = new[] { lower, upper, heavy };
            foreach (var boxes in new[] { input, input, new[] { heavy, upper, lower } })
            {
                var plan = Pack(Pallets, "E", 11, 200, boxes).Packing.Value;
                Equal("Z", plan.CartonId);
                Equal(150L, plan.TotalTareG);
            }
            Equal(lower, input[0]);
            Equal(upper, input[1]);
            Equal(heavy, input[2]);
        }


        public void InvalidDataCannotLeaveAPartialPlan()
        {
            foreach (var bad in new[] {
                Standard, new Carton("S", 1, 2, 1, 1), default(Carton),
                new Carton(" ", 1, 2, 1, 1), new Carton("X", -1, 2, 1, 1),
                new Carton("X", 1, 0, 1, 1), new Carton("X", 1, 2, 0, 1),
                new Carton("X", 1, 2, 1, -1) })
            {
                var result = Pack(Pallets, "E", 1, 1, new[] { Standard, bad });
                Equal(Outcome.InvalidInput, result.Status);
                Equal(null, result.Packing);
            }
            var boxes = new[] { Standard };
            Equal(Outcome.InvalidInput, Pack(Pallets, null, 1, 1, boxes).Status);
            Equal(Outcome.InvalidInput, Pack(Pallets, "E", 0, 1, boxes).Status);
            Equal(Outcome.InvalidInput, Pack(Pallets, "E", 1, 0, boxes).Status);
            Equal(Outcome.InvalidInput, Pack(Pallets, "E", 1, 1, null).Status);
        }


        public void CargoGatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Pack(feature, null, 0, 0, null);
                Equal(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Verdict);
                Equal(null, result.Status);
                Equal(null, result.Packing);
            }
        }


        public void MaximumCountAndWideTare()
        {
            const int max = int.MaxValue;
            var box = new Carton("M", max - 1, max, max, max);
            var plan = Pack(Pallets, "E", max, 1, new[] { box }).Packing.Value;
            Equal(max, plan.Count);
            Equal((long)max * (max - 1), plan.TotalTareG);
            Equal(max, plan.LastGrossG);
        }
    }
}

namespace Game.Tests.EditMode
{
    public partial class Probe
    {
        static int assertions;
        static void Equal(object expected, object actual)
        {
            assertions++;
            if (!object.Equals(expected, actual))
                throw new System.Exception($"Expected {expected}, got {actual}");
        }

        public static void Main()
        {
            var probe = new Probe();
probe.GrossLimitAndPartialLastCarton(); System.Console.WriteLine("PASS GrossLimitAndPartialLastCarton");
probe.CopyLimitAndExactMultiple(); System.Console.WriteLine("PASS CopyLimitAndExactMultiple");
probe.TareConsumesGrossLimit(); System.Console.WriteLine("PASS TareConsumesGrossLimit");
probe.InsufficientStockFallsBackWithoutMixing(); System.Console.WriteLine("PASS InsufficientStockFallsBackWithoutMixing");
probe.TareThenOrdinalIdIsRepeatable(); System.Console.WriteLine("PASS TareThenOrdinalIdIsRepeatable");
probe.InvalidDataCannotLeaveAPartialPlan(); System.Console.WriteLine("PASS InvalidDataCannotLeaveAPartialPlan");
probe.CargoGatePrecedesValidation(); System.Console.WriteLine("PASS CargoGatePrecedesValidation");
probe.MaximumCountAndWideTare(); System.Console.WriteLine("PASS MaximumCountAndWideTare");
            System.Console.WriteLine($"PASS {assertions} assertions");
        }
    }
}
