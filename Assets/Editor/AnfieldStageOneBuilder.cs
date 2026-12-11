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
    public static class AnfieldStageOneBuilder
    {
        const string ScenePath = "Assets/Scenes/L003_SpiralRuins.unity";
        const string AssetPath = "Assets/Art/Anfield Stage One.asset";
        const string PrefabPath = "Assets/Art/Anfield Stage One.prefab";
        const string LegacyVenuePath = "Assets/Art/Spiral Club Venue.prefab";

        static readonly HashSet<string> RetiredVenueGroups = new()
        {
            "Arena seating tier 1", "Arena seating tier 2", "Arena seating tier 3",
            "Cantilevered roof and upper lighting", "Stadium pitch far below the route",
            "Putting green at the crown", "Exit chute bleachers 1", "Exit chute bleachers 2",
        };

        [MenuItem("Balance Ball/Anfield/Build Stage 1 (Stadium and Lighting)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before rebuilding L003.");

            for (var i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before rebuilding L003.");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var level = roots.SelectMany(root => root.GetComponentsInChildren<WhiteboxLevel>(true)).Single();
            var venue = roots.SingleOrDefault(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == LegacyVenuePath);
            GameObject[] retired = venue == null
                ? Array.Empty<GameObject>()
                : venue.GetComponentsInChildren<Transform>(true).Where(t => RetiredVenueGroups.Contains(t.name))
                    .Select(t => t.gameObject).ToArray();
            foreach (var group in retired)
                RequireVisualOnly(group);

            var current = roots.SingleOrDefault(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == PrefabPath);
            if (current != null)
                RequireVisualOnly(current);
            var palette = new AnfieldPalette();

            var generated = new GameObject("Anfield Stage One");
            GameObject prefab;
            try
            {
                AnfieldStadiumGeometry.Build(generated.transform, palette);
                RequireVisualOnly(generated);
                prefab = PrefabUtility.SaveAsPrefabAsset(generated, PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("Could not save the Anfield stadium prefab.");
            }
            finally
            {
                Object.DestroyImmediate(generated);
            }

            // Preserve the stadium instance and its scene ID across rebuilds.
            if (current == null)
                current = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            foreach (var group in retired)
            {
                group.SetActive(false);
                RecordPrefabOverride(group);
            }

            foreach (var root in roots.Where(root => root != current))
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var t = renderer.transform;
                    if (level.player && t.IsChildOf(level.player.transform) ||
                        level.headingIndicator && t.IsChildOf(level.headingIndicator) ||
                        level.launchArrow && t.IsChildOf(level.launchArrow))
                        continue;
                    if (retired.Any(group => t.IsChildOf(group.transform)))
                        continue;

                    var materials = renderer.sharedMaterials;
                    var changed = false;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] == null)
                            continue;
                        var replacement = palette.Replacement(materials[i], t);
                        if (replacement == null || replacement == materials[i])
                            continue;
                        materials[i] = replacement;
                        changed = true;
                    }

                    if (!changed)
                        continue;
                    renderer.sharedMaterials = materials;
                    RecordPrefabOverride(renderer);
                }
            }

            var sun = RenderSettings.sun ?? roots.SelectMany(root => root.GetComponentsInChildren<Light>())
                .First(light => light.type == LightType.Directional);
            ApplyLighting(sun, palette);
            // Mesh/material subassets must be serialized before Unity writes the scene references.
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the dressed L003 scene.");
            Debug.Log($"Anfield Stage 1 built. Deactivated {retired.Length} legacy decoration groups.");
        }

        static void ApplyLighting(Light sun, AnfieldPalette palette)
        {
            RenderSettings.skybox = palette.Sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AnfieldPalette.ColorOf("A5ADCA");
            RenderSettings.ambientEquatorColor = AnfieldPalette.ColorOf("998591");
            RenderSettings.ambientGroundColor = AnfieldPalette.ColorOf("61505D");
            RenderSettings.ambientIntensity = 0.9f;
            RenderSettings.reflectionIntensity = 0.5f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = AnfieldPalette.ColorOf("5C4F69");
            RenderSettings.fogDensity = 0.00255f;
            sun.color = AnfieldPalette.ColorOf("FFE0B5");
            sun.intensity = 1.24f;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(24f, 132f, 0f);
            RecordPrefabOverride(sun);
            RecordPrefabOverride(sun.transform);
        }

        static void RequireVisualOnly(GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (component == null || component.gameObject.layer != 0 ||
                    component is not (Transform or MeshFilter or MeshRenderer or Light))
                    throw new InvalidOperationException($"'{root.name}' contains a component or layer outside the visual scope.");
        }

        static void RecordPrefabOverride(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        internal sealed class AnfieldPalette
        {
            readonly Dictionary<(Type, string), Object> assets = new();

            public readonly Material Red, Shade, Seat, Bright, Gold, Chalk, Brick, Steel, Concrete, Turf,
                GrassDark, GrassLight, Wood, Lamp, GoalLamp, Checkpoint, Net, Display, RoadDisplay, Ribbon, Sky;

            public AnfieldPalette()
            {
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetPath))
                    assets.Add((asset.GetType(), asset.name), asset);

                Red = Lit("Anfield red", "C8102E", 0.20f, 0.40f);
                Shade = Lit("Anfield shadow red", "7D0B1E", 0.25f, 0.34f);
                Seat = Lit("Sunlit red seats", "B71830", 0.04f, 0.28f);
                Bright = Lit("Signal red", "E62840", 0.12f, 0.40f);
                Gold = Lit("Champion gold", "D8B048", 0.80f, 0.68f);
                Chalk = Lit("Warm limestone white", "F4F2EC", 0, 0.30f);
                Brick = Lit("Victorian brick", "8C3B2D", 0, 0.18f, Pattern("Brick coursing", 64, 64, (x, y) =>
                {
                    var course = y / 16;
                    var joint = (x + (course & 1) * 16) % 32;
                    var value = y % 16 < 2 || joint < 2 ? 0.57f : 0.88f + Dither((x + (course & 1) * 16) / 32, course) * .12f;
                    return new Color(value, value * .97f, value * .96f);
                }));
                Steel = Lit("Charcoal brushed steel", "242830", 0.65f, 0.55f,
                    Pattern("Brushed steel", 32, 32, (x, y) => Color.white * (.80f + .20f * Dither(x, y / 12))));
                Concrete = Lit("Warm anti-slip concrete", "B8B3A8", 0, 0.21f,
                    Pattern("Concrete grain", 32, 32, (x, y) => Color.white * (.88f + .12f * Dither(x, y))));
                var grass = Grass();
                GrassDark = Lit("Deep match grass", "1D7838", 0, 0.18f, grass);
                GrassLight = Lit("Light match grass", "278E45", 0, 0.18f, grass);
                var stripeDark = ColorOf("1D7838");
                var stripeLight = ColorOf("278E45");
                Turf = Lit("Striped launch turf", "FFFFFF", 0, 0.18f, Pattern("Mowing stripes", 64, 64, (x, y) =>
                    (x / 8 % 2 == 0 ? stripeLight : stripeDark) * (1 - .08f * Dither(x, y))));
                Wood = Lit("Warm oiled locker wood", "AA7960", 0, 0.31f,
                    Pattern("Locker timber grain", 64, 64, (x, y) =>
                        Color.white * (.82f + .11f * Mathf.Sin(x * .6f + .36f * Mathf.Sin(y * .098f)) + .06f * Dither(x, y))));
                Lamp = Lit("Warm stadium floodlight", "FFF0D7", 0.05f, 0.48f, emission: ColorOf("FFE2AD") * 2.4f);
                GoalLamp = Lit("Warm white goal accents", "F4F2EC", .12f, .35f, emission: ColorOf("FFDFBA") * .6f);
                Checkpoint = Lit("Oxidized bronze checkpoint", "009E8E", 0.35f, 0.52f,
                    emission: ColorOf("008576") * 0.9f);
                Net = Lit("Goal net cord", "DBD0BD", 0, 0.16f);
                Display = Letterboard("Kop scoreboard", "ANFIELD", "LFC  3 - 0  VIS");
                RoadDisplay = Letterboard("Anfield Road scoreboard", "YNWA", "ANFIELD  ·  EST. 1892");
                _ = Letterboard("This Is Anfield sign", "THIS IS ANFIELD", "LFC");
                Ribbon = new Material(FindShader("Balance Ball/Anfield Ribbon")) { name = "Scrolling stadium LED" };
                Ribbon.SetTexture("_BaseMap", MakeSign("Ribbon message", "YOU'LL NEVER WALK ALONE  ·  ANFIELD  ·  EST. 1892", ""));
                Ribbon = Save(Ribbon);
                Sky = Save(new Material(FindShader("Balance Ball/Anfield Dusk")) { name = "Anfield under a European evening sky" });
            }

            static Shader FindShader(string name)
            {
                return Shader.Find(name) ?? throw new InvalidOperationException($"Missing shader '{name}'.");
            }

            public static Color ColorOf(string hex)
            {
                if (!ColorUtility.TryParseHtmlString("#" + hex, out var color))
                    throw new ArgumentException($"Invalid Anfield palette color '{hex}'.");
                return color;
            }

            static float Dither(int x, int y)
            {
                return ((x * 73 ^ y * 137 ^ x * y * 19) & 255) / 255f;
            }

            Texture2D Grass() => Pattern("Cut grass grain", 64, 64, (x, y) => Color.white * (1 - .08f * Dither(x, y)));

            Texture2D Pattern(string name, int width, int height, Func<int, int, Color> pixel)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
                {
                    name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4,
                };
                var pixels = new Color32[width * height];
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                        pixels[y * width + x] = pixel(x, y);
                texture.SetPixels32(pixels);
                texture.Apply();
                return Save(texture);
            }

            Material Lit(string name, string hex, float metallic, float smoothness, Texture2D map = null, Color? emission = null)
            {
                var material = new Material(FindShader("Universal Render Pipeline/Lit")) { name = name };
                material.SetColor("_BaseColor", ColorOf(hex));
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smoothness);
                if (map != null)
                    material.SetTexture("_BaseMap", map);
                if (emission.HasValue)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", emission.Value);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                return Save(material);
            }

            Material Letterboard(string name, string title, string subtitle)
            {
                var texture = MakeSign(name + " artwork", title, subtitle);
                var material = Lit(name, "FFFFFF", 0, .25f, texture, Color.white * .85f);
                material.SetTexture("_EmissionMap", texture);
                EditorUtility.SetDirty(material);
                return material;
            }

            Texture2D MakeSign(string name, string title, string subtitle)
            {
                const int width = 512;
                var height = subtitle.Length == 0 ? 32 : 128;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
                    { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
                var pixels = new Color32[width * height];
                var ground = ColorOf(subtitle.Length == 0 ? "660719" : "4C1020");
                var edge = ColorOf("D8B048");
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                        pixels[y * width + x] = y < 2 || y >= height - 2 ? edge : ground;
                Draw(title, subtitle.Length == 0 ? 16 : 83, subtitle.Length == 0 ? 1 : 6, ColorOf("F4F2EC"));
                if (subtitle.Length != 0)
                    Draw(subtitle, 30, 3, edge);
                texture.SetPixels32(pixels);
                texture.Apply();
                return Save(texture);

                void Draw(string message, int centerY, int scale, Color32 ink)
                {
                    var left = (width - (message.Length * 6 - 1) * scale) / 2;
                    var bottom = centerY - 7 * scale / 2;
                    for (var row = 0; row < 7; row++)
                        for (var column = 0; column < message.Length * 6; column++)
                        {
                            if (!AnfieldLettering.Pixel(message, column, row))
                                continue;
                            for (var dy = 0; dy < scale; dy++)
                                for (var dx = 0; dx < scale; dx++)
                                    pixels[(bottom + row * scale + dy) * width + left + column * scale + dx] = ink;
                        }
                }
            }

            public T Save<T>(T fresh) where T : Object
            {
                var key = (typeof(T), fresh.name);
                if (assets.TryGetValue(key, out var existing))
                {
                    EditorUtility.CopySerialized(fresh, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(fresh);
                    return (T)existing;
                }

                if (assets.Count == 0)
                    AssetDatabase.CreateAsset(fresh, AssetPath);
                else
                    AssetDatabase.AddObjectToAsset(fresh, AssetPath);
                assets.Add(key, fresh);
                return fresh;
            }

            public Material Replacement(Material previous, Transform t)
            {
                var path = AssetDatabase.GetAssetPath(previous);
                var label = t.name;
                if (label.IndexOf("marker", StringComparison.OrdinalIgnoreCase) >= 0 && previous.name == "Whitebox_43D9E6")
                    return Gold;
                if (label.StartsWith("Maze wall lamp", StringComparison.Ordinal))
                    return Lamp;

                if (path is "Assets/Art/Spiral Training Pitch.asset" or "Assets/Art/Spiral Stadium.asset"
                    or "Assets/Art/Spiral Club Venue.asset")
                {
                    if (label == "Active checkpoint inset")
                        return previous.name is "Evergreen turf" or "Mown turf" ? Shade : Checkpoint;
                    if (label == "Dressing room lockers, benches and hanging kits" &&
                        (previous.name is "Teal seating" or "Warm precast"))
                        return Wood;
                    if ((label is "Corner paint and corner poles" or "Midfield conversion circles and touchline markers" or
                        "Sports obstacle housing Returning block") && (previous.name is "Evergreen turf" or "Mown turf"))
                        return Red;
                    return previous.name switch
                    {
                        "Evergreen turf" or "Mown turf" => Turf,
                        "Pitch fascia" or "Teal seating" or "Dark teal beams" => Shade,
                        "Field paint" => Chalk,
                        "Painted steel framework" or "Rails" or "Coated cable" => Steel,
                        "Warm precast" or "Warm gray nonslip deck" or "Desaturated rockwork" => Concrete,
                        "Amber accents" => Gold,
                        "Tunnel sage enamel" => Shade,
                        "Upper tunnel blue enamel" => Chalk,
                        "Mint slide bed" => Steel,
                        _ => LegacyVenueMaterial(previous, t)
                    };
                }

                return previous.name switch
                {
                    "Whitebox_627887" => Concrete,
                    "Whitebox_32465D" or "Whitebox_405365" or "SteelWireVisual" => Steel,
                    "LaunchTurfVisual" => Turf,
                    "Whitebox_F4FAFF" => Chalk,
                    "Whitebox_43D9E6" => Bright,
                    "Whitebox_74E69E" => GoalLamp,
                    _ => null,
                };
            }

            Material LegacyVenueMaterial(Material previous, Transform t)
            {
                var name = previous.name.ToLowerInvariant();
                if (name.Contains("skin") || name.Contains("silver") || name.Contains("net") ||
                    name.Contains("shadow") || name.Contains("black"))
                    return null;
                if (name.Contains("wood") || name.Contains("timber") || name.Contains("oak"))
                    return Wood;
                if (name.Contains("gold") || name.Contains("brass"))
                    return Gold;
                if (name.Contains("chalk") || name.Contains("white") || name.Contains("ivory"))
                    return Chalk;
                if (name.Contains("grass") || name.Contains("turf"))
                    return Turf;
                if (name.Contains("lamp") || name.Contains("emissive"))
                    return Lamp;
                if (name.Contains("teal") || name.Contains("mint") || name.Contains("blue") ||
                    name.Contains("sage") || name.Contains("turquoise") || name.Contains("aqua"))
                    return t.name.Contains("flag", StringComparison.OrdinalIgnoreCase) ? Red : Shade;
                return null;
            }
        }
    }
}
