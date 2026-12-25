using System;
using System.IO;

namespace Game.Gameplay
{
    // The caller holds the stable sibling lock throughout recovery, validation and publication.
    internal static class DeliveryFiles
    {
        internal enum Step { Writing, Flushed, Copying, Prepared, Published, Mirrored }
#if DELIVERY_FAULT_TESTS
        [ThreadStatic] internal static Action<string, Step> Probe;
#endif
        [System.Diagnostics.Conditional("DELIVERY_FAULT_TESTS")]
        internal static void At(string path, Step step)
        {
#if DELIVERY_FAULT_TESTS
            Probe?.Invoke(path, step);
#endif
        }

        // File.Exists also returns false for access errors. Never interpret those as a new profile.
        internal static bool Exists(string file)
        {
            try { return (File.GetAttributes(file) & FileAttributes.Directory) == 0; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        static void Publish(string source, string destination)
        {
            if (Exists(destination)) File.Replace(source, destination, null);
            else File.Move(source, destination);
        }

        // Prepare both copies before changing either public name. Moving .tmp is the commit.
        // Before it, .mirror may be short. After it, .mirror is the complete new backup.
        internal static void Commit(string path)
        {
            string temp = path + ".tmp", mirror = path + ".mirror";
            At(path, Step.Flushed);
            using (var source = File.OpenRead(temp))
            using (var copy = new FileStream(mirror, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                At(path, Step.Copying);
                source.CopyTo(copy);
                copy.Flush(true);
            }
            At(path, Step.Prepared);
            Publish(temp, path);
            At(path, Step.Published);
            Publish(mirror, path + ".bak");
            At(path, Step.Mirrored);
        }

        internal static void Finish(string path, bool readOnly = false)
        {
            string mirror = path + ".mirror";
            if (!Exists(mirror)) return;
            if (Exists(path + ".tmp"))
            {
                File.Delete(mirror);
                return;
            }
            try { Publish(mirror, path + ".bak"); }
            // Accounting can still display the committed balance while the backup is locked.
            // Every mutation (including a duplicate payment) must finish publication first.
            catch (Exception e) when (readOnly && Exists(path) &&
                (e is IOException || e is UnauthorizedAccessException)) { }
        }

        internal static void Repair(string path) => Copy(path + ".bak", path, path + ".tmp");

        internal static void RefreshBackup(string path) => Copy(path, path + ".bak", path + ".tmp");

        static void Copy(string from, string to, string temp)
        {
            using (var source = File.OpenRead(from))
            using (var copy = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                source.CopyTo(copy);
                copy.Flush(true);
            }
            Publish(temp, to);
        }
    }
}
