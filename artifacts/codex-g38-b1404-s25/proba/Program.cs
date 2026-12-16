using System.Linq;
using static Game.Gameplay.CargoFit.Verdict;
using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit.Feature;
using F = Game.Gameplay.CargoFit.Feature;

F?[] batches = { Refrigeration, Refrigeration, null };
Console.WriteLine("WORKING_VALUE declared=None");
for (int i = 0; i < batches.Length; i++)
{
    var row = CargoFit.Check(batches[i], None);
    Console.WriteLine($"{i} {batches[i]?.ToString() ?? "null"} => {row.Status} [{string.Join(",", row.Missing)}]");
}

void Verify(F?[] input, F? declared, CargoFit.Verdict status, F required, F[] missing, params int[] unknown)
{
    var before = input?.ToArray();
    var result = CargoBatchCheck.Check(input, declared);
    Console.WriteLine($"{result.Status} required={result.KnownRequired} missing=[{string.Join(",", result.Missing)}] unknown=[{string.Join(",", result.UnknownIndices)}]");
    if (result.Status != status || result.KnownRequired != required ||
        !result.Missing.SequenceEqual(missing) || !result.UnknownIndices.SequenceEqual(unknown) ||
        (input != null && !input.SequenceEqual(before)))
        throw new Exception("Unexpected batch result or input mutation");
}

Console.WriteLine("WORKING_VALUE CargoBatchCheck");
Verify(batches, None, Unknown, Refrigeration, new[] { Refrigeration }, 2);
Verify(new F?[] { LooseBulk, Pallets | Refrigeration, LooseBulk }, Refrigeration,
    Incompatible, LooseBulk | Pallets | Refrigeration, new[] { LooseBulk, Pallets });
Verify(new F?[] { null, Pallets, (F)8 | LooseBulk, null }, Pallets, Unknown, Pallets, [], 0, 2, 3);
foreach (F? declaration in new F?[] { null, (F)8 })
    Verify(new F?[] { None, Pallets }, declaration, Unknown, Pallets, [], 0, 1);
Verify(new F?[] { None }, None, Compatible, None, []);
Verify([], None, Compatible, None, []);
Verify(null, None, Unknown, None, []);
Console.WriteLine("PASS");
