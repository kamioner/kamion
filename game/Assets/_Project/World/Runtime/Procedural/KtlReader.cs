using System;
using System.Buffers.Binary;
using System.IO;

namespace TileLab
{
    // ADR 0546, provisional wire layout pending integration with schema.py.
    // Python LE: <4sIIIqqqiQ32s32s32sI then <HHIIIII per section.
    // SHA-256 order: sources, authored overrides, library. CRC32 covers stored bytes.
    public static class KtlReader
    {
        const int HeaderSize = 152, EntrySize = 24;
        const ushort Critical = 0x8000;
        // WORKING_VALUE safety ceilings, independent of the tile size target.
        const int MaxSections = 64, MaxBytes = 64 << 20, MaxRecords = 1 << 22;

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
            public readonly int Type, Version, Offset, StoredBytes, RawBytes, Count;
            public readonly bool IsCritical;
            public readonly uint Crc32;
            public bool Supported => Type >= 1 && Type <= 7 && Version == 1;

            internal Section(ReadOnlySpan<byte> entry)
            {
                int tag = BinaryPrimitives.ReadUInt16LittleEndian(entry);
                Type = tag & ~Critical;
                IsCritical = (tag & Critical) != 0;
                Version = BinaryPrimitives.ReadUInt16LittleEndian(entry.Slice(2));
                Offset = Limit(entry, 4, MaxBytes);
                StoredBytes = Limit(entry, 8, MaxBytes);
                RawBytes = Limit(entry, 12, MaxBytes);
                Count = Limit(entry, 16, MaxRecords);
                Crc32 = UInt(entry, 20);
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

        // Keep the input immutable until decoding completes. No payload allocation.
        public static Header Validate(ReadOnlySpan<byte> data, uint generator, uint library,
            ReadOnlySpan<byte> libraryHash)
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

            int total = 0, records = 0, previous = 0;
            for (int i = 0; i < count; i++)
            {
                Section s = Entry(data, i);
                // Canonical order by type, one independent LZ4 block per type.
                if (s.Type <= previous || s.Version == 0 || (s.IsCritical && !s.Supported))
                    throw new InvalidDataException("Invalid or incompatible KTL2 section");
                if (s.Offset != next || s.StoredBytes == 0 || s.StoredBytes > data.Length - next ||
                    s.RawBytes > MaxBytes - total || s.Count > MaxRecords - records ||
                    s.Count > s.RawBytes)
                    throw new InvalidDataException("Invalid KTL2 section range");
                next += s.StoredBytes;
                total += s.RawBytes;
                records += s.Count;
                previous = s.Type;
            }
            if (next != data.Length) throw new InvalidDataException("Trailing KTL2 bytes");
            for (int i = 0; i < count; i++)
            {
                Section s = Entry(data, i);
                var block = data.Slice(s.Offset, s.StoredBytes);
                if (Checksum(block) != s.Crc32)
                    throw new InvalidDataException("KTL2 CRC32 mismatch");
                Decode(block, s.RawBytes, default, false);
            }
            return new Header(data, count, total);
        }
