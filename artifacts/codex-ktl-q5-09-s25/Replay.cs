using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using TileLab;

class Replay
{
    static void Main(string[] args)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.ASCII.GetBytes("ktl-library-1"));
        foreach (var path in args)
        {
            byte[] bytes = File.ReadAllBytes(path);
            var tile = new KtlReader.Tile(bytes,2,1,hash);
            for (int i=0;i<tile.Info.SectionCount;i++)
            {
                var s=tile[i];
                if (s.Type!=1 && s.Type!=4) continue;
                var raw=new byte[s.RawBytes];
                tile.Read(i,raw);
                File.WriteAllBytes(path+"."+s.Type,raw);
                Console.WriteLine($"{path} section {s.Type} length {raw.Length}");
            }
            try { new KtlReader.Tile(bytes.AsSpan(0,bytes.Length-1),2,1,hash); throw new Exception(); }
            catch (InvalidDataException) { Console.WriteLine("truncated rejected"); }
        }
        using (var lips=File.CreateText("lips.txt"))
            foreach (var t in SceneContact.Lips)
                lips.WriteLine(FormattableString.Invariant($"{t.x} 0 {t.h} {t.x+t.width} 0 {t.h} {t.dx} {t.d} {t.dh}"));
        using var output = File.CreateText("fit.txt");
        foreach (string line in File.ReadLines("rows.txt"))
        {
            var a=Array.ConvertAll(line.Split(' '),int.Parse);
            var p=SceneContact.Fit("podlaskie-090-108",a[0]/100f,a[1]/100f,a[2]/100f,
                a[3]==1,a[4],a[5],a[6],a[7]);
            output.WriteLine($"{p.e} {p.h} {p.n}");
        }
    }
}

