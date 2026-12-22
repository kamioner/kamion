#if UNITY_STANDALONE_WIN && KAMION_EXPERIMENTAL_KTL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;

namespace TileLab
{
    // tools/worldgen/ktl/export_batch.py writes a dictionary keyed by region.
    [DataContract]
    internal sealed class KtlPackage
    {
        [DataContract]
        sealed class Entry
        {
            [DataMember] public string tile, sha256;
            [DataMember] public int generator, bytes;
        }

        [DataMember] int schema, generator, library;
        [DataMember] string library_sha256;
        [DataMember] Dictionary<string, Entry> tiles;

        static string Hex(byte[] value) => BitConverter.ToString(value).Replace("-", "").ToLowerInvariant();

        // The current exporter hashes the version tag, not a binary asset bundle.
        static readonly byte[] LibraryId = Digest(System.Text.Encoding.ASCII.GetBytes("ktl-library-1"));

        static byte[] Digest(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(bytes);
        }

        public static KtlPackage Open(string directory)
        {
            using var file = File.OpenRead(Path.Combine(directory, "manifest.json"));
            if (file.Length > (16 << 20)) // WORKING_VALUE
                throw new InvalidDataException("KTL manifest too large");
            var serializer = new DataContractJsonSerializer(typeof(KtlPackage),
                new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
            var data = (KtlPackage)serializer.ReadObject(file);
            if (data == null || data.schema != 2 || data.generator != 2 || data.library != 1 ||
                data.library_sha256 != Hex(LibraryId) || data.tiles == null || data.tiles.Count == 0)
                throw new InvalidDataException("Incompatible KTL manifest or library");
            foreach (var pair in data.tiles)
            {
                var row = pair.Value;
                if (row == null || row.tile != pair.Key || string.IsNullOrEmpty(row.tile) ||
                    row.tile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    row.generator != data.generator || row.bytes <= 0 || row.bytes > (64 << 20) ||
                    row.sha256 == null || row.sha256.Length != 64 || !Array.TrueForAll(row.sha256.ToCharArray(), Uri.IsHexDigit))
                    throw new InvalidDataException("Invalid KTL entry: " + pair.Key);
            }
            return data;
        }

        public int Count => tiles.Count;

        public string[] TileIds(int max = 16)
        {
            var ids = new string[tiles.Count];
            tiles.Keys.CopyTo(ids, 0);
            Array.Sort(ids, StringComparer.Ordinal);
            if (max > 0 && ids.Length > max)
                Array.Resize(ref ids, max);
            return ids;
        }

        public bool Contains(string id) => tiles.ContainsKey(id);

        public byte[] Read(string id, string path, CancellationToken token)
        {
            var row = tiles[id];
            var bytes = KtlReader.ReadTile(path, LibraryId, token, row.bytes);
            if (bytes.Length != row.bytes || Hex(Digest(bytes)) != row.sha256)
                throw new InvalidDataException("KTL manifest mismatch: " + id);
            return bytes;
        }
    }
}
#endif
