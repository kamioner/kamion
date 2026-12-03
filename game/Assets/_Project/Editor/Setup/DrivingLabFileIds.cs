using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Editor.Setup
{
    // Unity regenerates scene anchors for new objects, and prefab overwrite matches objects by name.
    // The lab builds fresh hierarchies. Keep the saved anchors by matching each object's hierarchy path
    // and component type, including same-name siblings and repeated component types.
    internal static class DrivingLabFileIds
    {
        static readonly Regex Header = new Regex(@"^--- !u!(\d+) &(-?\d+)( stripped)?(?=\r?$)", RegexOptions.Multiline);
        static readonly Regex LocalReference = new Regex(@"\{fileID: (-?\d+)\}");
        static readonly Regex PrefabInstance = new Regex(@"^  m_PrefabInstance: \{fileID: (-?\d+)\}", RegexOptions.Multiline);
        static readonly Regex PrefabSource = new Regex(@"^  m_CorrespondingSourceObject: (\{[^\r\n]+\})", RegexOptions.Multiline);

        internal sealed class Snapshot
        {
            internal string Text;
            internal Dictionary<long, string> Keys;
        }

        internal static Snapshot CaptureScene(string path)
        {
            var absolute = AbsolutePath(path);
            if (!File.Exists(absolute)) return null;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return Capture(path, scene.GetRootGameObjects(), sceneObjects: true);
        }

        internal static void SaveScene(Scene scene, string path, Snapshot prior)
        {
            try
            {
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new IOException("Could not save " + path);
                if (prior == null) return;

                var current = Capture(path, scene.GetRootGameObjects(), sceneObjects: true);
                string stable = RestoreIds(prior, current);
                if (stable == current.Text) return;

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                ReplaceAssetText(path, stable);
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
            catch
            {
                if (prior != null)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    ReplaceAssetText(path, prior.Text);
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                }
                throw;
            }
        }

        internal static GameObject SavePrefab(GameObject root, string path)
        {
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var prior = original == null ? null : Capture(path, new[] { original }, sceneObjects: false);
            try
            {
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (saved == null) throw new IOException("Could not save " + path);
                if (prior == null) return saved;

                var current = Capture(path, new[] { saved }, sceneObjects: false);
                string stable = RestoreIds(prior, current);
                if (stable == current.Text) return saved;

                ReplaceAssetText(path, stable);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            catch
            {
                if (prior != null) ReplaceAssetText(path, prior.Text);
                throw;
            }
        }

        static string AbsolutePath(string path) => Path.Combine(Game.Editor.Build.EditorTools.ProjectRoot, path);

        static void ReplaceAssetText(string path, string content)
        {
            string staging = AbsolutePath(FileUtil.GetUniqueTempPathInProject());
            try
            {
                File.WriteAllText(staging, content);
                File.Replace(staging, AbsolutePath(path), null);
            }
            finally
            {
                File.Delete(staging);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        static Snapshot Capture(string path, GameObject[] roots, bool sceneObjects)
        {
            var objects = new Dictionary<Object, string>();
            Collect(roots.Select(root => root.transform), "", objects, sceneObjects);
            var keys = new Dictionary<long, string>();
            if (sceneObjects)
            {
                var items = objects.Keys.ToArray();
                var ids = new GlobalObjectId[items.Length];
                GlobalObjectId.GetGlobalObjectIdsSlow(items, ids);
                for (int i = 0; i < items.Length; i++)
                {
                    long id = unchecked((long)(items[i] is GameObject go && PrefabUtility.IsAnyPrefabInstanceRoot(go)
                        ? ids[i].targetPrefabId : ids[i].targetObjectId));
                    if (id != 0) keys.Add(id, objects[items[i]]);
                }
            }
            else
            {
                foreach (var item in objects)
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(item.Key, out _, out long id))
                        keys.Add(id, item.Value);
            }
            return new Snapshot { Text = File.ReadAllText(AbsolutePath(path)), Keys = keys };
        }

        static void Collect(IEnumerable<Transform> siblings, string parent, Dictionary<Object, string> objects, bool sceneObjects)
        {
            var names = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var transform in siblings)
            {
                var go = transform.gameObject;
                names.TryGetValue(go.name, out int occurrence);
                names[go.name] = occurrence + 1;
                string path = FormattableString.Invariant($"{parent}/{go.name.Length}:{go.name}[{occurrence}]");
                if (sceneObjects && PrefabUtility.IsAnyPrefabInstanceRoot(go))
                    objects.Add(go, path + "/PrefabInstance");
                else if (!sceneObjects || PrefabUtility.GetCorrespondingObjectFromSource(go) == null)
                    objects.Add(go, path + "/GameObject");

                var types = new Dictionary<Type, int>();
                foreach (var component in go.GetComponents<Component>())
                {
                    if (component == null || (sceneObjects && PrefabUtility.GetCorrespondingObjectFromSource(component) != null))
                        continue;
                    var type = component.GetType();
                    types.TryGetValue(type, out int index);
                    types[type] = index + 1;
                    objects.Add(component, FormattableString.Invariant($"{path}/{type.FullName}[{index}]"));
                }
                Collect(transform.Cast<Transform>(), path, objects, sceneObjects);
            }
        }

        // Unity's text serialization uses one document per object. Only rewrite local PPtrs:
        // GUID-qualified references in prefab overrides and references to other assets remain intact.
        static string RestoreIds(Snapshot previous, Snapshot generated)
        {
            if (previous.Text == generated.Text) return previous.Text;

            var oldDocuments = ReadDocuments(previous, allowMissingObjects: true);
            var newDocuments = ReadDocuments(generated);
            var oldByKey = oldDocuments.ToDictionary(doc => doc.Key, StringComparer.Ordinal);
            var reserved = new HashSet<long>(oldDocuments.Select(doc => doc.Id));
            var remapped = new Dictionary<long, long>();
            var byId = new Dictionary<long, Document>();
            foreach (var doc in newDocuments)
            {
                long id = doc.Id;
                if (oldByKey.TryGetValue(doc.Key, out var old))
                    id = old.Id;
                else
                    while (!reserved.Add(id)) id--;
                remapped.Add(doc.Id, id);
                byId.Add(id, doc);
            }

            var text = new StringBuilder(generated.Text.Substring(0, newDocuments[0].Offset));
            // Keep the former serialization order for surviving objects.
            var order = oldDocuments.Select(doc => doc.Id).Concat(newDocuments.Select(doc => remapped[doc.Id]))
                .Distinct().Where(id => id != long.MaxValue).Append(long.MaxValue);
            foreach (long id in order)
            {
                if (!byId.TryGetValue(id, out var doc)) continue;
                text.Append("--- !u!").Append(doc.Class).Append(" &").Append(id.ToString(CultureInfo.InvariantCulture));
                if (doc.Stripped) text.Append(" stripped");
                text.Append(LocalReference.Replace(doc.Body, match =>
                {
                    long reference = ParseId(match.Groups[1].Value);
                    return remapped.TryGetValue(reference, out long target)
                        ? FormattableString.Invariant($"{{fileID: {target}}}") : match.Value;
                }));
            }

            return text.ToString();
        }

        sealed class Document
        {
            internal long Id;
            internal string Class, Key, Body;
            internal int Offset;
            internal bool Stripped;
        }

        static List<Document> ReadDocuments(Snapshot snapshot, bool allowMissingObjects = false)
        {
            var headers = Header.Matches(snapshot.Text);
            if (headers.Count == 0) throw new InvalidDataException("DrivingLab requires Unity text serialization.");

            var docs = new List<Document>(headers.Count);
            for (int i = 0; i < headers.Count; i++)
            {
                var header = headers[i];
                long id = ParseId(header.Groups[2].Value);
                string type = header.Groups[1].Value;
                int start = header.Index + header.Length;
                int end = i + 1 < headers.Count ? headers[i + 1].Index : snapshot.Text.Length;
                string body = snapshot.Text.Substring(start, end - start);
                bool stripped = header.Groups[3].Success;
                string key;
                if (stripped)
                {
                    var instance = PrefabInstance.Match(body);
                    var source = PrefabSource.Match(body);
                    if (!instance.Success || !source.Success)
                        throw new InvalidDataException("Invalid stripped DrivingLab prefab object.");
                    if (!snapshot.Keys.TryGetValue(ParseId(instance.Groups[1].Value), out var instanceKey))
                    {
                        if (!allowMissingObjects)
                            throw new InvalidDataException("Missing identity for a stripped DrivingLab prefab object.");
                        instanceKey = "MissingPrefab/" + instance.Groups[1].Value;
                    }
                    key = instanceKey + "/" + type + "/" + source.Groups[1].Value;
                }
                else if (snapshot.Keys.TryGetValue(id, out var hierarchy))
                {
                    key = type + "/" + hierarchy;
                }
                else
                {
                    // Scene settings and SceneRoots have engine-owned anchors.
                    if (type == "29" || type == "104" || type == "157" || type == "196" || type == "1660057539")
                        key = type;
                    else if (allowMissingObjects)
                        key = type + "/MissingObject/" + header.Groups[2].Value;
                    else
                        throw new InvalidDataException("Missing DrivingLab hierarchy identity for " + type + " &" + id);
                }
                docs.Add(new Document { Id = id, Class = type, Key = key, Body = body, Offset = header.Index, Stripped = stripped });
            }
            return docs;
        }

        static long ParseId(string id) => long.Parse(id, CultureInfo.InvariantCulture);
    }
}
