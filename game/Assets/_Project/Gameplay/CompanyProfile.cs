using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Gameplay
{
    // Keep a single immutable set of services per company. A late save through
    // an older handle must still go to the original company.
    public sealed class CompanyProfile
    {
        public Guid Id { get; }
        public string DisplayName { get; }
        public string DirectoryPath { get; }
        public DeliveryLedger Ledger { get; }
        public DeliveryRecovery Recovery { get; }
        public FuelLedger Fuel { get; }
        public decimal Balance => Fuel.Read().NetBalance(ReadDeliveries());

        // B-320 creates the ledger on first acceptance, preserving the opening balance supplied then.
        public DeliveryLedger.Snapshot ReadDeliveries()
        {
            try { return Ledger.Read(); }
            catch (FileNotFoundException) { return new DeliveryLedger.Snapshot(0m); }
        }

        CompanyProfile(Guid id, string name, string directory, EconomySettings settings)
        {
            Id = id;
            DisplayName = name;
            DirectoryPath = directory;
            Ledger = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
            Recovery = new DeliveryRecovery(directory);
            Fuel = new FuelLedger(directory, settings);
        }

        public sealed class Store
        {
            const string NameFile = "name.txt";
            readonly string root;
            readonly EconomySettings settings;
            string Selection => Path.Combine(root, "active.txt");
            string Folder(Guid id) => Path.Combine(root, id.ToString("N"));

            public CompanyProfile Active { get; private set; }

            public DeliveryReceipt.Acceptance Accept(string definitionId, decimal openingBalanceIfNew)
            {
                var profile = Active ?? throw new InvalidOperationException("No active company.");
                return new DeliveryReceipt.Acceptance(profile.Id,
                    profile.Ledger.Accept(definitionId, openingBalanceIfNew));
            }

            public DeliveryLedger.Result ConfirmUnload(DeliveryReceipt.Acceptance acceptance, decimal payment)
            {
                var profile = Active;
                if (profile == null || profile.Id != acceptance.ProfileId)
                    return DeliveryLedger.Result.UnknownDelivery;

                return profile.Ledger.ConfirmUnload(acceptance.DeliveryId, payment);
            }

            public Store() : this(Application.persistentDataPath, EconomySettings.Load()) { }

            public Store(string saveRoot, EconomySettings settings)
            {
                this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
                root = Path.Combine(Path.GetFullPath(saveRoot), "companies");
                Directory.CreateDirectory(root);
                if (!File.Exists(Selection)) return;
                if (!Guid.TryParseExact(File.ReadAllText(Selection), "N", out var id))
                    throw new InvalidDataException("Invalid company selection.");
                Active = Open(id);
            }

            CompanyProfile Open(Guid id)
            {
                var directory = Folder(id);
                var path = Path.Combine(directory, NameFile);
                if (id == Guid.Empty || !File.Exists(path))
                    throw new KeyNotFoundException($"Unknown company {id}.");
                var name = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(name))
                    throw new InvalidDataException($"Missing company name for {id}.");
                return new CompanyProfile(id, name, directory, settings);
            }

            public IEnumerable<CompanyProfile> Profiles()
            {
                foreach (var directory in Directory.EnumerateDirectories(root))
                    if (Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)
                        && File.Exists(Path.Combine(directory, NameFile)))
                        yield return Open(id);
            }

            public CompanyProfile Create(string displayName)
            {
                if (string.IsNullOrWhiteSpace(displayName))
                    throw new ArgumentException("Company name required.", nameof(displayName));
                var id = Guid.NewGuid();
                var directory = Folder(id);
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, NameFile), displayName.Trim());
                return SwitchTo(id);
            }

            public CompanyProfile SwitchTo(Guid id)
            {
                var next = Open(id);
                var temp = Selection + "." + Guid.NewGuid().ToString("N");
                try
                {
                    File.WriteAllText(temp, id.ToString("N"));
                    if (File.Exists(Selection)) File.Replace(temp, Selection, null);
                    else File.Move(temp, Selection);
                    Active = next;
                    return next;
                }
                finally { File.Delete(temp); }
            }
        }
    }
}
