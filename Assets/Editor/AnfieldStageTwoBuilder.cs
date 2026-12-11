using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BalanceBall.EditorTools
{
    public static class AnfieldStageTwoBuilder
    {
        const string ScenePath = "Assets/Scenes/L003_SpiralRuins.unity";
        const string StadiumPalettePath = "Assets/Art/Anfield Stage One.asset";
        const string SculptureAssetPath = "Assets/Art/Anfield Players.asset";

        [MenuItem("Balance Ball/Anfield/Build Stage 2 (Footballer Pendulums)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before rebuilding the Anfield players.");
            for (var i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before rebuilding the Anfield players.");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var pendulums = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PendulumTrap>(true))
                .OrderBy(trap => trap.transform.position.y)
                .ToArray();
            if (pendulums.Length != 2 || pendulums.Any(trap =>
                    trap.transform.parent == null || trap.transform.parent.name != "Traps"))
                throw new InvalidOperationException("Expected two original pendulum pivots directly under L003 Traps.");

            var detour = new SwingSite(pendulums[0], 11, 4f);
            var slope = new SwingSite(pendulums[1], 8, 3.6f);
            var art = new SculptureAssets();
            Physics.SyncTransforms();

            var detourLeg = MakeKickingLeg(detour, art);
            var slopeLeg = MakeKickingLeg(slope, art);
            var detourPrefab = MakeStaticPlayer(detour, art);
            var slopePrefab = MakeStaticPlayer(slope, art);

            Mount(detour, detourPrefab, detourLeg);
            Mount(slope, slopePrefab, slopeLeg);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Anfield footballer pendulums.");
            Debug.Log("Anfield Stage 2 built. Mounted the #11 and #8 players on the original pendulums.");
        }

        static GameObject MakeKickingLeg(SwingSite site, SculptureAssets art)
        {
            return MakePrefab(site.LegName, Vector3.zero, Quaternion.identity, root =>
                AnfieldPlayerSculpture.BuildLeg(root, art.Save, art.Palette, site.Number));
        }

        static GameObject MakeStaticPlayer(SwingSite site, SculptureAssets art)
        {
            return MakePrefab(site.StaticName, site.Pivot.position, site.Pivot.rotation, root =>
            {
                Mesh Save(string name, Mesh mesh) => art.Save($"Player {site.Number} {name}", mesh);
                AnfieldPlayerSculpture.BuildStatic(root, site.Number, Save, art.Palette);
                AnfieldPendulumSurround.BuildPedestal(root, Save, art.Palette);
                AnfieldPendulumSurround.BuildWarning(root, site.RoadWidth, Save, art.Palette);
            });
        }

        static GameObject MakePrefab(string name, Vector3 position, Quaternion rotation, Action<Transform> build)
        {
            var artwork = new GameObject(name);
            try
            {
                artwork.transform.SetPositionAndRotation(position, rotation);
                build(artwork.transform);
                RequireVisualOnly(artwork);
                var hierarchy = artwork.GetComponentsInChildren<Transform>(true);
                if (hierarchy.Select(child => child.name).Distinct().Count() != hierarchy.Length)
                    throw new InvalidOperationException($"Prefab '{name}' requires unique child names for repeatable rebuilding.");
                artwork.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                AssetDatabase.SaveAssets();
                return PrefabUtility.SaveAsPrefabAsset(artwork, PrefabPath(name))
                    ?? throw new InvalidOperationException($"Could not save prefab '{name}'.");
            }
            finally
            {
                Object.DestroyImmediate(artwork);
            }
        }

        static void Mount(SwingSite site, GameObject body, GameObject leg)
        {
            // The static artwork is a sibling of the Rigidbody pivot in its unrotated authoring frame.
            var posed = Place(body, site.Pivot.parent);
            posed.SetLocalPositionAndRotation(site.Pivot.localPosition, site.Pivot.localRotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(posed);
            var kickingLeg = Place(leg, site.Pivot);
            kickingLeg.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(kickingLeg);

            foreach (var legacyRenderer in site.LegacyRenderers)
            {
                legacyRenderer.enabled = false;
                if (PrefabUtility.IsPartOfPrefabInstance(legacyRenderer))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(legacyRenderer);
            }
        }

        static Transform Place(GameObject prefab, Transform parent)
        {
            var existing = parent.Find(prefab.name);
            return existing != null
                ? existing
                : ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
        }

        static void RequireVisualOnly(GameObject obj)
        {
            foreach (var component in obj.GetComponentsInChildren<Component>(true))
                if (component == null || component.gameObject.layer != 0 ||
                    component is not (Transform or MeshFilter or MeshRenderer))
                    throw new InvalidOperationException($"'{obj.name}' must contain only Default-layer visual meshes.");
        }

        static string PrefabPath(string name) => $"Assets/Art/{name}.prefab";

        sealed class SwingSite
        {
            public readonly Transform Pivot;
            public readonly int Number;
            public readonly float RoadWidth;
            public readonly MeshRenderer[] LegacyRenderers;
            public string StaticName => $"Anfield player {Number} - static";
            public string LegName => $"Anfield kicking leg - {Number}";

            public SwingSite(PendulumTrap trap, int number, float roadWidth)
            {
                Pivot = trap.transform;
                Number = number;
                RoadWidth = roadWidth;
                var head = new SerializedObject(trap).FindProperty("head").objectReferenceValue as BoxCollider;
                var arm = Pivot.Find("Pendulum arm");
                var body = trap.GetComponent<Rigidbody>();
                if (head == null || head.name != "Pendulum head" || head.transform.parent != Pivot ||
                    head.attachedRigidbody != body || head.gameObject.layer != WhiteboxLevel.WallLayer ||
                    body == null || !body.isKinematic || arm == null || Pivot.parent.GetComponentInParent<Rigidbody>())
                    throw new InvalidOperationException($"Unexpected source pendulum hierarchy under player #{number}.");

                LegacyRenderers = head.GetComponentsInChildren<MeshRenderer>(true)
                    .Concat(arm.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
                RequireGeneratedInstance(Pivot.Find(LegName));
                RequireGeneratedInstance(Pivot.parent.Find(StaticName));
            }

            static void RequireGeneratedInstance(Transform child)
            {
                if (child == null)
                    return;
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child) != PrefabPath(child.name))
                    throw new InvalidOperationException($"'{child.name}' is already used by an object outside the Anfield builder.");
                RequireVisualOnly(child.gameObject);
            }
        }

        sealed class SculptureAssets
        {
            readonly Dictionary<string, Object> saved;
            readonly Shader shader;
            public readonly Material[] Palette;

            public SculptureAssets()
            {
                var stadium = AssetDatabase.LoadAllAssetsAtPath(StadiumPalettePath).OfType<Material>()
                    .ToDictionary(material => material.name);
                if (!stadium.ContainsKey("Anfield red"))
                    throw new InvalidOperationException("Build Anfield Stage 1 before dressing the pendulums.");

                saved = AssetDatabase.LoadAllAssetsAtPath(SculptureAssetPath).ToDictionary(asset => asset.name);
                shader = stadium["Anfield red"].shader;
                Palette = new[]
                {
                    stadium["Anfield red"], stadium["Anfield shadow red"], stadium["Warm limestone white"],
                    stadium["Champion gold"], stadium["Charcoal brushed steel"], stadium["Warm anti-slip concrete"],
                    stadium["Signal red"], MakeMaterial("Warm deep skin", "945837", .24f),
                    MakeMaterial("Warm deep skin highlight", "AC6944", .24f),
                    MakeMaterial("Warm mid skin", "BC7954", .24f), MakeMaterial("Warm mid skin highlight", "D19368", .24f),
                    MakeMaterial("Dark hair", "241E20", .26f), MakeMaterial("Boot leather", "11131A", .43f),
                };
            }

            Material MakeMaterial(string name, string hex, float smoothness)
            {
                var material = new Material(shader) { name = name };
                material.SetColor("_BaseColor", AnfieldStageOneBuilder.AnfieldPalette.ColorOf(hex));
                material.SetFloat("_Smoothness", smoothness);
                return Save(material);
            }

            public Mesh Save(string name, Mesh mesh)
            {
                mesh.name = name;
                return Save(mesh);
            }

            T Save<T>(T fresh) where T : Object
            {
                if (saved.TryGetValue(fresh.name, out var previous))
                {
                    if (previous is not T target)
                        throw new InvalidOperationException($"Anfield sculpture asset '{fresh.name}' changed its type.");
                    EditorUtility.CopySerialized(fresh, target);
                    EditorUtility.SetDirty(target);
                    Object.DestroyImmediate(fresh);
                    return target;
                }

                if (saved.Count == 0)
                    AssetDatabase.CreateAsset(fresh, SculptureAssetPath);
                else
                    AssetDatabase.AddObjectToAsset(fresh, SculptureAssetPath);
                saved.Add(fresh.name, fresh);
                return fresh;
            }
        }
    }
}
