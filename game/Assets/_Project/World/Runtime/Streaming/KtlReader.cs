using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;

namespace TileLab
{
    // ADR 0546, tools/worldgen/ktl/schema.py.
    // Python LE: <4sIIIqqqiQ32s32s32sI then <7I per section.
    // SHA-256 order: sources, authored overrides, library. CRC32 covers stored bytes.
    public static class KtlReader
    {
        const int HeaderSize = 152, EntrySize = 28;
        const int MaxBlock = 16 << 20;
        // WORKING_VALUE safety ceilings, independent of the tile size target.
        const int MaxSections = 256, MaxBytes = 64 << 20, MaxRecords = 1_000_000;

        public readonly struct Header
        {
            public readonly long GridId, EastCm, NorthCm;
            public readonly int BaseCm, SectionCount, RawBytes;
            public readonly ulong Seed;

            internal Header(ReadOnlySpan<byte> data, int count, int raw)
            {
                GridId = BinaryPrimitives.ReadInt64LittleEndian(data.Slice(16));
                EastCm = BinaryPrimitives.ReadInt64LittleEndian(data.Slice(24));
                NorthCm = BinaryPrimitives.ReadInt64LittleEndian(data.Slice(32));
                BaseCm = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(40));
                Seed = BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(44));
                SectionCount = count;
                RawBytes = raw;
            }
        }

        public readonly struct Section
        {
            public readonly uint Type, Version;
            public readonly int Offset, StoredBytes, RawBytes, Count;
            public readonly uint Crc32;
            public bool Supported => Type >= 1 && Type <= 7 && Version == 1;

            internal Section(ReadOnlySpan<byte> entry)
            {
                Type = UInt(entry, 0);
                Version = UInt(entry, 4);
                Offset = Limit(entry, 8, MaxBytes);
                StoredBytes = Limit(entry, 12, MaxBlock);
                RawBytes = Limit(entry, 16, MaxBlock);
                Count = Limit(entry, 20, MaxRecords);
                Crc32 = UInt(entry, 24);
            }
        }

        static uint UInt(ReadOnlySpan<byte> data, int at) =>
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(at));

        static int Limit(ReadOnlySpan<byte> data, int at, int max)
        {
            uint value = UInt(data, at);
            if (value > max) throw new InvalidDataException("KTL2 limit exceeded");
            return (int)value;
        }

        static Section Entry(ReadOnlySpan<byte> data, int index) =>
            new Section(data.Slice(HeaderSize + EntrySize * index, EntrySize));

        // Stage 3 export_batch.py versions. KTL1 (including sidecars) is unsupported.
        public static byte[] ReadTile(string path, byte[] expectedHash, CancellationToken token,
            int limit = MaxBytes)
        {
            if (expectedHash == null || expectedHash.Length != 32)
                throw new InvalidDataException("Expected library SHA-256 required");
            token.ThrowIfCancellationRequested();
            using var file = File.OpenRead(path);
            long length = file.Length;
            if (length < HeaderSize || length > Math.Min(limit, MaxBytes))
                throw new InvalidDataException("Invalid KTL2 file length");
            var bytes = new byte[(int)length];
            for (int at = 0; at < bytes.Length;)
            {
                token.ThrowIfCancellationRequested();
                int n = file.Read(bytes, at, Math.Min(65536, bytes.Length - at));
                if (n == 0) throw new EndOfStreamException(path);
                at += n;
            }
            if (file.ReadByte() != -1) throw new InvalidDataException("KTL2 changed during read");
            Validate(bytes, 2, 1, expectedHash, token);
            return bytes;
        }

        public static Header Validate(ReadOnlySpan<byte> data, uint generator, uint library,
            ReadOnlySpan<byte> libraryHash, CancellationToken token = default)
        {
            if (data.Length < HeaderSize || data.Length > MaxBytes || UInt(data, 0) != 0x324C544B ||
                UInt(data, 4) != 2 || UInt(data, 8) != generator || UInt(data, 12) != library)
                throw new InvalidDataException("Invalid KTL2 header or incompatible version");
            if (!data.Slice(116, 32).SequenceEqual(libraryHash))
                throw new InvalidDataException("KTL2 library SHA-256 mismatch");

            int count = Limit(data, 148, MaxSections);
            int next = HeaderSize + count * EntrySize;
            if (count == 0 || next > data.Length)
                throw new InvalidDataException("Invalid KTL2 directory");

            int total = 0;
            uint previous = 0;
            for (int i = 0; i < count; i++)
            {
                Section s = Entry(data, i);
                // Canonical order by type, one independent LZ4 block per type.
                if (s.Type <= previous || !s.Supported)
                    throw new InvalidDataException("Invalid or incompatible KTL2 section");
                if (s.Offset != next || s.StoredBytes == 0 || s.StoredBytes > data.Length - next ||
                    s.RawBytes > MaxBytes - total)
                    throw new InvalidDataException("Invalid KTL2 section range");
                next += s.StoredBytes;
                total += s.RawBytes;
                previous = s.Type;
            }
            if (next != data.Length) throw new InvalidDataException("Trailing KTL2 bytes");
            for (int i = 0; i < count; i++)
            {
                Section s = Entry(data, i);
                token.ThrowIfCancellationRequested();
                var block = data.Slice(s.Offset, s.StoredBytes);
                if (Checksum(block) != s.Crc32)
                    throw new InvalidDataException("KTL2 CRC32 mismatch");
                Decode(block, s.RawBytes, default, false);
            }
            return new Header(data, count, total);
        }

        public readonly ref struct Tile
        {
            readonly ReadOnlySpan<byte> data;
            public readonly Header Info;
            public ReadOnlySpan<byte> SourcesHash => data.Slice(52, 32);
            public ReadOnlySpan<byte> OverridesHash => data.Slice(84, 32);

            public Tile(ReadOnlySpan<byte> input, uint generator, uint library, ReadOnlySpan<byte> hash)
            {
                Info = Validate(input, generator, library, hash);
                data = input;
            }

            public Section this[int index] => index >= 0 && index < Info.SectionCount
                ? Entry(data, index) : throw new ArgumentOutOfRangeException(nameof(index));

            public void Read(int index, Span<byte> destination)
            {
                Section s = this[index];
                if (!s.Supported) throw new NotSupportedException("Unsupported optional KTL2 section");
                if (destination.Length != s.RawBytes || data.Overlaps(destination))
                    throw new ArgumentException("Expected separate buffer of exactly RawBytes");
                Decode(data.Slice(s.Offset, s.StoredBytes), s.RawBytes, destination, true);
            }
        }

        // IEEE CRC32, reflected polynomial. Table is fixed size, independent of input.
        static readonly uint[] Table = BuildTable();

        static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < table.Length; i++)
            {
                uint c = i;
                for (int bit = 0; bit < 8; bit++)
                    c = (c >> 1) ^ ((c & 1) == 0 ? 0u : 0xEDB88320u);
                table[i] = c;
            }
            return table;
        }

        static uint Checksum(ReadOnlySpan<byte> block)
        {
            uint crc = uint.MaxValue;
            foreach (byte value in block)
                crc = Table[(crc ^ value) & 255] ^ (crc >> 8);
            return ~crc;
        }

        static InvalidDataException BadBlock() => new InvalidDataException("Malformed KTL2 LZ4 block");

        static int Length(ReadOnlySpan<byte> block, ref int pos, int nibble, int remaining)
        {
            int length = nibble;
            if (nibble == 15)
            {
                int extra;
                do
                {
                    if (pos == block.Length) throw BadBlock();
                    extra = block[pos++];
                    length += extra;
                    if (length > remaining) throw BadBlock();
                } while (extra == 255);
            }
            if (length > remaining) throw BadBlock();
            return length;
        }

        // Same parser for dry run and materialization. No dictionary or size prefix.
        static void Decode(ReadOnlySpan<byte> block, int size, Span<byte> output, bool write)
        {
            int pos = 0, produced = 0;
            while (pos < block.Length)
            {
                int token = block[pos++];
                int literals = Length(block, ref pos, token >> 4, size - produced);
                if (literals > block.Length - pos) throw BadBlock();
                if (write) block.Slice(pos, literals).CopyTo(output.Slice(produced));
                pos += literals;
                produced += literals;
                if (pos == block.Length)
                {
                    if (produced != size || literals < Math.Min(5, size)) throw BadBlock();
                    return;
                }
                if (block.Length - pos < 2 || size - produced < 12) throw BadBlock();
                int distance = BinaryPrimitives.ReadUInt16LittleEndian(block.Slice(pos));
                pos += 2;
                if (distance == 0 || distance > produced) throw BadBlock();
                int match = 4 + Length(block, ref pos, token & 15, size - produced - 4);
                // Forward copy deliberately permits self-overlapping matches.
                if (write)
                    for (int i = 0; i < match; i++)
                        output[produced + i] = output[produced + i - distance];
                produced += match;
            }
            throw BadBlock();
        }
    }
}
