using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Game.Gameplay
{
    /// <summary>One local file per profile. Call on delivery events, never on GPS updates.</summary>
    public sealed class DeliveryLedger
    {
        public enum Result { Paid, AlreadyPaid, UnknownDelivery }

        public sealed class Delivery
        {
            public Guid Id { get; }
            public string DefinitionId { get; }
            // The optional payment is also the settlement marker, including for a zero payment.
            public decimal? Payment { get; }

            internal Delivery(Guid id, string definitionId, decimal? payment)
            {
                Id = id;
                DefinitionId = definitionId;
                Payment = payment;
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
        }

        const int Version = 1;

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
            return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        public Snapshot Read()
        {
            using var guard = LockProfile();
            return Load();
        }

        public Guid Accept(string definitionId, decimal openingBalanceIfNew)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing delivery definition.", nameof(definitionId));

            using var guard = LockProfile();
            bool exists = File.Exists(path);
            var state = exists ? Load() : new Snapshot(openingBalanceIfNew);
            var id = Guid.NewGuid();
            state.Entries.Add(new Delivery(id, definitionId, null));
            Save(state, exists);
            return id;
        }

        public Result ConfirmUnload(Guid deliveryId, decimal payment)
        {
            using var guard = LockProfile();
            var state = Load();
            int index = state.Entries.FindIndex(item => item.Id == deliveryId);
            if (index < 0) return Result.UnknownDelivery;
            var delivery = state.Entries[index];
            if (delivery.Payment.HasValue) return Result.AlreadyPaid;

            state.Balance += payment;
            state.Entries.RemoveAt(index);
            state.Entries.Add(new Delivery(deliveryId, delivery.DefinitionId, payment));
            Save(state, true);
            return Result.Paid;
        }

        // Replay in settlement order so reopening uses the same decimal arithmetic.
        Snapshot Load()
        {
            using var reader = new BinaryReader(File.OpenRead(path), new UTF8Encoding(false, true));
            if (reader.ReadInt32() != Version) throw new InvalidDataException("Unknown ledger version.");
            var state = new Snapshot(reader.ReadDecimal());
            int count = reader.ReadInt32();
            var ids = new HashSet<Guid>();
            for (int i = 0; i < count; i++)
            {
                var id = new Guid(reader.ReadBytes(16));
                string definition = reader.ReadString();
                byte paid = reader.ReadByte();
                if (paid > 1 || !ids.Add(id) || string.IsNullOrWhiteSpace(definition))
                    throw new InvalidDataException("Invalid delivery.");
                decimal? amount = paid == 1 ? reader.ReadDecimal() : (decimal?)null;
                state.Entries.Add(new Delivery(id, definition, amount));
                state.Balance += amount.GetValueOrDefault();
            }
            if (count < 1 || reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Invalid ledger length.");
            return state;
        }

        void Save(Snapshot state, bool replace)
        {
            // A crash before publication leaves only a disposable staging file.
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true)))
            {
                serializationCount++;
                writer.Write(Version);
                writer.Write(state.OpeningBalance);
                writer.Write(state.Entries.Count);
                long contentStart = stream.Position;
                headerBytes += contentStart;
                foreach (var delivery in state.Entries)
                {
                    writer.Write(delivery.Id.ToByteArray());
                    writer.Write(delivery.DefinitionId);
                    writer.Write(delivery.Payment.HasValue);
                    if (delivery.Payment.HasValue) writer.Write(delivery.Payment.Value);
                }
                contentBytes += stream.Position - contentStart;
                writer.Flush();
                stream.Flush(true);
            }
            if (replace) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
