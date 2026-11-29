using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor.Build
{
    /// <summary>
    /// Batchmode build entry points. Always exit the editor with 0 on success, non-zero on failure.
    ///   Unity.exe -batchmode -quit -buildTarget Android -projectPath game
    ///     -executeMethod Game.Editor.Build.BuildCommands.BuildAndroidApk
    ///     [-buildOutput path/to.apk] [-development] [-worldHigh] [-regions "c,dk65-01..dk65-11,knyszyn"] [-regionsFile Data/build_regions.json] [-regionsAllowMissing]
    ///   Unity.exe -batchmode -quit -buildTarget Win64 -projectPath game
    ///     -executeMethod Game.Editor.Build.BuildCommands.BuildWindowsPlayer
    ///     [-buildOutput path/to/Kamion.exe] [-development] [-worldLow] [-regions ...] [-regionsFile ...] [-regionsAllowMissing]
    ///   (ADR 0261: Windows ships the High world content and the High vehicle material sets unless -worldLow.)
    /// Prints "BUILD_RESULT: Succeeded|Failed ..." for scripts.
    /// </summary>
    public static class BuildCommands
    {
        public static void BuildAndroidApk()
        {
            int exit = 1;
            try
            {
                exit = BuildAndroid(
                    EditorTools.Arg("-buildOutput", Path.Combine(EditorTools.RepoRoot, "artifacts", "apk", "kamion.apk")),
                    EditorTools.HasArg("-development"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.Log("BUILD_RESULT: Failed (exception)");
            }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        /// <summary>Batchmode entry of the Windows x64 player (ADR 0261, scripts/build-windows.ps1).</summary>
        public static void BuildWindowsPlayer()
        {
            int exit = 1;
            try
            {
                exit = BuildWindows(
                    EditorTools.Arg("-buildOutput", Path.Combine(EditorTools.RepoRoot, "artifacts", "win", "kamion", WindowsExeName)),
                    EditorTools.HasArg("-development"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.Log("BUILD_RESULT: Failed (exception)");
            }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        public const string WindowsExeName = "Kamion.exe";
        const string NavigationSnapshotDirectory = "odbl-assets";
        const string NavigationSnapshotPlayerHash = ".player-content-sha256";

        [MenuItem("Kamion/Build/Android APK (release-like)")]
        static void MenuBuildRelease() => BuildAndroid(Path.Combine(EditorTools.RepoRoot, "artifacts", "apk", "kamion.apk"), false);

        public static int BuildAndroid(string outputPath, bool development)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("BUILD_RESULT: Failed (cannot switch to Android; start Unity with -buildTarget Android)");
                return 2;
            }

            // Vehicle audio: generated WAVs are not in git; import them when present (build-android.ps1 renders them if missing).
            bool audio = Game.Editor.Audio.VehicleAudioImporter.ImportIfNeeded();
            Debug.Log(audio ? "[BUILD] vehicle audio library present" : "[BUILD] WARNING: no vehicle audio (art-source/audio/generated missing) - the APK will be silent");

            int sceneExit = ComposeBuildScenes(EditorTools.HasArg("-worldHigh"), out var scenes);
            if (sceneExit != 0) return sceneExit;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                // LZ4HC: the world meshes compress ~2x better than with LZ4 and decompress just as fast at load (ADR 0012).
                options = development ? BuildOptions.Development : BuildOptions.CompressWithLz4HC,
            };

            Debug.Log($"[BUILD] Android APK → {outputPath} (development={development}) scenes=[{string.Join(", ", scenes)}]");
            // BuildInfoWriter sets versionCode from the git commit count for this build only;
            // restore it afterwards so building never dirties ProjectSettings.asset.
            int savedVersionCode = PlayerSettings.Android.bundleVersionCode;
            BuildReport report;
            // Content tiers (APK audit 2026-11-09): the High truck material set (~35 MB of 2048 px ASTC) ships only with
            // -worldHigh; the default APK carries Low + Medium and High quality falls back to Medium (TruckVisualRig).
            ShaderVariantStripper.Enabled = !EditorTools.HasArg("-noShaderStrip");
            bool movedHigh = !(EditorTools.HasArg("-worldHigh") || EditorTools.HasArg("-noLeanApk")) && HideHighTiers();
            // Measurement only (never saved): -managedStripping Minimal|Low|Medium|High overrides the Android level.
            var savedStripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android);
            string stripArg = EditorTools.Arg("-managedStripping", null);
            if (stripArg != null && Enum.TryParse(stripArg, true, out ManagedStrippingLevel lvl))
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, lvl);
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, savedStripping);
                if (movedHigh) RestoreHighTiers();
                PlayerSettings.Android.bundleVersionCode = savedVersionCode;
                AssetDatabase.SaveAssets();
            }
            var s = report.summary;
            WriteContentReport(report, outputPath);
            bool ok = s.result == BuildResult.Succeeded;
            Debug.Log($"BUILD_RESULT: {s.result} errors={s.totalErrors} warnings={s.totalWarnings} " +
                      $"size={s.totalSize} time={s.totalTime.TotalSeconds:F0}s output={s.outputPath}");
            if (!ok)
            {
                foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        Debug.Log($"BUILD_ERROR: {m.content}");
            }
            return ok ? 0 : 1;
        }

        /// <summary>Scene list of one player build, shared by Android and Windows: enabled EditorBuildSettings scenes,
        /// the High world scene when <paramref name="worldHigh"/>, region scenes from -regions / -regionsFile (ADR 0229),
        /// minus the generated world with -noWorld. Returns 0 or the exit code of the failure (already logged).</summary>
        static int ComposeBuildScenes(bool worldHigh, out System.Collections.Generic.List<string> scenes)
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            // Content tiers (ADR 0012): the High world scene ships only when asked for (Android: -worldHigh; Windows: unless
            // -worldLow, ADR 0261); the default APK carries the Low/Medium content only.
            const string worldHighScene = "Assets/_Generated/World/bialystok-industrial-c/WorldC_High.unity";
            if (worldHigh)
            {
                if (File.Exists(Path.Combine(EditorTools.ProjectRoot, worldHighScene))) scenes.Add(worldHighScene);
                else Debug.LogWarning("[BUILD] -worldHigh: " + worldHighScene + " missing (scripts/import-region.ps1)");
            }
            // Region scenes for this build only (ADR 0229): -regions / -regionsFile, composed in memory; EditorBuildSettings
            // (git) stays Boot + DrivingLab + WorldC. No argument = the list above unchanged.
            if (!RegionBuildList.AppendFromCommandLine(scenes, worldHigh, out string regionError))
            {
                Debug.LogError("BUILD_RESULT: Failed (-regions: " + regionError + ")");
                return 4;
            }
            // Measurement only (APK world share, gate 3 E6): -noWorld drops the generated world scenes, so
            // APK(default) - APK(-noWorld) = bytes the world content costs in the APK after LZ4HC.
            if (EditorTools.HasArg("-noWorld"))
                scenes.RemoveAll(s => s.StartsWith("Assets/_Generated/World/"));
            if (scenes.Count == 0)
            {
                Debug.LogError("BUILD_RESULT: Failed (no scenes in build settings)");
                return 3;
            }
            return 0;
        }

        /// <summary>
        /// Windows x64 player (ADR 0260 / 0261): same scene composition as the APK (-regions, -regionsFile,
        /// -regionsAllowMissing, -noWorld), vehicle audio import and content report. PC content = High: the High world
        /// scenes and the High vehicle material sets ship unless -worldLow. Nothing is saved to ProjectSettings.
        /// </summary>
        public static int BuildWindows(string outputPath, bool development)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Debug.LogError("BUILD_RESULT: Failed (cannot switch to StandaloneWindows64; start Unity with -buildTarget Win64)");
                return 2;
            }

            bool audio = Game.Editor.Audio.VehicleAudioImporter.ImportIfNeeded();
            Debug.Log(audio ? "[BUILD] vehicle audio library present" : "[BUILD] WARNING: no vehicle audio (art-source/audio/generated missing) - the player will be silent");

            bool worldHigh = !EditorTools.HasArg("-worldLow");
            int sceneExit = ComposeBuildScenes(worldHigh, out var scenes);
            if (sceneExit != 0) return sceneExit;

            string buildDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            Directory.CreateDirectory(buildDir);
            string snapshot = Path.Combine(buildDir, NavigationSnapshotDirectory);
            // A new build report can omit required assets or list fewer regions.
            // Clear the previous snapshot before the player output can change.
            if (Directory.Exists(snapshot))
            {
                if ((File.GetAttributes(snapshot) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"ODbL snapshot directory is a reparse point: {snapshot}");
                Directory.Delete(snapshot, recursive: true);
            }
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.DetailedBuildReport |
                          (development ? BuildOptions.Development : BuildOptions.CompressWithLz4HC),
            };

            Debug.Log($"[BUILD] Windows x64 → {outputPath} (development={development}, worldHigh={worldHigh}) scenes=[{string.Join(", ", scenes)}]");
            // BuildInfoWriter sets the Android versionCode on every player build; restore it so ProjectSettings.asset stays clean.
            int savedVersionCode = PlayerSettings.Android.bundleVersionCode;
            BuildReport report;
            ShaderVariantStripper.Enabled = !EditorTools.HasArg("-noShaderStrip");
            bool movedHigh = !worldHigh && HideHighTiers();
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                if (movedHigh) RestoreHighTiers();
                PlayerSettings.Android.bundleVersionCode = savedVersionCode;
                AssetDatabase.SaveAssets();
            }
            var s = report.summary;
            WriteContentReport(report, outputPath);
            bool ok = s.result == BuildResult.Succeeded;
            if (ok) SaveNavigationAssets(report, snapshot, Path.GetFileNameWithoutExtension(outputPath) + "_Data");
            Debug.Log($"BUILD_RESULT: {s.result} errors={s.totalErrors} warnings={s.totalWarnings} " +
                      $"size={s.totalSize} time={s.totalTime.TotalSeconds:F0}s output={s.outputPath}");
            if (!ok)
            {
                foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        Debug.Log($"BUILD_ERROR: {m.content}");
            }
            return ok ? 0 : 1;
        }

        // Capture the imported bytes of the TextAssets listed in this player's build report.
        // The packager must not export navigation or notices from a later checkout.
        static void SaveNavigationAssets(BuildReport report, string destination, string dataDirName)
        {
            const string ui = "Assets/_Project/UI/Resources/";
            const string nav = ui + "CabDisplay/Nav/";
            const string stream = "Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/";
            var required = new[]
            {
                ui + "About/attributions.txt",
                ui + "About/gltfast-apache-license.txt",
                ui + "Fonts/Inter-OFL.txt",
                "Assets/_Project/Gameplay/Resources/Nav/nav_trips.json",
                "Assets/_Project/Gameplay/Resources/Regions/region_catalog.json",
                stream + "route_links.json",
                stream + "tile_graph.json",
            };
            var packed = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath)
                .Where(path => !string.IsNullOrEmpty(path)).ToHashSet(StringComparer.Ordinal);
            var missing = required.Where(path => !packed.Contains(path)).ToArray();
            var navigation = packed.Where(path => path.StartsWith(nav, StringComparison.Ordinal)
                && path.EndsWith(".bytes", StringComparison.Ordinal)).ToArray();
            if (missing.Length > 0 || navigation.Length == 0)
            {
                Debug.LogWarning($"[BUILD] No ODbL snapshot: {navigation.Length} navigation assets; missing {string.Join(", ", missing)}");
                return;
            }
            foreach (string path in required.Concat(navigation))
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                string target = Path.Combine(destination, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, asset.bytes);
            }
            // Publish the binding last, after all assets have been written.
            File.WriteAllText(Path.Combine(destination, NavigationSnapshotPlayerHash),
                PlayerContentSha256(Path.GetDirectoryName(destination), dataDirName), Encoding.ASCII);
            Debug.Log($"[BUILD] ODbL snapshot: {navigation.Length} navigation assets and {required.Length} text assets");
        }

        // Same manifest as scripts/postbuild-windows.py (ADR 0276).
        static string PlayerContentSha256(string buildDir, string dataDirName)
        {
            string dataDir = Path.Combine(buildDir, dataDirName);
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = false,
                AttributesToSkip = FileAttributes.ReparsePoint,
            };
            var files = Directory.EnumerateFiles(dataDir, "*", options)
                .Select(path => (Full: path, Relative: Path.GetRelativePath(buildDir, path).Replace('\\', '/')))
                .Where(file => !file.Relative.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase) &&
                    !Path.GetDirectoryName(file.Relative).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        .Any(part => part.EndsWith("_DoNotShip", StringComparison.Ordinal) ||
                                     part.EndsWith("_ButDontShipItWithYourGame", StringComparison.Ordinal)))
                .OrderBy(file => HashHex(Encoding.UTF8.GetBytes(file.Relative)), StringComparer.Ordinal);

            using var sha = SHA256.Create();
            var manifest = new StringBuilder();
            foreach (var file in files)
            {
                using var input = File.OpenRead(file.Full);
                manifest.Append(HashHex(sha.ComputeHash(input))).Append("  ").Append(file.Relative).Append('\n');
            }
            if (manifest.Length == 0)
                throw new IOException($"No player data found in {dataDir}");
            return HashHex(sha.ComputeHash(Encoding.UTF8.GetBytes(manifest.ToString())));
        }

        static string HashHex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

        // High material sets of the vehicles: loaded by tier with Resources.Load, so every tier's textures ship unless hidden.
        static readonly string[] HighSets =
        {
            "Assets/_Generated/Truck/Resources/TRAKT/TruckMaterials_High.asset",
            "Assets/_Generated/Trailer/Resources/TRAILER/TrailerMaterials_High.asset",
        };
        const string HiddenDir = "Assets/_Generated/ExcludedFromLowApk";

        static string HiddenPath(string set) => HiddenDir + "/" + Path.GetFileName(set);

        /// <summary>Moves the High vehicle material sets out of Resources for one build; undone by <see cref="RestoreHighTiers"/>.</summary>
        static bool HideHighTiers()
        {
            RestoreHighTiers();   // leftovers of a crashed build
            bool any = false;
            foreach (var set in HighSets)
            {
                if (!File.Exists(Path.Combine(EditorTools.ProjectRoot, set))) continue;
                if (!AssetDatabase.IsValidFolder(HiddenDir)) AssetDatabase.CreateFolder("Assets/_Generated", "ExcludedFromLowApk");
                string err = AssetDatabase.MoveAsset(set, HiddenPath(set));
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[BUILD] cannot hide " + set + ": " + err);
                else any = true;
            }
            if (any) Debug.Log("[BUILD] default APK: High truck + trailer material sets excluded (use -worldHigh to ship them)");
            return any;
        }

        static void RestoreHighTiers()
        {
            foreach (var set in HighSets)
            {
                if (!File.Exists(Path.Combine(EditorTools.ProjectRoot, HiddenPath(set)))) continue;
                string err = AssetDatabase.MoveAsset(HiddenPath(set), set);
                if (!string.IsNullOrEmpty(err)) Debug.LogError("[BUILD] cannot restore " + set + ": " + err);
            }
            if (AssetDatabase.IsValidFolder(HiddenDir)) AssetDatabase.DeleteAsset(HiddenDir);
        }

        /// <summary>Packed size per asset type and for the generated world (build report) → log + JSON next to the APK.</summary>
        static void WriteContentReport(BuildReport report, string outputPath)
        {
            try
            {
                var byType = new System.Collections.Generic.Dictionary<string, ulong>();
                ulong world = 0, worldMeshes = 0;
                foreach (var pa in report.packedAssets)
                foreach (var c in pa.contents)
                {
                    string t = c.type != null ? c.type.Name : "?";
                    byType.TryGetValue(t, out ulong v);
                    byType[t] = v + c.packedSize;
                    if (c.sourceAssetPath != null && c.sourceAssetPath.StartsWith("Assets/_Generated/World/"))
                    {
                        world += c.packedSize;
                        var parts = c.sourceAssetPath.Split('/');
                        string key = "world/" + (parts.Length > 5 ? parts[4] + (parts.Length > 6 ? "/" + parts[5] : "") : parts[parts.Length - 1]);
                        byType.TryGetValue(key, out ulong wv);
                        byType[key] = wv + c.packedSize;
                        if (t == "Mesh") worldMeshes += c.packedSize;
                    }
                }
                var top = byType.OrderByDescending(k => k.Value).Take(16).Select(k => $"{k.Key} {k.Value / 1048576.0:F1}");
                Debug.Log($"BUILD_CONTENT: world={world / 1048576.0:F1} MB (meshes {worldMeshes / 1048576.0:F1} MB, uncompressed) by type: {string.Join(", ", top)}");
                const string nl = "\n";
                var json = "{" + nl + "  \"world_bytes\": " + world + "," + nl + "  \"world_mesh_bytes\": " + worldMeshes + "," + nl +
                           "  \"by_type\": {" + nl +
                           string.Join("," + nl, byType.OrderByDescending(k => k.Value).Select(k => $"    \"{k.Key}\": {k.Value}")) + nl + "  }" + nl + "}" + nl;
                File.WriteAllText(Path.ChangeExtension(outputPath, ".content.json"), json);

                // APK audit (docs/PERFORMANCE_BUDGETS.md): top 30 packed assets and shader variant counts.
                var all = new System.Collections.Generic.List<(string path, string type, ulong size)>();
                foreach (var pa in report.packedAssets)
                foreach (var c in pa.contents)
                    all.Add((c.sourceAssetPath ?? "(builtin)", c.type != null ? c.type.Name : "?", c.packedSize));
                var sb = new System.Text.StringBuilder("BUILD_TOP30 (packed MB, type, asset):" + nl);
                foreach (var a in all.OrderByDescending(x => x.size).Take(30))
                    sb.Append($"  {a.size / 1048576.0:F2}\t{a.type}\t{a.path}{nl}");
                Debug.Log(sb.ToString());
                Debug.Log("BUILD_SHADER_VARIANTS: " + ShaderVariantCounter.Summary());
                File.WriteAllText(Path.ChangeExtension(outputPath, ".top.txt"), sb + "SHADER_VARIANTS " + ShaderVariantCounter.Summary() + nl);
                File.WriteAllText(Path.ChangeExtension(outputPath, ".variants.txt"), ShaderVariantCounter.Full() + nl);
            }
            catch (Exception e) { Debug.LogWarning("[BUILD] content report failed: " + e.Message); }
        }
    }
}
