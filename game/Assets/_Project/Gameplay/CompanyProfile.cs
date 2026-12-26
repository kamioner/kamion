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

            // Only dispatch starts a driving session. Accounting also supports late payments
            // across companies, so a pending bookkeeping entry alone is not a session.
            static string DispatchMarker(CompanyProfile profile) =>
                Path.Combine(profile.DirectoryPath, "dispatch.active");

            static bool HasPending(CompanyProfile profile)
            {
                foreach (var delivery in profile.ReadDeliveries().Deliveries)
                    if (!delivery.Payment.HasValue && !delivery.IsAbandoned) return true;
                return false;
            }

            void EnsureCanChange()
            {
                if (Active == null && !File.Exists(Selection)) return;
                if (Active == null || File.ReadAllText(Selection) != Active.Id.ToString("N"))
                    throw new InvalidOperationException("Company selection changed. Reopen the store.");
                var marker = DispatchMarker(Active);
                if (!File.Exists(marker)) return;
                if (HasPending(Active)) throw new InvalidOperationException("Delivery in progress.");
                File.Delete(marker);
            }

            public CompanyProfile ResolveForDispatch()
            {
                if (Active != null) return Active;
                using var guard = new FileStream(Path.Combine(root, "bootstrap.lock"),
                    FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                if (File.Exists(Selection)) throw new InvalidDataException("Reopen the store.");
                string journal = Path.Combine(root, "bootstrap.id");
                var folders = Directory.GetDirectories(root);
                if (!File.Exists(journal) && folders.Length != 0)
                    throw new InvalidDataException("Select a company before dispatch.");
                var legacy = Path.Combine(Path.GetDirectoryName(root), "deliveries.bin");
                bool migrate = File.Exists(legacy);
                if (!migrate && !File.Exists(journal) && File.Exists(legacy + ".bak"))
                    throw new InvalidDataException("Check the legacy backup.");
                if (migrate)
                {
                    using var reader = new BinaryReader(File.OpenRead(legacy));
                    if (reader.BaseStream.Length < sizeof(int) || reader.ReadInt32() != 1)
                        throw new InvalidDataException("Expected a v1 ledger.");
                }

                if (migrate) DeliveryLedger.ReadFile(legacy);

                // Publish the selection only after the ledger is ready. A retry uses the same folder.
                bool hasJournal = File.Exists(journal);
                Guid id;
                if (!hasJournal || !Guid.TryParseExact(File.ReadAllText(journal), "N", out id) || id == Guid.Empty)
                {
                    // A previous write may have stopped before publishing a complete ID.
                    // Never guess ownership of an existing company or orphaned backup.
                    if (folders.Length != 0 || (!migrate && File.Exists(legacy + ".bak")))
                        throw new InvalidDataException("Invalid bootstrap journal.");
                    id = Guid.NewGuid();
                    string temp = journal + ".tmp";
                    File.WriteAllText(temp, id.ToString("N"));
                    if (hasJournal) File.Replace(temp, journal, null);
                    else File.Move(temp, journal);
                }
                var directory = Folder(id);
                foreach (var existing in folders)
                    if (existing != directory) throw new InvalidDataException("Unexpected company.");
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, NameFile), "Moja firma");
                var source = Path.Combine(directory, "deliveries.v1.original");
                if (migrate) File.Move(legacy, source);
                if (File.Exists(source))
                {
                    var snapshot = DeliveryLedger.ReadFile(source);
                    bool keep = snapshot.Balance != 0m;
                    foreach (var item in snapshot.Deliveries) keep |= item.Payment.HasValue;
                    if (keep)
                    {
                        File.Copy(source, Path.Combine(directory, "deliveries.bin"), true);
                        Open(id).Ledger.AbandonPending(migratingV1: true);
                    }
                }
                var result = SwitchTo(id);
                File.Delete(journal);
                return result;
            }

            internal bool TryDispatch(CompanyProfile scanned, string definitionId, decimal opening, out Guid id,
                Func<string, string> memoryRoute = null)
            {
                id = Guid.Empty;
                if (scanned == null || scanned != Active ||
                    File.ReadAllText(Selection) != scanned.Id.ToString("N") || HasPending(scanned))
                    return false;

                // Persist the guard first. After a crash the ledger decides whether it still applies.
                File.WriteAllText(DispatchMarker(scanned), string.Empty);
                id = scanned.Ledger.Accept(definitionId, opening, memoryRoute);
                return true;
            }

            internal bool TryAbandon(CompanyProfile profile, Guid deliveryId, out DeliveryLedger.Result result)
            {
                result = DeliveryLedger.Result.UnknownDelivery;
                if (profile == null || profile != Active ||
                    File.ReadAllText(Selection) != profile.Id.ToString("N"))
                    return false;
                result = profile.Ledger.Abandon(deliveryId);
                if (result != DeliveryLedger.Result.Abandoned) return false;
                // Abandon is durable. A stale marker is rechecked by EnsureCanChange
                // and overwritten by TryDispatch. Cleanup must not strand the live manifest.
                var marker = DispatchMarker(profile);
                try
                {
                    if (File.Exists(marker) && !HasPending(profile)) File.Delete(marker);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return true;
            }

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

            public Store() : this(Game.Core.GameDataPath.Root, EconomySettings.Load()) { }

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

            IEnumerable<Guid> ProfileIds()
            {
                foreach (var directory in Directory.EnumerateDirectories(root))
                    if (Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)
                        && File.Exists(Path.Combine(directory, NameFile)))
                        yield return id;
            }

            public IEnumerable<CompanyProfile> Profiles()
            {
                foreach (var id in ProfileIds()) yield return Open(id);
            }

            // The list and the active company's heading share one snapshot per menu visit.
            internal IEnumerable<(CompanyProfile Profile, decimal Balance)> StartedCompanies(Action<Exception> inactiveError = null)
            {
                foreach (var id in ProfileIds())
                {
                    CompanyProfile profile;
                    decimal balance;
                    try
                    {
                        profile = Open(id);
                        var history = profile.ReadDeliveries();
                        bool started = history.Entries.Exists(d => !d.IsAbandoned);
                        if (!started && id != Active?.Id) continue;
                        balance = profile.Fuel.Read().NetBalance(history);
                        if (!started) continue;
                    }
                    catch (Exception ex) when (inactiveError != null && id != Active?.Id &&
                        (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                         ex is KeyNotFoundException || ex is NotSupportedException || ex is OverflowException))
                    {
                        inactiveError(ex);
                        continue;
                    }
                    yield return (profile, balance);
                }
            }

            public CompanyProfile Create(string displayName)
            {
                if (string.IsNullOrWhiteSpace(displayName))
                    throw new ArgumentException("Company name required.", nameof(displayName));
                EnsureCanChange();
                var id = Guid.NewGuid();
                var directory = Folder(id);
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, NameFile), displayName.Trim());
                return SwitchTo(id);
            }

            public CompanyProfile SwitchTo(Guid id)
            {
                if (Active?.Id == id) return Active;
                var next = Open(id);
                EnsureCanChange();
                CompanyFiles.Publish(root, id);
                Active = next;
                return next;
            }
        }
    }
}
