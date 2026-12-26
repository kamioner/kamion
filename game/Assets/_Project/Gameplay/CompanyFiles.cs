using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Gameplay
{
    /// <summary>
    /// Company folders as the main menu changes them. In the menu no driving session is alive, and every company keeps its
    /// own ledger and checkpoint, so an open delivery may stay in one company while another one is played.
    /// In a driving scene use <see cref="CompanyProfile.Store"/>, which refuses the change.
    /// </summary>
    public static class CompanyFiles
    {
        public const string NameFile = "name.txt", SelectionFile = "active.txt";

        public static string Root(string saveRoot) => Path.Combine(Path.GetFullPath(saveRoot), "companies");

        /// <summary>A save from before companies, or an interrupted first start: opening the store once finishes it.</summary>
        public static bool NeedsMigration(string saveRoot)
        {
            string root = Root(saveRoot), legacy = Path.Combine(Path.GetFullPath(saveRoot), "deliveries.bin");
            return !File.Exists(Path.Combine(root, SelectionFile)) &&
                (File.Exists(legacy) || File.Exists(legacy + ".bak") || File.Exists(Path.Combine(root, "bootstrap.id")));
        }

        public static Guid Create(string saveRoot, string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Company name required.", nameof(displayName));
            string root = Root(saveRoot);
            var id = Guid.NewGuid();
            string directory = Path.Combine(root, id.ToString("N"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, NameFile), displayName.Trim());
            Publish(root, id);
            return id;
        }

        public static void Select(string saveRoot, Guid id)
        {
            string root = Root(saveRoot);
            if (id == Guid.Empty || !File.Exists(Path.Combine(root, id.ToString("N"), NameFile)))
                throw new KeyNotFoundException($"Unknown company {id}.");
            Publish(root, id);
        }

        /// <summary>Replaces the selection in one step, so a crash leaves the old or the new company.</summary>
        internal static void Publish(string root, Guid id)
        {
            string selection = Path.Combine(root, SelectionFile);
            string temp = selection + "." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, id.ToString("N"));
                if (File.Exists(selection)) File.Replace(temp, selection, null);
                else File.Move(temp, selection);
            }
            finally { File.Delete(temp); }
        }
    }
}
