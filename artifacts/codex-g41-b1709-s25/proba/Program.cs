using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillExposureSum;

void Check(string name, Status expected, Sample[] samples, long? cold = null, long? heat = null,
    F? declared = F.Refrigeration, long from = 10, long to = 20, int min = 20, int max = 80)
{
    var before = (Sample[])samples?.Clone();
    var actual = Calculate(declared, from, to, min, max, samples);
    if (actual != (expected, cold, heat)) throw new Exception($"{name} {actual}");
    if (samples != null && !System.Linq.Enumerable.SequenceEqual(before, samples))
        throw new Exception("Input changed");
    Console.WriteLine($"PASS {name} {actual}");
}

Console.WriteLine("WORKING_VALUE [10,20) band [20,80] samples [13,20)@85 [10,13)@10");
Sample[] data = { new(13,20,85), new(10,13,10) };
Check("null", Status.Unknown, data, declared:null);
Check("None", Status.Incompatible, data, declared:F.None);
Check("Refrigeration", Status.Complete, data, 30, 35);
Check("reverse", Status.Complete, new[]{data[1],data[0]}, 30, 35);
Check("equal", Status.Complete, new Sample[]{new(10,15,19),new(15,20,81)}, 5, 5);
Check("clip", Status.Complete, new Sample[]{new(0,10,99),new(9,12,10),new(12,21,81)}, 20, 8);
Check("bounds", Status.Complete, new Sample[]{new(10,15,20),new(15,20,80)}, 0, 0);
Check("gap", Status.Incomplete, new Sample[]{new(10,12,10),data[0]});
Check("start", Status.Incomplete, new[]{data[0]});
Check("end", Status.Incomplete, new[]{data[1]});
Check("empty", Status.Incomplete, Array.Empty<Sample>());
Check("overlap", Status.Invalid, new Sample[]{new(10,14,10),data[0]});
Check("duplicate", Status.Invalid, new[]{data[0],data[0]});
Check("missing", Status.Invalid, null);
Check("window", Status.Invalid, data, to:10);
Check("band", Status.Invalid, data, min:81);
Check("duration", Status.Invalid, new Sample[]{new(11,11,0)});
Check("negative", Status.Invalid, new Sample[]{new(-1,20,0)});
Check("gate", Status.Unknown, null, declared:(F)8);
Check("wide", Status.Complete, new Sample[]{new(10,20,int.MinValue)}, 42949672950L, 0,
    min:int.MaxValue, max:int.MaxValue);
Check("product", Status.Overflow, new Sample[]{new(0,long.MaxValue,82)}, from:0,to:long.MaxValue);
Check("sum", Status.Overflow, new Sample[]{new(0,1,18),new(1,long.MaxValue,19)}, from:0,to:long.MaxValue);
