using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    public static class GameDataPath
    {
        public static string Root { get; } = Resolve();

        static string Resolve()
        {
            string path = Environment.GetEnvironmentVariable("KAMION_DATA_DIR");
#if UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(path) &&
                Array.Exists(Environment.GetCommandLineArgs(), arg =>
                    string.Equals(arg, "-runTests", StringComparison.OrdinalIgnoreCase)))
                path = Path.Combine(Path.GetTempPath(), "KamionTests", Guid.NewGuid().ToString("N"));
#endif
            if (string.IsNullOrWhiteSpace(path)) return Application.persistentDataPath;
            return Directory.CreateDirectory(Path.GetFullPath(path)).FullName;
        }
    }
}
