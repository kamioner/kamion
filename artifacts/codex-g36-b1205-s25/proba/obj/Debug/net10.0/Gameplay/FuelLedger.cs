using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Game.Gameplay
{
    [Serializable]
    public sealed class EconomySettings
    {
        [SerializeField] string currency;
        [SerializeField] string fuelPricePerLitre;
        [SerializeField] int paidDeliveriesForNewOffers;
        [SerializeField] int companiesPerProfile;
        [SerializeField] int reportSimulationHour;

        public string Currency => currency;
        public decimal FuelPricePerLitre { get; private set; }
        public int PaidDeliveriesForNewOffers => paidDeliveriesForNewOffers;
        public int CompaniesPerProfile => companiesPerProfile;
        public int ReportSimulationHour => reportSimulationHour;

        string settingsPath;
        bool packaged;

        // A complete external file takes precedence over the packaged defaults.
        public static EconomySettings Load(string filePath = null)
        {
            filePath ??= Path.Combine(Application.persistentDataPath, "EconomySettings.json");
            bool external = File.Exists(filePath);
            string json = external ? File.ReadAllText(filePath)
                : Resources.Load<TextAsset>("EconomySettings")?.text;
            var settings = Parse(json);
            settings.settingsPath = Path.GetFullPath(filePath);
            settings.packaged = !external;
            return settings;
        }

        // Sample only at a new purchase. Never substitute defaults for a lost external price.
        internal decimal? ReadPurchasePrice()
        {
            try
            {
                if (packaged && !File.Exists(settingsPath)) return FuelPricePerLitre;
                var current = Parse(File.ReadAllText(settingsPath));
                if (current.Currency != Currency) return null;
                return current.FuelPricePerLitre;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (InvalidDataException) { return null; }
            catch (ArgumentException) { return null; } // Malformed JSON.
        }

        static EconomySettings Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Missing economy settings.");
            var settings = JsonUtility.FromJson<EconomySettings>(json);
            if (settings == null || string.IsNullOrWhiteSpace(settings.currency)
                || settings.paidDeliveriesForNewOffers < 1 || settings.companiesPerProfile < 1
                || settings.reportSimulationHour < 0 || settings.reportSimulationHour > 23
                || !decimal.TryParse(settings.fuelPricePerLitre, NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out decimal price) || price <= 0)
                throw new InvalidDataException("Invalid economy settings.");
            settings.FuelPricePerLitre = price;
            return settings;
        }
    }

    /// <summary>One fuel file per company. Simulation time is elapsed seconds since day zero.</summary>
    public sealed class FuelLedger
    {
        public sealed class Receipt
        {
            public Guid ReceiptId { get; }
            public Guid DeliveryId { get; }
            public long SimulationSeconds { get; }
            public decimal Litres { get; }
            public decimal PricePerLitre { get; }
            public decimal Cost => Litres * PricePerLitre;

            internal Receipt(Guid id, Guid delivery, long seconds, decimal litres, decimal price)
            {
                if (id == Guid.Empty || delivery == Guid.Empty || seconds < 0 || litres <= 0 || price <= 0)
                    throw new InvalidDataException("Invalid fuel receipt.");
                ReceiptId = id;
                DeliveryId = delivery;
                SimulationSeconds = seconds;
                Litres = litres;
                PricePerLitre = price;
            }
        }

        public sealed class Snapshot
        {
            public IReadOnlyList<Receipt> Costs { get; }
            public decimal TotalCost { get; }

            internal Snapshot(List<Receipt> receipts)
            {
                Costs = receipts.AsReadOnly();
                foreach (var item in receipts) TotalCost += item.Cost;
            }

            public decimal NetBalance(DeliveryLedger.Snapshot deliveries) => deliveries.Balance - TotalCost;

            /// <summary>
            /// Resolve one interrupted purchase against the same snapshot as NetBalance.
            /// Always pass the immutable pre-purchase checkpoint, never the live tank.
            /// </summary>
            public double RecoverTank(Guid receiptId, Guid deliveryId, double capacityLitres,
                double litresBeforePurchase)
            {
                if (receiptId == Guid.Empty || deliveryId == Guid.Empty)
                    throw new ArgumentException("Missing purchase identity.");
                if (!(litresBeforePurchase >= 0 && litresBeforePurchase <= capacityLitres
                    && capacityLitres < double.PositiveInfinity))
                    throw new ArgumentException("Invalid tank checkpoint.");

                foreach (var receipt in Costs)
                {
                    if (receipt.ReceiptId != receiptId) continue;
                    double available = capacityLitres - litresBeforePurchase;
                    if (receipt.DeliveryId != deliveryId || receipt.Litres > (decimal)available)
                        throw new InvalidDataException("Fuel receipt conflicts with tank checkpoint.");
                    if (receipt.Litres == (decimal)available) return capacityLitres;
                    return RefuelVolume.Calculate(capacityLitres, litresBeforePurchase,
                        (double)receipt.Litres).FinalLitres;
                }
                return litresBeforePurchase;
            }

            public decimal? Profit(DeliveryReceipt delivery)
            {
                decimal? profit = delivery.Payment;
                foreach (var item in Costs)
                    if (item.DeliveryId == delivery.DeliveryId) profit -= item.Cost;
                return profit;
            }
        }

        const int Version = 1;
        readonly string path;
        readonly EconomySettings settings;

        public FuelLedger(string companyDirectory, EconomySettings settings)
        {
            path = Path.Combine(Path.GetFullPath(companyDirectory), "fuel.bin");
            if (settings.FuelPricePerLitre <= 0) throw new ArgumentException("Load economy settings first.", nameof(settings));
            this.settings = settings;
        }

        public Snapshot Read() => new Snapshot(Load());

        // Retry with the same receipt ID even if the tank or price has changed.
        // Returns null when no fuel entered the tank.
        public Receipt Purchase(Guid receiptId, Guid deliveryId, long simulationSeconds,
            double capacityLitres, double currentLitres, double requestedLitres)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var receipts = Load();
            var existing = receipts.Find(item => item.ReceiptId == receiptId);
            if (existing != null) return existing;

            if (!(capacityLitres >= 0 && capacityLitres < double.PositiveInfinity
                && currentLitres >= 0 && currentLitres <= capacityLitres)
                || double.IsNaN(requestedLitres) || double.IsInfinity(requestedLitres))
                throw new ArgumentException("Invalid tank or request.");
            var fill = RefuelVolume.Calculate(capacityLitres, currentLitres, requestedLitres);
            decimal litres = (decimal)fill.AddedLitres;
            if (litres == 0) return null;
            var price = settings.ReadPurchasePrice();
            if (!price.HasValue) return null;
            var receipt = new Receipt(receiptId, deliveryId, simulationSeconds, litres, price.Value);
            receipts.Add(receipt);
            Save(receipts);
            return receipt;
        }

        List<Receipt> Load()
        {
            var receipts = new List<Receipt>();
            if (!File.Exists(path)) return receipts;
            using var reader = new BinaryReader(File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete));
            if (reader.ReadInt32() != Version) throw new InvalidDataException("Unknown fuel ledger version.");
            int count = reader.ReadInt32();
            var ids = new HashSet<Guid>();
            for (int i = 0; i < count; i++)
            {
                var item = new Receipt(new Guid(reader.ReadBytes(16)), new Guid(reader.ReadBytes(16)),
                    reader.ReadInt64(), reader.ReadDecimal(), reader.ReadDecimal());
                if (!ids.Add(item.ReceiptId)) throw new InvalidDataException("Duplicate receipt.");
                receipts.Add(item);
            }
            if (count < 1 || reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Invalid fuel ledger length.");
            return receipts;
        }

        void Save(List<Receipt> receipts)
        {
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Version);
                writer.Write(receipts.Count);
                foreach (var item in receipts)
                {
                    writer.Write(item.ReceiptId.ToByteArray());
                    writer.Write(item.DeliveryId.ToByteArray());
                    writer.Write(item.SimulationSeconds);
                    writer.Write(item.Litres);
                    writer.Write(item.PricePerLitre);
                }
                writer.Flush();
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
