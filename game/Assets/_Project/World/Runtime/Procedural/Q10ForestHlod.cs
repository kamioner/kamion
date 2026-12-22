using System;
using System.Collections.Generic;
using System.IO;
using Game.Rendering;
using Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        public int Q10ForestHlodCells, Q10ForestHlodGroups, Q10ForestHlodTrees;

        Mesh BuildHlodMesh(string name, Q10ForestHlodMath.SubMeshData data)
        {
            int vc = data.VertexCount;
            var verts = new Vector3[vc];
            var norms = new Vector3[vc];
            var uvs = new Vector2[vc];
            for (int i = 0; i < vc; i++)
            {
                int o = i * 3;
                verts[i] = new Vector3(data.Verts[o], data.Verts[o + 1], data.Verts[o + 2]);
                norms[i] = new Vector3(data.Normals[o], data.Normals[o + 1], data.Normals[o + 2]);
                uvs[i] = new Vector2(data.Uvs[i * 2], data.Uvs[i * 2 + 1]);
            }
            var mesh = Own(new Mesh { name = name });
            if (vc > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            bool hasCanopy = data.CanopyTris.Count > 0;
            bool hasWalls = data.WallTris.Count > 0;
            mesh.subMeshCount = (hasCanopy ? 1 : 0) + (hasWalls ? 1 : 0);
            int sub = 0;
            if (hasCanopy) mesh.SetTriangles(data.CanopyTris, sub++);
            if (hasWalls) mesh.SetTriangles(data.WallTris, sub);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Loads the shared forest_canopy_mixed / forest_edge_mixed textures (ref-counted via Q10ForestHold)
        // and builds WorldInstanceSet.hlods + hlodGroups using the exact same material naming contract as
        // regular tiles (M_forest_canopy_* -> ForestFastPath, M_forest_edge_* -> WorldInstances.IsFoliage).
        IEnumerable<int> Q10ForestHlodBuildSteps(WorldInstanceSet lib, Q10ForestHlodMath.Layout layout,
            Action<WorldInstanceSet> done)
        {
            Q10ForestHlodCells = Q10ForestHlodGroups = Q10ForestHlodTrees = 0;
            if (layout == null || layout.Cells.Count == 0)
            {
                done(null);
                yield break;
            }

            Texture2D canopyTex = null, edgeTex = null, edgeNorm = null;
            string[] CanopyPaths() => new[]
            {
                Path.Combine(Vegetation, "forest_canopy_mixed.png"),
                Path.Combine(Application.streamingAssetsPath, "KTLVegetation", "forest_canopy_mixed.png"),
            };
            string[] EdgePaths() => new[]
            {
                Path.Combine(Vegetation, "forest_edge_mixed.png"),
                Path.Combine(Application.streamingAssetsPath, "KTLVegetation", "forest_edge_mixed.png"),
            };
            string[] EdgeNormPaths() => new[]
            {
                Path.Combine(Vegetation, "forest_edge_mixed_n.png"),
                Path.Combine(Application.streamingAssetsPath, "KTLVegetation", "forest_edge_mixed_n.png"),
            };

            IEnumerable<int> TryLoadTexture(string key, string resource, string[] paths, Action<Texture2D> setTex, bool logMissing)
            {
                var it = Q10ForestTextureSteps(key, resource, paths, setTex).GetEnumerator();
                try
                {
                    while (true)
                    {
                        bool more;
                        try { more = it.MoveNext(); }
                        catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException)
                        {
                            if (logMissing)
                                Debug.LogWarning("[KTL HLOD] Missing forest HLOD texture, keeping individual trees: " + ex.Message);
                            yield break;
                        }
                        if (!more) yield break;
                        yield return it.Current;
                    }
                }
                finally { it.Dispose(); }
            }

            foreach (var _ in TryLoadTexture("hlod_canopy", "forest_canopy_mixed", CanopyPaths(),
                t => canopyTex = t, true))
                yield return 0;
            if (!canopyTex)
            {
                done(null);
                yield break;
            }
            yield return 0;
            foreach (var _ in TryLoadTexture("hlod_edge", "forest_edge_mixed", EdgePaths(),
                t => edgeTex = t, true))
                yield return 0;
            if (!edgeTex)
            {
                Q10ForestRelease("hlod_canopy");
                done(null);
                yield break;
            }
            yield return 0;
            foreach (var _ in TryLoadTexture("hlod_edge_n", "forest_edge_mixed_n", EdgeNormPaths(),
                t => edgeNorm = t, false))
                yield return 0;
            yield return 0;

            var hold = gameObject.AddComponent<Q10ForestHold>();
            hold.keys = edgeNorm ? new[] { "hlod_canopy", "hlod_edge", "hlod_edge_n" }
                : new[] { "hlod_canopy", "hlod_edge" };

            int mat0 = lib.materials.Length;
            Array.Resize(ref lib.materials, mat0 + 2);

            // Canopy: opaque URP Lit named M_forest_canopy_* so ForestFastPath swaps to Kamion/Forest Canopy on Low.
            var canopyMat = Surface("M_forest_canopy_mixed", Color.white);
            canopyMat.mainTexture = canopyTex;
            canopyMat.SetFloat("_Smoothness", 0.05f);
            canopyMat.SetFloat("_Cull", 2f);
            lib.materials[mat0] = canopyMat;

            // Edge walls: Kamion/Vegetation (_HLOD_EDGE) when available, else URP Lit alpha-clip fallback.
            // Named M_forest_edge_* so WorldInstances.IsFoliage recognizes it automatically.
            var qp = QualityProfile.Load();
            var vegShader = qp != null && qp.foliageMaterial != null ? qp.foliageMaterial.shader : Shader.Find("Kamion/Vegetation");
            Material edgeMat;
            if (vegShader != null && vegShader.isSupported)
            {
                edgeMat = Own(new Material(vegShader)
                {
                    name = "M_forest_edge_mixed",
                    enableInstancing = true,
                    renderQueue = 2450
                });
                edgeMat.SetTexture("_BaseMap", edgeTex);
                edgeMat.SetColor("_BaseColor", Color.white);
                edgeMat.SetFloat("_Cutoff", 0.5f);
                edgeMat.SetFloat("_Cull", 0f);
                edgeMat.SetFloat("_AlphaToMask", 1f);
                edgeMat.SetVector("_Impostor", new Vector4(6f, 0.6f, 0.35f, 0f));
                if (edgeNorm != null) edgeMat.SetTexture("_NormalOcc", edgeNorm);
                edgeMat.EnableKeyword("_HLOD_EDGE");
                edgeMat.EnableKeyword("_ALPHATEST_ON");
            }
            else
            {
                edgeMat = Surface("M_forest_edge_mixed", Color.white);
                edgeMat.mainTexture = edgeTex;
                edgeMat.SetFloat("_Cull", 0f);
                edgeMat.SetFloat("_AlphaClip", 1f);
                edgeMat.SetFloat("_Cutoff", 0.5f);
                edgeMat.SetFloat("_Smoothness", 0.05f);
                edgeMat.EnableKeyword("_ALPHATEST_ON");
                edgeMat.renderQueue = 2450;
            }
            lib.materials[mat0 + 1] = edgeMat;
            yield return 0;

            var hlods = new WorldInstanceSet.Hlod[layout.Cells.Count];
            for (int i = 0; i < layout.Cells.Count; i++)
            {
                var c = layout.Cells[i];
                var mesh = BuildHlodMesh("forest_hlod_" + c.Id, c.Data);
                int start = c.Data.CanopyTris.Count > 0 ? mat0 : mat0 + 1;
                hlods[i] = new WorldInstanceSet.Hlod
                {
                    id = c.Id,
                    mesh = mesh,
                    materialStart = start,
                    trees = c.Trees,
                    group = c.GroupSlot
                };
                if ((i & 7) == 7) yield return 0;
            }

            var groups = new WorldInstanceSet.HlodGroup[layout.Groups.Count];
            for (int g = 0; g < layout.Groups.Count; g++)
            {
                var grp = layout.Groups[g];
                var mesh = BuildHlodMesh("forest_hlod_chunk_" + grp.Id, grp.Data);
                int start = grp.Data.CanopyTris.Count > 0 ? mat0 : mat0 + 1;
                groups[g] = new WorldInstanceSet.HlodGroup
                {
                    id = grp.Id,
                    mesh = mesh,
                    materialStart = start
                };
                yield return 0;
            }

            var canopySet = Own(ScriptableObject.CreateInstance<WorldInstanceSet>());
            canopySet.hlods = hlods;
            canopySet.hlodGroups = groups;
            Q10ForestHlodCells = hlods.Length;
            Q10ForestHlodGroups = groups.Length;
            Q10ForestHlodTrees = layout.TotalTreesReplaced;
            done(canopySet);
        }
    }
}
