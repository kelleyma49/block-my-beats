using System.Collections.Generic;
using UnityEngine;
using Lumines.Core;
using Lumines.Visualizer;

namespace Lumines.Skins
{
    /// <summary>
    /// Instantiates replaceable per-level block prefabs from the active BlockSkinSet,
    /// attaching procedural special-block emblems and ice shells when not already baked into the prefab.
    /// </summary>
    public class BlockFactory
    {
        private readonly Dictionary<ProceduralMeshBuilder.BlockShapeStyle, Mesh> _cachedBlockMeshes = new();
        private readonly Dictionary<SpecialBlockType, Mesh> _cachedEmblemMeshes = new();
        private Mesh _cachedIceShellMesh;
        private Mesh _cachedMatchFrameMesh;

        public BlockVisualView CreateBlockVisual(BlockCell cell, BlockSkinSet skin, Transform parent)
        {
            GameObject instance = null;
            GameObject prefab = skin != null ? skin.ResolvePrefab(cell.Color, cell.Special) : null;

            if (prefab != null)
            {
                instance = Object.Instantiate(prefab, parent);
            }
            else
            {
                instance = BuildRuntimeFallbackBlock(cell, skin, parent);
            }

            instance.name = $"Block_{cell.Id}_{cell.Color}_{cell.Special}";

            var view = instance.GetComponent<BlockVisualView>();
            if (view == null) view = instance.AddComponent<BlockVisualView>();

            // Ensure special emblem exists on blocks with special abilities (unless custom prefab already provides one)
            if (cell.Special != SpecialBlockType.Normal && cell.Special != SpecialBlockType.LockedIce && view.EmblemTransform == null)
            {
                AttachSpecialEmblem(view, cell.Special);
            }

            // Ensure LockedIce translucent cage exists
            if (cell.Special == SpecialBlockType.LockedIce && view.IceShellObject == null)
            {
                AttachIceShell(view);
            }

            // Ensure match highlight frame exists
            if (view.MatchGlowFrame == null)
            {
                AttachMatchFrame(view);
            }

            view.Initialize(cell, skin);
            return view;
        }

        private GameObject BuildRuntimeFallbackBlock(BlockCell cell, BlockSkinSet skin, Transform parent)
        {
            var root = new GameObject("RuntimeBlock");
            root.transform.SetParent(parent, false);

            var mf = root.AddComponent<MeshFilter>();
            var mr = root.AddComponent<MeshRenderer>();

            var style = skin != null ? skin.FallbackShapeStyle : ProceduralMeshBuilder.BlockShapeStyle.BeveledCube;
            mf.sharedMesh = GetOrBuildBlockMesh(style);

            Color col = skin != null ? skin.ResolveBaseColor(cell.Color) : Color.cyan;
            float metallic = skin != null ? skin.Metallic : 0.3f;
            float smoothness = skin != null ? skin.Smoothness : 0.8f;
            mr.sharedMaterial = MaterialHelper.CreateLitMaterial(col, col * 0.4f, metallic, smoothness);

            var view = root.AddComponent<BlockVisualView>();
            view.BodyRenderer = mr;
            return root;
        }

        private void AttachSpecialEmblem(BlockVisualView view, SpecialBlockType special)
        {
            var go = new GameObject($"Emblem_{special}");
            go.transform.SetParent(view.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.37f);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = GetOrBuildEmblemMesh(special);

            Color accent = BlockVisualView.GetSpecialAccentColor(special);
            mr.sharedMaterial = MaterialHelper.CreateLitMaterial(accent, accent * 1.8f, 0.1f, 0.9f, special == SpecialBlockType.Ghost);

            view.EmblemTransform = go.transform;
            view.EmblemRenderer = mr;
        }

