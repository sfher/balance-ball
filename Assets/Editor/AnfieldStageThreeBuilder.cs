using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BalanceBall.EditorTools
{
    public static class AnfieldStageThreeBuilder
    {
        const string ScenePath = "Assets/Scenes/L003_SpiralRuins.unity";
        const string RootName = "Anfield - stadium tour";

        [MenuItem("Balance Ball/Anfield/Build Stage 3 (Maze and Course)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before dressing L003.");
            for (var i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save current scenes before dressing L003.");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var level = roots.Select(root => root.GetComponent<WhiteboxLevel>()).Single(candidate => candidate);
            var root = roots.SingleOrDefault(candidate => candidate.name == RootName) ?? new GameObject(RootName);
            var objects = roots.Where(go => go != root).SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .Where(t => !AnfieldDress.Generated(t)).ToArray();
            var art = new AnfieldDress(root.transform, objects, level.spiralRuins.liftHatch.transform);
            foreach (var t in objects)
                if (t.root.name == "Spiral Stadium" || t.name == "Striped turf and markings" ||
                    t.name == "Trimmed catwalks, guardrails and cable anchors")
                    art.Hide(t);

            Physics.SyncTransforms();
            AnfieldMaze.Build(art, level, objects);
            AnfieldRoute.Build(art, level, objects);
            AnfieldHonours.Build(art, level, objects);
            AnfieldFinale.Build(art, level, objects);
            art.Finish(level);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unable to save the Anfield stadium tour.");
            Debug.Log("Anfield Stage 3 complete. Saved the dressed maze and course in L003.");
        }
    }

    internal sealed class AnfieldDress
    {
        internal const int Red = 0, Wine = 1, Bright = 2, Gold = 3, White = 4, Brick = 5, Steel = 6, Concrete = 7,
            Turf = 8, Wood = 9, Lamp = 10, Rubber = 11, Marble = 12, Bronze = 13, Glass = 14, Silver = 15,
            GoldGlow = 16, Grass = 17, GrassLight = 18, CheckpointGlow = 19;
        const string AssetPath = "Assets/Art/Anfield Stadium Tour.asset";
        readonly Transform root;
        readonly Transform hatch;
        readonly Transform[] originals;
        readonly List<Material> palette;
        readonly Dictionary<string, int> signs = new();
        readonly HashSet<string> meshes = new();
        readonly Dictionary<(Type, string), Object> saved;

        public AnfieldDress(Transform root, Transform[] originals, Transform hatch)
        {
            this.root = root;
            this.hatch = hatch;
            this.originals = originals;
            saved = AssetDatabase.LoadAllAssetsAtPath(AssetPath).ToDictionary(o => (o.GetType(), o.name));
            var paints = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Anfield Stage One.asset")
                .OfType<Material>().ToDictionary(m => m.name);
            palette = new List<Material>
            {
                paints["Anfield red"], paints["Anfield shadow red"], paints["Signal red"], paints["Champion gold"],
                paints["Warm limestone white"], paints["Victorian brick"], paints["Charcoal brushed steel"],
                paints["Warm anti-slip concrete"], paints["Striped launch turf"], paints["Warm oiled locker wood"],
                paints["Warm stadium floodlight"], Surface("Charcoal traction rubber", "303039", 0, .16f),
                Surface("Gallery stone", "ECDFC9", .04f, .47f), Surface("Antique brass", "B0803E", .66f, .54f),
                Surface("Cabinet glass", "E4EDFF", .08f, .75f, glass: true), Surface("Trophy silver", "E0E4E8", .73f, .66f),
                Surface("Backlit gold", "D8B048", .42f, .51f, glow: 1.18f),
                paints["Deep match grass"], paints["Light match grass"],
                paints["Oxidized bronze checkpoint"],
            };
        }

        public static bool Generated(Transform t)
        {
            return t.TryGetComponent(out MeshFilter filter) && filter.sharedMesh &&
                   AssetDatabase.GetAssetPath(filter.sharedMesh) == AssetPath;
        }

        public void Hide(Transform t)
        {
            if (!t.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled) return;
            renderer.enabled = false;
            Record(renderer);
        }

        public void HideMesh(string name)
        {
            foreach (var t in originals)
                if (t.TryGetComponent(out MeshFilter filter) && filter.sharedMesh && filter.sharedMesh.name == name)
                    Hide(t);
        }

        public void Paint(Transform t, int color)
        {
            var renderer = t.GetComponent<MeshRenderer>();
            if (!renderer || renderer.sharedMaterial == palette[color]) return;
            renderer.sharedMaterial = palette[color];
            Record(renderer);
        }

        static void Record(MeshRenderer renderer)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        public GameObject Install(string name, AnfieldMesh mesh, Transform parent = null)
        {
            if (!meshes.Add(name))
                throw new InvalidOperationException($"Duplicate stadium tour mesh: {name}");
            if (!parent) parent = root;
            var node = parent.Cast<Transform>().SingleOrDefault(t => t.name == name);
            if (!node)
            {
                node = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                node.SetParent(parent, false);
            }
            else if (!Generated(node))
                throw new InvalidOperationException($"A different scene object uses the name '{name}'.");

            var baked = mesh.Bake(name, node, palette, out var materials);
            node.GetComponent<MeshFilter>().sharedMesh = Save(baked);
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.enabled = true;
            if (parent == hatch && !node.GetComponent<AnfieldHatchDisplay>())
                node.gameObject.AddComponent<AnfieldHatchDisplay>();
            return node.gameObject;
        }

        public void Finish(WhiteboxLevel level)
        {
            foreach (var t in originals)
            {
                if (t.IsChildOf(level.player.transform) || level.launchArrow && t.IsChildOf(level.launchArrow) ||
                    level.headingIndicator && t.IsChildOf(level.headingIndicator))
                    continue;
                if (!t.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || !renderer.sharedMaterial)
                    continue;
                if (renderer.sharedMaterial.name.StartsWith("Whitebox_", StringComparison.Ordinal))
                    Paint(t, t.gameObject.layer == WhiteboxLevel.GroundLayer ? Concrete : Gold);
                // Old shared multi-material stadium meshes include turf slots even on non-launch objects.
                // Only a real launch surface should read as grass on the course.
                var slots = renderer.sharedMaterials;
                if (slots.Contains(palette[Turf]))
                {
                    for (int i = 0; i < slots.Length; ++i)
                        if (slots[i] == palette[Turf])
                            slots[i] = palette[t.name == "Crumbling block" ? Concrete : Red];
                    renderer.sharedMaterials = slots;
                    Record(renderer);
                }
            }
            var visuals = root.gameObject.scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .Where(Generated).ToArray();
            if (visuals.Length != meshes.Count || visuals.Any(t => !meshes.Contains(t.name) ||
                t.gameObject.layer != 0 || t.GetComponent<Collider>() || t.GetComponent<Rigidbody>()))
                throw new InvalidOperationException("Unexpected stadium tour visual hierarchy.");
            if (visuals.Count(t => t.GetComponent<AnfieldHatchDisplay>()) != 1)
                throw new InvalidOperationException("The lifting shaft requires exactly one linked hatch display.");
            Debug.Log($"Stadium tour: {visuals.Length} render batches, {signs.Count} sign designs.");
        }

        public int Sign(string text)
        {
            if (signs.TryGetValue(text, out var index))
                return index;
            const int scale = 5;
            const int height = 56;
            var width = (text.Length * 6 - 1) * scale + 22;
            var ink = AnfieldStageOneBuilder.AnfieldPalette.ColorOf("F4F2EC");
            var red = AnfieldStageOneBuilder.AnfieldPalette.ColorOf("A20C23");
            var brass = AnfieldStageOneBuilder.AnfieldPalette.ColorOf("D8B048");
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "Print " + text, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
                    bool glyph = x >= 11 && y >= 10 && AnfieldLettering.Pixel(text, (x - 11) / scale, (y - 10) / scale);
                    pixels[y * width + x] = edge < 3 ? brass : glyph ? ink : red;
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            var map = Save(texture);
            index = palette.Count;
            palette.Add(Surface("Enamel " + text, "FFFFFF", .08f, .32f, glow: .55f, map: map));
            signs.Add(text, index);
            return index;
        }

        Material Surface(string name, string hex, float metal, float smoothness,
            bool glass = false, float glow = 0, Texture2D map = null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            var color = AnfieldStageOneBuilder.AnfieldPalette.ColorOf(hex);
            if (glass)
            {
                color.a = .13f;
                mat.SetFloat("_Surface", 1);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smoothness);
            if (map) mat.SetTexture("_BaseMap", map);
            if (glow > 0)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * glow);
                if (map) mat.SetTexture("_EmissionMap", map);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return Save(mat);
        }

        T Save<T>(T asset) where T : Object
        {
            var key = (typeof(T), asset.name);
            if (saved.TryGetValue(key, out var existing))
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(asset);
                return (T)existing;
            }
            if (saved.Count == 0)
                AssetDatabase.CreateAsset(asset, AssetPath);
            else
                AssetDatabase.AddObjectToAsset(asset, AssetPath);
            saved.Add(key, asset);
            return asset;
        }
    }
}
