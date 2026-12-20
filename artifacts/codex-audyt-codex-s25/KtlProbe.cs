using System.IO; using System.Globalization;
static class KtlProbe {
        const int k_KtlHeaderSize = 152;
        const int k_KtlMaxBytes = 64 << 20;   // WORKING_VALUE, same ceiling as KtlReader
        static readonly uint[] s_Crc32 = BuildCrc32();
        static uint[] BuildCrc32()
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

        static uint Crc32(byte[] data, int offset, int length)
        {
            uint crc = uint.MaxValue;
            int end = offset + length;
            for (int i = offset; i < end; i++)
                crc = s_Crc32[(crc ^ data[i]) & 255] ^ (crc >> 8);
            return ~crc;
        }

        static uint U32(byte[] data, int at) =>
            (uint)(data[at] | (data[at + 1] << 8) | (data[at + 2] << 16) | (data[at + 3] << 24));

        static ushort U16(byte[] data, int at) => (ushort)(data[at] | (data[at + 1] << 8));
        public static string KtlRejectReason(byte[] data, string crcSidecarPath = null)
        {
            if (data == null || data.Length < 4) return "empty";
            if (data.Length > k_KtlMaxBytes) return "too large";
            uint magic = U32(data, 0);
            if (magic == 0x314C544B)   // KTL1
            {
                if (string.IsNullOrEmpty(crcSidecarPath) || !File.Exists(crcSidecarPath)) return null;
                string text = File.ReadAllText(crcSidecarPath).Trim();
                if (!uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint expect) &&
                    !uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out expect))
                    return "sidecar CRC unreadable";
                return Crc32(data, 0, data.Length) == expect ? null : "CRC32 mismatch";
            }
            if (magic != 0x324C544B) return "bad magic";
            if (data.Length < k_KtlHeaderSize) return "truncated header";
            if (U32(data, 4) != 2) return "schema version";
            int count = (int)U32(data, 148);
            if (count <= 0 || count > 256) return "section count";
            string reader = CheckKtl2Directory(data, count, 24, packedType: true);
            if (reader == null) return null;
            string schema = CheckKtl2Directory(data, count, 28, packedType: false);
            if (schema == null) return null;
            if (reader == "CRC32 mismatch" || schema == "CRC32 mismatch") return "CRC32 mismatch";
            return schema;
        }

        static string CheckKtl2Directory(byte[] data, int count, int entrySize, bool packedType)
        {
            int next = k_KtlHeaderSize + count * entrySize;
            if (next > data.Length) return "directory";
            int previous = 0;
            for (int i = 0; i < count; i++)
            {
                int at = k_KtlHeaderSize + i * entrySize;
                int type, version, offset, stored, raw, records;
                uint crc;
                if (packedType)
                {
                    int tag = U16(data, at);
                    type = tag & 0x7FFF;
                    version = U16(data, at + 2);
                    offset = (int)U32(data, at + 4);
                    stored = (int)U32(data, at + 8);
                    raw = (int)U32(data, at + 12);
                    records = (int)U32(data, at + 16);
                    crc = U32(data, at + 20);
                }
                else
                {
                    type = (int)U32(data, at);
                    version = (int)U32(data, at + 4);
                    offset = (int)U32(data, at + 8);
                    stored = (int)U32(data, at + 12);
                    raw = (int)U32(data, at + 16);
                    records = (int)U32(data, at + 20);
                    crc = U32(data, at + 24);
                }
                if (type <= previous || version == 0) return "section order";
                if (offset != next || stored <= 0 || stored > data.Length - next || raw < 0 || records < 0)
                    return "section range";
                if (Crc32(data, offset, stored) != crc) return "CRC32 mismatch";
                next += stored;
                previous = type;
            }
            return next == data.Length ? null : "trailing bytes";
        }
public static void Test(){
var data=new byte[]{75,84,76,49};
System.Console.WriteLine("KTL1 4B: "+(KtlRejectReason(data)??"accepted"));
System.Console.WriteLine("KTL2 4B: "+(KtlRejectReason(new byte[]{75,84,76,50})??"accepted"));
}}