        private void AttachIceShell(BlockVisualView view)
        {
            var go = new GameObject("IceShell");
            go.transform.SetParent(view.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = new Vector3(1.06f, 1.06f, 1.12f);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            if (_cachedIceShellMesh == null)
                _cachedIceShellMesh = ProceduralMeshBuilder.BuildBeveledBox(0.94f, 0.94f, 0.72f, 0.16f, "IceShellMesh");
            mf.sharedMesh = _cachedIceShellMesh;

            mr.sharedMaterial = MaterialHelper.CreateLitMaterial(
                new Color(0.68f, 0.95f, 1.0f, 0.44f),
                new Color(0.28f, 0.85f, 1.0f, 1f) * 0.9f,
                0.05f, 0.98f, transparent: true, name: "IceShellMat");

            view.IceShellObject = go;
            view.IceShellRenderer = mr;
        }

        private void AttachMatchFrame(BlockVisualView view)
        {
            var go = new GameObject("MatchGlowFrame");
            go.transform.SetParent(view.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.35f);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            if (_cachedMatchFrameMesh == null)
                _cachedMatchFrameMesh = ProceduralMeshBuilder.BuildTorus(0.42f, 0.045f, 4, 8, "MatchRingMesh");
            mf.sharedMesh = _cachedMatchFrameMesh;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            mr.sharedMaterial = MaterialHelper.CreateUnlitMaterial(new Color(1f, 1f, 0.85f, 0.8f), transparent: true, name: "MatchFrameMat");
            go.SetActive(false);

            view.MatchGlowFrame = go;
            view.MatchGlowRenderer = mr;
        }

        private Mesh GetOrBuildBlockMesh(ProceduralMeshBuilder.BlockShapeStyle style)
        {
            if (!_cachedBlockMeshes.TryGetValue(style, out var mesh) || mesh == null)
            {
                mesh = ProceduralMeshBuilder.BuildBlockMesh(style);
                _cachedBlockMeshes[style] = mesh;
            }
            return mesh;
        }

        private Mesh GetOrBuildEmblemMesh(SpecialBlockType special)
        {
            if (!_cachedEmblemMeshes.TryGetValue(special, out var mesh) || mesh == null)
            {
                mesh = special switch
                {
                    SpecialBlockType.Chain => ProceduralMeshBuilder.BuildOctahedron(0.22f, 0.22f, 0.16f, "Emblem_Chain"),
                    SpecialBlockType.Freeze => ProceduralMeshBuilder.BuildStarEmblem(6, 0.27f, 0.10f, 0.12f, "Emblem_Freeze"),
                    SpecialBlockType.Overdrive => ProceduralMeshBuilder.BuildArrowEmblem(0.27f, 0.12f, "Emblem_Overdrive"),
                    SpecialBlockType.Reverse => ProceduralMeshBuilder.BuildTorus(0.22f, 0.06f, 16, 10, "Emblem_Reverse"),
                    SpecialBlockType.Bomb => ProceduralMeshBuilder.BuildIcosphere(0.22f, 1, true, "Emblem_Bomb"),
                    SpecialBlockType.ColorDrain => ProceduralMeshBuilder.BuildTorus(0.25f, 0.055f, 24, 10, "Emblem_EMP"),
                    SpecialBlockType.Drill => ProceduralMeshBuilder.BuildCone(0.23f, 0.44f, 8, true, "Emblem_Drill"),
                    SpecialBlockType.Chameleon => ProceduralMeshBuilder.BuildStarEmblem(4, 0.26f, 0.12f, 0.14f, "Emblem_Chameleon"),
                    SpecialBlockType.Paint => ProceduralMeshBuilder.BuildOctahedron(0.20f, 0.27f, 0.16f, "Emblem_Paint"),
                    SpecialBlockType.Magnet => ProceduralMeshBuilder.BuildTorus(0.21f, 0.07f, 12, 8, "Emblem_Magnet"),
                    SpecialBlockType.HeavyStone => ProceduralMeshBuilder.BuildStarEmblem(4, 0.26f, 0.20f, 0.10f, "Emblem_Stone"),
                    SpecialBlockType.Ghost => ProceduralMeshBuilder.BuildTorus(0.23f, 0.04f, 20, 8, "Emblem_Ghost"),
                    _ => ProceduralMeshBuilder.BuildOctahedron(0.18f, 0.18f, 0.14f, "Emblem_Default")
                };
                _cachedEmblemMeshes[special] = mesh;
            }
            return mesh;
        }
    }
}
