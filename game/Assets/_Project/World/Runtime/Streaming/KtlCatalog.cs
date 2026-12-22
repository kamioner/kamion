using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    // One immutable export snapshot per launch. Listed missing files must fail the read.
    public sealed class KtlCatalog
    {
        public const string Library = "ea0a11b59bc3365d4f0e3f9c2ea37a21c688fbbcb824d66904b29c50d9e686d4";
        public static bool IsHash(string hex)
        {
            if (hex==null || hex.Length!=64) return false;
            foreach (char c in hex)
                if (!(c>='0' && c<='9' || c>='a' && c<='f' || c>='A' && c<='F')) return false;
            return true;
        }

        public static byte[] Hash(string hex)
        {
            if (!IsHash(hex)) throw new InvalidDataException("Invalid SHA256");
            var result = new byte[32];
            for (int i=0; i<32; i++) result[i]=Convert.ToByte(hex.Substring(i*2,2),16);
            return result;
        }

        readonly Dictionary<string,(string hash,int bytes)> files = new();
        readonly string directory;
        public KtlCatalog(string path)
        {
            directory = path;
            var manifest = Obj(Parse(File.ReadAllText(Path.Combine(path,"manifest.json"))));
            if (Num(manifest["schema"])!=2 || Num(manifest["generator"])!=2 ||
                Num(manifest["library"])!=1 || !string.Equals(Str(manifest["library_sha256"]),Library,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Incompatible KTL manifest");
            foreach (var pair in Obj(manifest["tiles"]))
            {
                var entry = Obj(pair.Value);
                if (pair.Key != Str(entry["tile"]) || pair.Key.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                    throw new InvalidDataException("Invalid KTL id");
                if (!entry.TryGetValue("sha256",out var value) || !IsHash(value as string) ||
                    !entry.TryGetValue("generator",out var generator) || !(generator is double version) || version!=2 ||
                    !entry.TryGetValue("bytes",out var size) || !(size is double bytes) ||
                    bytes<=0 || bytes>int.MaxValue || bytes!=Math.Truncate(bytes))
                    throw new InvalidDataException("Invalid KTL entry: "+pair.Key);
                files.Add(pair.Key,((string)value,(int)bytes));
            }
        }

        public bool Contains(string id) => files.ContainsKey(id);
        public byte[] Read(string id, byte[] library, CancellationToken token)
        {
            var entry=files[id];
            var expected = Hash(entry.hash);
            var data = KtlReader.ReadTile(Path.Combine(directory,id+".ktl"),library,token,entry.bytes);
            if (data.Length!=entry.bytes) throw new InvalidDataException("KTL file size mismatch");
            using var sha = SHA256.Create();
            if (!sha.ComputeHash(data).AsSpan().SequenceEqual(expected))
                throw new InvalidDataException("KTL file SHA256 mismatch");
            return data;
        }
    }
}
