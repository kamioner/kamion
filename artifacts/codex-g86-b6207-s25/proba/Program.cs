using System;
namespace Game.Tests.EditMode
{
    public partial class Probe
    {
        static int count;
        static void Equal(object expected, object actual)
        {
            if (!object.Equals(expected, actual))
                throw new Exception($"Expected {expected}, got {actual}");
            count++;
        }
        static void Main()
        {
            var p = new Probe();
            Action[] checks = { p.MidnightWaitAndExactClosing, p.FirstOverrunInRouteOrderIsRepeatable,
                p.ArrivalAtClosingIsLate, p.CargoGatePrecedesRouteValidation,
                p.RejectsInvalidInputsEvenAfterLateStop, p.ChecksBothAdditionsAtLongLimit };
            foreach (var check in checks)
            {
                int before = count;
                check();
                Console.WriteLine($"PASS {check.Method.Name} ({count - before})");
            }
            Console.WriteLine($"PASS {checks.Length} scenarios, {count} assertions");
        }
    }
}
