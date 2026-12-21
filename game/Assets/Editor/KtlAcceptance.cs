using System;
using System.IO;
using System.Linq;
using Game.World.Streaming;
using TileLab;

public static class KtlAcceptance
{
    public static void Run()
    {
        string dir = Environment.GetEnvironmentVariable("KTL_INPUT");
        string output = Environment.GetEnvironmentVariable("KTL_OUT");
        File.WriteAllText(Path.Combine(output,"activation.txt"),
            $"enabled={WorldStreamer.KtlEnabled} factory={WorldStreamer.KtlRootFactory != null}");
        using var csv = File.CreateText(Path.Combine(output,"read.csv"));
        using var timings = File.CreateText(Path.Combine(output,"decode.csv"));
        timings.WriteLine("id,read_validate_decode_ms");
        var timer = new System.Diagnostics.Stopwatch();
        csv.WriteLine("id,east_cm,north_cm,bytes,result");
        var lines = File.ReadAllLines(Path.Combine(output,"snapshot.txt"));
        var hash = Enumerable.Range(0,32).Select(i => Convert.ToByte(lines[0].Substring(i*2,2),16)).ToArray();
        foreach (var id in lines.Skip(1))
        {
            try
            {
                timer.Restart();
                var data = KtlReader.ReadTile(Path.Combine(dir,id+".ktl"),hash,default);
                var tile = new KtlReader.Tile(data,2,1,hash);
                for (int i=0;i<tile.Info.SectionCount;i++)
                    if (tile[i].Supported) tile.Read(i,new byte[tile[i].RawBytes]);
                timer.Stop();
                timings.WriteLine(FormattableString.Invariant($"{id},{timer.Elapsed.TotalMilliseconds:F4}"));
                csv.WriteLine($"{id},{tile.Info.EastCm},{tile.Info.NorthCm},{data.Length},OK");
            }
            catch(Exception e) { csv.WriteLine($"{id},,,,{e.GetType().Name} {e.Message.Replace(',', ' ')}"); }
        }
    }
}
