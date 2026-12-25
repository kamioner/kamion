using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Game.Gameplay
{
    /// <summary>One local file per profile. Call on delivery events, never on GPS updates.</summary>
    public sealed class DeliveryLedger
    {
        public enum Result { Paid, AlreadyPaid, UnknownDelivery, Abandoned }
        public const int MemoryBonusGrosz = 3000; // WORKING_VALUE, frozen at acceptance.

        public sealed class Delivery
        {
            public Guid Id { get; }
            public string DefinitionId { get; }
            // The optional payment is also the settlement marker, including for a zero payment.
            public decimal? Payment { get; }
            // True only for entries abandoned without payment or penalty.
            public bool IsAbandoned { get; }
            // null = ordinary, zero = GPS used, positive = still eligible or already included in Payment.
            public int? BonusGrosz { get; }

            internal Delivery(Guid id, string definitionId, decimal? payment)
                : this(id, definitionId, payment, false) { }

            internal Delivery(Guid id, string definitionId, decimal? payment, bool abandoned, int? bonusGrosz = null)
            {
                Id = id;
                DefinitionId = definitionId;
                Payment = payment;
                IsAbandoned = abandoned;
                BonusGrosz = bonusGrosz;
            }
        }

        public sealed class Snapshot
        {
            internal readonly decimal OpeningBalance;
            internal readonly List<Delivery> Entries = new List<Delivery>();
            public IReadOnlyList<Delivery> Deliveries => Entries.AsReadOnly();
            public decimal Balance { get; internal set; }

            internal Snapshot(decimal openingBalance)
            {
                Balance = OpeningBalance = openingBalance;
            }

            public bool KnowsRoute(string definition, Func<string, string> routeOf)
            {
                string route = routeOf(definition);
                if (string.IsNullOrEmpty(route)) return false;
                int count = 0;
                for (int i = Entries.Count - 1; i >= 0; --i)
                {
                    var row = Entries[i];
                    if (row.Payment.HasValue && routeOf(row.DefinitionId) == route && ++count == 2) return true;
                }
                return false;
            }
        }

        const int Version = 2, AbandonedVersion = 3, MemoryVersion = 4;
        const byte MemoryPending = 3, MemoryPaid = 4;
        // WORKING_VALUE: resource limits, including legacy imports.
        const int MaxEntries = 100000, MaxBytes = 32 * 1024 * 1024, MaxNameBytes = 4096;

        static readonly uint[] CrcTable = BuildCrcTable();
        static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (int i = 0; i < table.Length; i++)
            {
                uint value = (uint)i;
                for (int bit = 0; bit < 8; bit++)
                    value = (value >> 1) ^ ((value & 1) == 0 ? 0u : 0xedb88320u);
                table[i] = value;
            }
            return table;
        }

        static uint Checksum(Stream stream, long length)
        {
            stream.Position = 0;
            uint crc = uint.MaxValue;
            byte[] buffer = new byte[Math.Min(length, 8192)];
            while (length > 0)
            {
                int read = stream.Read(buffer, 0, (int)Math.Min(length, buffer.Length));
                if (read == 0) throw new InvalidDataException("Short ledger.");
                for (int i = 0; i < read; i++)
                    crc = (crc >> 8) ^ CrcTable[(crc ^ buffer[i]) & 255];
                length -= read;
            }
            return ~crc;
        }

        // Cumulative on the synchronous writer thread, including all profile instances.
        [ThreadStatic] static long contentBytes;
        [ThreadStatic] static long headerBytes;
        [ThreadStatic] static long serializationCount;
        public static long SerializedContentBytes => contentBytes;
        public static long SerializedHeaderBytes => headerBytes;
        public static long SerializationCount => serializationCount;
        readonly string path;

        public DeliveryLedger(string filePath)
        {
            path = Path.GetFullPath(filePath);
        }

        // Lock a stable sibling because replacing the snapshot changes its file identity.
        // On contention or I/O failure the caller can reopen and retry with the same ID.
        FileStream LockProfile()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // WORKING_VALUE: bounded retry for brief contention between profile writers.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException) when (attempt < 2) { System.Threading.Thread.Sleep(2); }
            }
        }

        public Snapshot Read()
        {
            using var guard = LockProfile();
            return Load();
        }

        public Guid Accept(string definitionId, decimal openingBalanceIfNew)
            => Accept(definitionId, openingBalanceIfNew, null);

        internal Guid Accept(string definitionId, decimal openingBalanceIfNew, Func<string, string> memoryRoute)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing delivery definition.", nameof(definitionId));

            using var guard = LockProfile();
            bool exists = File.Exists(path) || File.Exists(path + ".bak");
            var state = exists ? Load() : new Snapshot(openingBalanceIfNew);
            if (state.Entries.Count >= MaxEntries || Encoding.UTF8.GetByteCount(definitionId) > MaxNameBytes)
                throw new InvalidDataException("Delivery limit exceeded.");
            // Recheck the offer under the same lock as acceptance.
            if (memoryRoute != null && !state.KnowsRoute(definitionId, memoryRoute))
                throw new InvalidOperationException("Route not yet known.");
            var id = Guid.NewGuid();
            state.Entries.Add(new Delivery(id, definitionId, null, false, memoryRoute == null ? null : MemoryBonusGrosz));
            // A checkpoint will refer to this ID. Recovery must also find it in the backup.
            Save(state, exists, settlement: true);
            return id;
        }

        // A map visit survives a stale checkpoint, a new session and recovery from the backup.
        internal void UseGps(Guid deliveryId)
        {
            using var guard = LockProfile();
            var state = Load();
            int index = state.Entries.FindIndex(item => item.Id == deliveryId);
            if (index < 0) return;
            var row = state.Entries[index];
            if (row.Payment.HasValue || !(row.BonusGrosz > 0)) return;
            state.Entries[index] = new Delivery(row.Id, row.DefinitionId, null, false, 0);
            Save(state, true, settlement: true);
        }

        public Result ConfirmUnload(Guid deliveryId, decimal payment)
            => ConfirmUnload(deliveryId, payment, false);

        internal Result ConfirmUnload(Guid deliveryId, decimal payment, bool gpsUsed)
        {
            using var guard = LockProfile();
            var state = Load();
            int index = state.Entries.FindIndex(item => item.Id == deliveryId);
            if (index < 0) return Result.UnknownDelivery;
            var delivery = state.Entries[index];
            if (delivery.IsAbandoned) return Result.UnknownDelivery;
            if (delivery.Payment.HasValue) return Result.AlreadyPaid;

            int? bonus = delivery.BonusGrosz;
            if (gpsUsed && bonus.HasValue) bonus = 0;
            payment += bonus.GetValueOrDefault() / 100m;
            state.Balance += payment;
            state.Entries.RemoveAt(index);
            state.Entries.Add(new Delivery(deliveryId, delivery.DefinitionId, payment, false, bonus));
            Save(state, true, settlement: true);
            return Result.Paid;
        }

        /// <summary>Marks a pending delivery as abandoned with no payment and no penalty.</summary>
        public Result Abandon(Guid deliveryId)
        {
            using var guard = LockProfile();
            var state = Load();
            int index = state.Entries.FindIndex(item => item.Id == deliveryId);
            if (index < 0) return Result.UnknownDelivery;
            var delivery = state.Entries[index];
            if (delivery.Payment.HasValue) return Result.AlreadyPaid;
            if (delivery.IsAbandoned) return Result.Abandoned;

            state.Entries.RemoveAt(index);
            state.Entries.Add(new Delivery(deliveryId, delivery.DefinitionId, null, abandoned: true));
            Save(state, true, settlement: true);
            return Result.Abandoned;
        }

        // Replay in settlement order so reopening uses the same decimal arithmetic.
        internal void AbandonPending(bool migratingV1 = false)
        {
            using var guard = LockProfile();
            var state = Load();
            bool changed = false;
            for (int i = 0; i < state.Entries.Count; i++)
            {
                var item = state.Entries[i];
                if (item.Payment.HasValue || item.IsAbandoned) continue;
                state.Entries[i] = new Delivery(item.Id, item.DefinitionId, null, abandoned: true);
                changed = true;
            }
            // Also publish a checksummed ledger and matching backup for a fully paid v1 file.
            if (changed || migratingV1) Save(state, true, settlement: true);
        }

        Snapshot Load()
        {
            try { return ReadFile(path); }
            catch (Exception e) when ((e is InvalidDataException || e is FileNotFoundException)
                && File.Exists(path + ".bak"))
            {
                var recovered = ReadFile(path + ".bak");
                Save(recovered, File.Exists(path), recovering: true);
                return recovered;
            }
        }

        internal static Snapshot ReadFile(string file)
        {
            using var stream = File.OpenRead(file);
            if (stream.Length < 24 || stream.Length > MaxBytes)
                throw new InvalidDataException("Invalid ledger size.");
            using var reader = new BinaryReader(stream, new UTF8Encoding(false, true));
            try { return Replay(reader); }
            catch (Exception e) when (e is EndOfStreamException || e is ArgumentException ||
                e is FormatException || e is OverflowException)
            {
                throw new InvalidDataException("Malformed ledger.", e);
            }
        }

        static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        static Snapshot Replay(BinaryReader reader)
        {
            var stream = reader.BaseStream;
            int version = reader.ReadInt32();
            long end = stream.Length;
            if (version == Version || version == AbandonedVersion || version == MemoryVersion)
            {
                end -= sizeof(uint);
                if (Checksum(stream, end) != reader.ReadUInt32())
                    throw new InvalidDataException("Ledger CRC mismatch.");
                stream.Position = sizeof(int);
            }
            else if (version != 1) throw new NotSupportedException("Unknown ledger version.");
            var state = new Snapshot(reader.ReadDecimal());
            int count = reader.ReadInt32();
            if (count < 1 || count > MaxEntries || count > (end - stream.Position) / 19)
                throw new InvalidDataException("Invalid delivery count.");
            var ids = new HashSet<Guid>();
            for (int i = 0; i < count; i++)
            {
                var bytes = reader.ReadBytes(16);
                if (bytes.Length != 16) throw new InvalidDataException("Incomplete delivery ID.");
                var id = new Guid(bytes);
                // BinaryWriter prefixes strings with their 7-bit encoded UTF-8 length.
                int size = reader.ReadByte();
                if (size >= 128) size = (size & 127) | (reader.ReadByte() << 7);
                if (size > MaxNameBytes || size > end - stream.Position)
                    throw new InvalidDataException("Invalid definition length.");
                string definition = StrictUtf8.GetString(reader.ReadBytes(size));
                byte paid = reader.ReadByte();
                int maxFlag = version == MemoryVersion ? MemoryPaid : version == AbandonedVersion ? 2 : 1;
                if (paid > maxFlag || !ids.Add(id) || string.IsNullOrWhiteSpace(definition))
                    throw new InvalidDataException("Invalid delivery.");
                bool abandoned = paid == 2;
                int? bonus = paid >= MemoryPending ? reader.ReadInt32() : null;
                if (bonus < 0) throw new InvalidDataException("Invalid bonus.");
                decimal? amount = paid == 1 || paid == MemoryPaid ? reader.ReadDecimal() : (decimal?)null;
                state.Entries.Add(new Delivery(id, definition, amount, abandoned, bonus));
                state.Balance += amount.GetValueOrDefault();
            }
            if (stream.Position != end)
                throw new InvalidDataException("Invalid ledger length.");
            return state;
        }

        void Save(Snapshot state, bool replace, bool recovering = false, bool settlement = false)
        {
            // A crash before publication leaves only a disposable staging file.
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true)))
            {
                serializationCount++;
                bool hasAbandoned = state.Entries.Exists(item => item.IsAbandoned);
                bool hasMemory = state.Entries.Exists(item => item.BonusGrosz.HasValue);
                writer.Write(hasMemory ? MemoryVersion : hasAbandoned ? AbandonedVersion : Version);
                writer.Write(state.OpeningBalance);
                writer.Write(state.Entries.Count);
                long contentStart = stream.Position;
                headerBytes += contentStart;
                foreach (var delivery in state.Entries)
                {
                    writer.Write(delivery.Id.ToByteArray());
                    writer.Write(delivery.DefinitionId);
                    if (delivery.IsAbandoned) writer.Write((byte)2);
                    else
                    {
                        if (delivery.BonusGrosz.HasValue)
                        {
                            writer.Write(delivery.Payment.HasValue ? MemoryPaid : MemoryPending);
                            writer.Write(delivery.BonusGrosz.Value);
                        }
                        else writer.Write(delivery.Payment.HasValue);
                        if (delivery.Payment.HasValue) writer.Write(delivery.Payment.Value);
                    }
                }
                contentBytes += stream.Position - contentStart;
                writer.Flush();
                if (stream.Position + sizeof(uint) > MaxBytes) throw new InvalidDataException("Ledger too large.");
                uint crc = Checksum(stream, stream.Position);
                writer.Write(crc);
                writer.Flush();
                stream.Flush(true);
            }
            if (replace) File.Replace(temp, path, recovering ? null : path + ".bak");
            else File.Move(temp, path);

            // Never acknowledge a payment with only the pre-payment snapshot as backup.
            if (!recovering && (!replace || settlement))
            {
                string backup = path + ".bak";
                using (var source = File.OpenRead(path))
                using (var copy = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    source.CopyTo(copy);
                    copy.Flush(true);
                }
                if (File.Exists(backup)) File.Replace(temp, backup, null);
                else File.Move(temp, backup);
            }
        }
    }
}
