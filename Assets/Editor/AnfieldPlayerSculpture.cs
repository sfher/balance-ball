using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldPlayerSculpture
    {
        const int Shirt = 0;
        const int ShirtShade = 1;
        const int White = 2;
        const int Gold = 3;
        const int Steel = 4;
        const int SignalRed = 6;
        const int DarkSkin = 7;
        const int DarkSkinLight = 8;
        const int LightSkin = 9;
        const int LightSkinLight = 10;
        const int Hair = 11;
        const int BootBlack = 12;

        // All measurements are in the original pivot's rest coordinates. The player faces -X.
        public static void BuildStatic(Transform root, int number, Func<string, Mesh, Mesh> save, Material[] palette)
        {
            var fabric = new Sculpture();
            var toward = number == 11 ? DarkSkin : LightSkin;
            var highlight = number == 11 ? DarkSkinLight : LightSkinLight;
            var torso = new[]
            {
                new Section(-.02f, -.12f, .23f, .39f, .56f, ShirtShade),
                new Section(.07f, .15f, .20f, .43f, .57f, Shirt),
                new Section(.22f, .59f, .16f, .43f, .59f, Shirt),
                new Section(.42f, 1.10f, .12f, .50f, .67f, Shirt),
                new Section(.61f, 1.56f, .10f, .55f, .76f, Shirt),
                new Section(.72f, 1.96f, .12f, .51f, .81f, Shirt),
                new Section(.76f, 2.12f, .13f, .45f, .71f, ShirtShade),
                new Section(.78f, 2.25f, .15f, .32f, .36f, ShirtShade),
            };
            fabric.Loft(torso);
            fabric.Loft(new[]
            {
                new Section(-.025f, -.27f, .22f, .40f, .55f, ShirtShade),
                new Section(.03f, -.04f, .22f, .43f, .58f, Shirt),
                new Section(.08f, .04f, .21f, .43f, .58f, Shirt),
                new Section(.12f, .18f, .20f, .40f, .56f, Shirt),
            });

            Collar(fabric);
            JerseyDetails(fabric, torso, number);
            Arms(fabric, toward, highlight);
            Head(fabric, number, toward, highlight);
            fabric.Save(root, $"Anfield {number} shirt, head and arms", save, palette);

            var plant = new Sculpture();
            plant.Loft(new[]
            {
                new Section(.22f, -.07f, .49f, .37f, .36f, ShirtShade),
                new Section(.61f, -.60f, .67f, .39f, .38f, Shirt),
                new Section(.99f, -1.16f, .87f, .33f, .34f, Shirt),
                new Section(1.08f, -1.31f, .91f, .33f, .33f, White),
                new Section(1.14f, -1.41f, .95f, .31f, .32f, ShirtShade),
            }, followAxis: true);
            plant.Loft(new[]
            {
                new Section(1.07f, -1.33f, .91f, .30f, .30f, toward),
                new Section(1.46f, -1.81f, 1.06f, .31f, .31f, highlight),
                new Section(1.78f, -2.16f, 1.06f, .26f, .26f, toward),
                new Section(1.89f, -2.40f, 1.03f, .27f, .26f, toward),
            }, followAxis: true);
            plant.Loft(new[]
            {
                new Section(1.82f, -2.28f, 1.06f, .275f, .271f, White),
                new Section(1.87f, -2.44f, 1.04f, .274f, .270f, SignalRed),
                new Section(1.90f, -2.54f, 1.00f, .268f, .264f, Shirt),
                new Section(2.11f, -2.88f, .90f, .31f, .29f, Shirt),
                new Section(2.34f, -3.22f, .73f, .25f, .26f, ShirtShade),
                new Section(2.66f, -3.80f, .46f, .20f, .20f, ShirtShade),
                new Section(2.72f, -4.02f, .40f, .22f, .23f, BootBlack),
            }, followAxis: true);
            Boot(plant, new Vector3(2.61f, -4.35f, .40f), .70f, .70f);
            plant.Save(root, $"Anfield {number} planted leg and boot", save, palette);
        }

        public static void BuildLeg(Transform root, Func<string, Mesh, Mesh> save, Material[] palette, int number = 11)
        {
            var kicking = new Sculpture();
            var skin = number == 11 ? DarkSkin : LightSkin;
            var highlight = number == 11 ? DarkSkinLight : LightSkinLight;
            kicking.Loft(new[]
            {
                new Section(-.03f, .18f, -.08f, .37f, .39f, Shirt),
                new Section(-.12f, -.36f, -.17f, .44f, .43f, Shirt),
                new Section(-.23f, -.87f, -.17f, .38f, .38f, ShirtShade),
                new Section(-.27f, -1.13f, -.17f, .35f, .35f, White),
                new Section(-.28f, -1.21f, -.17f, .33f, .33f, ShirtShade),
            }, followAxis: true);
            kicking.Loft(new[]
            {
                new Section(-.26f, -1.11f, -.17f, .33f, .33f, skin),
                new Section(-.36f, -1.61f, -.16f, .35f, .34f, highlight),
                new Section(-.38f, -2.05f, -.14f, .31f, .31f, skin),
                new Section(-.34f, -2.40f, -.13f, .27f, .27f, skin),
            }, followAxis: true);
            kicking.Loft(new[]
            {
                new Section(-.36f, -2.24f, -.13f, .305f, .33f, White),
                new Section(-.34f, -2.41f, -.12f, .312f, .33f, SignalRed),
                new Section(-.32f, -2.49f, -.11f, .307f, .32f, Shirt),
                new Section(-.24f, -2.78f, -.08f, .34f, .39f, Shirt),
                new Section(-.08f, -3.09f, -.04f, .29f, .34f, ShirtShade),
                new Section(.09f, -3.43f, -.04f, .24f, .29f, ShirtShade),
                new Section(.14f, -3.63f, -.04f, .25f, .28f, BootBlack),
            }, followAxis: true);
            // The shin guard and upper shoe fill out the existing collider's strike zone.
            var guard = new[]
            {
                new Vector3(-.59f, -2.61f, -.29f), new Vector3(-.44f, -3.16f, -.22f),
                new Vector3(-.46f, -3.22f, -.04f), new Vector3(-.44f, -3.16f, .13f),
                new Vector3(-.59f, -2.61f, .18f), new Vector3(-.61f, -2.67f, -.055f),
            };
            kicking.Triangle(SignalRed, guard[0], guard[1], guard[5], Vector3.left);
            kicking.Triangle(Shirt, guard[1], guard[2], guard[5], Vector3.left);
            kicking.Triangle(Shirt, guard[2], guard[3], guard[5], Vector3.left);
            kicking.Triangle(SignalRed, guard[3], guard[4], guard[5], Vector3.left);
            kicking.Ribbon(White, guard[0], guard[5], .033f, Vector3.left);
            kicking.Ribbon(White, guard[5], guard[4], .033f, Vector3.left);
            Boot(kicking, new Vector3(-.015f, -4.175f, -.025f), 1, 1);
            kicking.Save(root, $"Anfield {number} swinging sock and football boot", save, palette);
        }

        static void Collar(Sculpture model)
        {
            var nape = new Vector3(.87f, 2.285f, .15f);
            var point = new Vector3(.265f, 1.93f, .15f);
            foreach (var side in new[] { -1, 1 })
            {
                var shoulder = new Vector3(.59f, 2.26f, .15f + .30f * side);
                var edge = new Vector3(.32f, 2.115f, .15f + .215f * side);
                model.Ribbon(White, nape, shoulder, .090f, Vector3.up);
                model.Ribbon(White, shoulder, edge, .092f, new Vector3(-1, 1, 0));
                model.Ribbon(White, edge, point, .087f, Vector3.left);
            }
            model.Loft(new[]
            {
                new Section(.79f, 2.215f, .15f, .282f, .281f, White),
                new Section(.77f, 2.310f, .15f, .276f, .276f, ShirtShade),
            });
        }

        static void JerseyDetails(Sculpture model, Section[] torso, int number)
        {
            // Front and side accents follow the mesh surface. White number geometry on the back avoids texel blur.
            foreach (var side in new[] { -1, 1 })
            {
                model.Decal(White, torso, side > 0 ? Vector3.forward : Vector3.back,
                    new(-.37f, 1.53f), new(-.325f, 1.53f), new(-.245f, 1.93f), new(-.30f, 1.93f));
                model.Decal(Gold, torso, side > 0 ? Vector3.forward : Vector3.back,
                    new(-.30f, 1.53f), new(-.272f, 1.53f), new(-.185f, 1.93f), new(-.217f, 1.93f));
            }

            var crest = new[]
            {
                new Vector2(.24f, 1.71f), new Vector2(.41f, 1.71f), new Vector2(.393f, 1.47f),
                new Vector2(.326f, 1.40f), new Vector2(.254f, 1.47f),
            };
            model.Decal(Gold, torso, Vector3.left, crest);
            model.Overlay(ShirtShade, torso, Vector3.left, .025f, new(.264f, 1.679f), new(.385f, 1.679f),
                new(.368f, 1.49f), new(.326f, 1.441f), new(.278f, 1.49f));
            model.Overlay(Gold, torso, Vector3.left, .035f, new(.296f, 1.50f), new(.324f, 1.59f),
                new(.292f, 1.63f), new(.316f, 1.62f), new(.338f, 1.651f), new(.347f, 1.612f),
                new(.375f, 1.621f), new(.349f, 1.578f), new(.343f, 1.505f), new(.325f, 1.477f));

            KitNumber(model, torso, Vector3.right, number, 0, .76f, .81f, .73f);
            KitNumber(model, torso, Vector3.back, number, .09f, 1.09f, .41f, .50f);
            model.Decal(Gold, torso, Vector3.right, new(-.20f, 1.68f), new(.20f, 1.68f),
                new(.20f, 1.727f), new(-.20f, 1.727f));
        }

        static void KitNumber(Sculpture model, Section[] torso, Vector3 facing, int number,
            float center, float bottom, float width, float height)
        {
            if (number == 11)
            {
                var digit = width * .42f;
                One(center - width * .27f);
                One(center + width * .27f);
                return;

                void One(float x)
                {
                    var edge = digit * .5f;
                    model.Decal(White, torso, facing, new(x - edge * .9f, bottom + height * .70f),
                        new(x + edge * .36f, bottom + height * .70f), new(x + edge * .61f, bottom + height),
                        new(x - edge * .9f, bottom + height * .84f));
                    model.Decal(White, torso, facing, new(x - edge * .13f, bottom + height * .12f),
                        new(x + edge * .62f, bottom + height * .12f), new(x + edge * .62f, bottom + height),
                        new(x - edge * .13f, bottom + height * .91f));
                    model.Decal(White, torso, facing, new(x - edge * .90f, bottom), new(x + edge, bottom),
                        new(x + edge, bottom + height * .15f), new(x - edge * .90f, bottom + height * .15f));
                }
            }

            EightRing(bottom + height * .25f, .46f * width, .26f * height);
            EightRing(bottom + height * .75f, .42f * width, .25f * height);

            void EightRing(float y, float u, float v)
            {
                var shape = new[] { new Vector2(-.68f, -1), new Vector2(.68f, -1), new Vector2(1, -.63f),
                    new Vector2(1, .63f), new Vector2(.68f, 1), new Vector2(-.68f, 1),
                    new Vector2(-1, .63f), new Vector2(-1, -.63f) };
                for (var i = 0; i < shape.Length; i++)
                {
                    var a = shape[i];
                    var b = shape[(i + 1) % shape.Length];
                    model.Decal(White, torso, facing, Point(a, 1), Point(b, 1), Point(b, .48f), Point(a, .48f));
                }

                Vector2 Point(Vector2 p, float scale) => new(center + p.x * u * scale, y + p.y * v * scale);
            }
        }

        static void Arms(Sculpture model, int skin, int highlight)
        {
            Arm(new(.70f, 1.90f, -.45f), new(.47f, 1.59f, -1.06f), new(.26f, 1.31f, -1.60f),
                new(-.36f, 1.48f, -1.89f), new(-.65f, 1.43f, -2.11f));
            Arm(new(.71f, 1.90f, .70f), new(1.10f, 1.67f, 1.25f), new(1.42f, 1.25f, 1.61f),
                new(1.95f, 1.15f, 1.77f), new(2.23f, 1.06f, 1.87f));

            void Arm(Vector3 shoulder, Vector3 cuff, Vector3 elbow, Vector3 wrist, Vector3 hand)
            {
                model.Loft(new[]
                {
                    new Section(shoulder, .37f, .34f, Shirt),
                    new Section(Vector3.Lerp(shoulder, cuff, .54f), .34f, .34f, Shirt),
                    new Section(Vector3.Lerp(shoulder, cuff, .81f), .295f, .276f, White),
                    new Section(cuff, .282f, .267f, ShirtShade),
                }, followAxis: true);
                model.Loft(new[]
                {
                    new Section(Vector3.Lerp(shoulder, cuff, .94f), .249f, .242f, skin),
                    new Section(Vector3.Lerp(cuff, elbow, .40f), .245f, .237f, highlight),
                    new Section(elbow, .205f, .198f, skin),
                    new Section(Vector3.Lerp(elbow, wrist, .42f), .195f, .191f, highlight),
                    new Section(wrist, .133f, .142f, skin),
                    new Section(Vector3.Lerp(wrist, hand, .37f), .156f, .168f, skin),
                    new Section(hand, .093f, .104f, skin),
                }, followAxis: true);
                var thumb = Vector3.Lerp(wrist, hand, .40f);
                model.Loft(new[]
                {
                    new Section(thumb + new Vector3(0, 0, -.06f), .073f, .084f, skin),
                    new Section(thumb + new Vector3(-.065f, -.105f, -.082f), .073f, .079f, highlight),
                    new Section(thumb + new Vector3(-.18f, -.095f, -.063f), .041f, .048f, skin),
                }, followAxis: true);
            }
        }

        static void Head(Sculpture model, int number, int skin, int highlight)
        {
            model.Loft(new[]
            {
                new Section(.79f, 2.24f, .15f, .248f, .25f, skin),
                new Section(.68f, 2.52f, .13f, .231f, .238f, highlight),
                new Section(.60f, 2.76f, .13f, .266f, .270f, skin),
            });
            var profile = new[]
            {
                new Section(.44f, 2.64f, .13f, .298f, .28f, number == 11 ? Hair : skin),
                new Section(.55f, 2.79f, .13f, .429f, .405f, skin),
                new Section(.61f, 3.015f, .13f, .472f, .455f, highlight),
                new Section(.67f, 3.275f, .13f, .486f, .453f, skin),
                new Section(.74f, 3.47f, .13f, .455f, .425f, highlight),
                new Section(.77f, 3.66f, .13f, .373f, .369f, skin),
                new Section(.77f, 3.74f, .13f, .224f, .216f, skin),
            };
            model.Loft(profile);

            var forehead = number == 11 ? 3.43f : 3.50f;
            var hairShape = number == 11 ? .073f : .031f;
            model.Loft(new[]
            {
                new Section(.81f, forehead - .06f, .13f, .374f, .420f, Hair),
                new Section(.73f, forehead + .05f, .13f, .470f, .462f, Hair),
                new Section(.77f, 3.62f, .117f, .429f + hairShape, .416f + hairShape, Hair),
                new Section(.79f, 3.785f, .131f, .335f + hairShape, .310f + hairShape, Hair),
                new Section(.86f, number == 11 ? 3.905f : 3.85f, .148f, .160f, .174f, Hair),
            }, ringWave: hairShape);

            foreach (var side in new[] { -1, 1 })
            {
                var z = .13f + side * .412f;
                model.Loft(new[]
                {
                    new Section(.63f, 2.97f, z, .092f, .070f, skin),
                    new Section(.64f, 3.09f, z + side * .028f, .107f, .072f, highlight),
                    new Section(.68f, 3.24f, z, .072f, .050f, skin),
                });
            }

            model.Decal(Hair, profile, Vector3.left, new(-.40f, 3.22f), new(-.11f, 3.205f),
                new(-.13f, 3.251f), new(-.39f, 3.27f));
            model.Decal(Hair, profile, Vector3.left, new(.11f, 3.205f), new(.40f, 3.22f),
                new(.39f, 3.27f), new(.13f, 3.251f));
            model.Decal(BootBlack, profile, Vector3.left, new(-.32f, 3.175f), new(-.15f, 3.17f),
                new(-.18f, 3.203f), new(-.32f, 3.208f));
            model.Decal(BootBlack, profile, Vector3.left, new(.15f, 3.17f), new(.32f, 3.175f),
                new(.32f, 3.208f), new(.18f, 3.203f));
            var nose = new Vector3(.058f, 3.03f, .13f);
            var bridge = new Vector3(.20f, 3.23f, .13f);
            var left = new Vector3(.176f, 3.00f, .052f);
            var right = new Vector3(.176f, 3.00f, .208f);
            model.Triangle(highlight, left, nose, bridge, Vector3.left);
            model.Triangle(skin, right, bridge, nose, Vector3.left);
            model.Triangle(skin, left, right, nose, Vector3.left);
            model.Decal(number == 11 ? Hair : DarkSkin, profile, Vector3.left, new(-.19f, 2.875f),
                new(.19f, 2.875f), new(.14f, 2.905f), new(-.13f, 2.907f));
        }

        static void Boot(Sculpture model, Vector3 sole, float length, float volume)
        {
            var outline = new[]
            {
                new Vector2(-.635f, -.30f), new Vector2(-.543f, -.49f), new Vector2(-.25f, -.535f),
                new Vector2(.085f, -.445f), new Vector2(.465f, -.36f), new Vector2(.62f, -.25f),
                new Vector2(.62f, .245f), new Vector2(.47f, .35f), new Vector2(.18f, .383f),
                new Vector2(-.22f, .518f), new Vector2(-.53f, .508f), new Vector2(-.642f, .306f),
            };
            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var normal = new Vector3((a.x + b.x) * .5f, 0, (a.y + b.y) * .5f);
                model.Quad(Steel, P(a, .075f, .98f), P(b, .075f, .98f), P(b, .206f, 1), P(a, .206f, 1), normal);
                model.Quad(White, P(a, .197f, .997f), P(b, .197f, .997f), P(b, .254f, .97f), P(a, .254f, .97f), normal);
                model.Quad(i < 3 || i > 8 ? SignalRed : BootBlack, P(a, .252f, .97f), P(b, .252f, .97f),
                    P(b, Height(b.x), .79f), P(a, Height(a.x), .79f), normal + Vector3.up * .4f);
                model.Triangle(i < 3 || i > 8 ? Shirt : BootBlack, P(a, Height(a.x), .79f), P(b, Height(b.x), .79f),
                    sole + Vector3.up * (.63f * volume), Vector3.up);
                model.Triangle(Steel, P(a, .075f, .98f), P(b, .075f, .98f),
                    sole + Vector3.up * (.075f * volume), Vector3.down);
            }
            foreach (var x in new[] { -.45f, -.16f, .40f })
                foreach (var z in new[] { -.26f, .26f })
                {
                    var point = sole + new Vector3(x * length, 0, z * volume);
                    model.Loft(new[]
                    {
                        new Section(point, .073f * length, .069f * volume, Gold),
                        new Section(point + Vector3.up * (.086f * volume), .102f * length, .094f * volume, Steel),
                    }, sides: 6);
                }

            foreach (var side in new[] { -1, 1 })
                for (var stripe = 0; stripe < 3; stripe++)
                {
                    var x = .04f + stripe * .13f;
                    var flank = side * (.431f - stripe * .019f);
                    var a = sole + new Vector3((x - .17f) * length, .28f * volume, flank * volume);
                    var b = sole + new Vector3((x + .02f) * length, .46f * volume, (flank - side * .024f) * volume);
                    model.Ribbon(Gold, a, b, .057f * volume, new Vector3(0, .31f, side));
                }
            for (var lace = 0; lace < 4; lace++)
            {
                var x = -.284f + lace * .095f;
                var height = (.541f + lace * .032f) * volume;
                var a = sole + new Vector3(x * length, height, -.19f * volume);
                var b = sole + new Vector3((x + .042f) * length, height + .014f, .16f * volume);
                model.Ribbon(lace == 0 ? Gold : White, a, b, .029f * volume, Vector3.up);
            }

            Vector3 P(Vector2 point, float y, float factor)
                => sole + new Vector3(point.x * length * factor, y * volume, point.y * volume * factor);

            static float Height(float x) => Mathf.Lerp(.36f, .79f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.55f, .52f, x)));
        }

        readonly struct Section
        {
            public readonly Vector3 Center;
            public readonly float RadiusX;
            public readonly float RadiusZ;
            public readonly int Material;

            public Section(float x, float y, float z, float radiusX, float radiusZ, int material)
                : this(new Vector3(x, y, z), radiusX, radiusZ, material)
            {
            }

            public Section(Vector3 center, float radiusX, float radiusZ, int material)
            {
                Center = center;
                RadiusX = radiusX;
                RadiusZ = radiusZ;
                Material = material;
            }
        }

        sealed class Sculpture
        {
            readonly List<Vector3> vertices = new();
            readonly Dictionary<int, List<int>> triangles = new();

            public void Loft(Section[] sections, int sides = 8, bool followAxis = false, float ringWave = 0)
            {
                var rings = new Vector3[sections.Length, sides];
                var capNormals = new Vector3[sections.Length];
                for (var ring = 0; ring < sections.Length; ring++)
                {
                    var previous = sections[Mathf.Max(0, ring - 1)].Center;
                    var next = sections[Mathf.Min(sections.Length - 1, ring + 1)].Center;
                    capNormals[ring] = followAxis ? (next - previous).normalized : Vector3.up;
                }
                // Keep the same reference direction along a limb so elbow and wrist cross sections never flip.
                var basis = Vector3.right;
                var parallel = Alignment(basis);
                foreach (var candidate in new[] { Vector3.up, Vector3.forward })
                {
                    if (parallel <= .88f)
                        break;
                    var score = Alignment(candidate);
                    if (score >= parallel)
                        continue;
                    basis = candidate;
                    parallel = score;
                }
                for (var ring = 0; ring < sections.Length; ring++)
                {
                    var direction = capNormals[ring];
                    var u = Vector3.ProjectOnPlane(basis, direction).normalized;
                    var v = Vector3.Cross(u, direction);

                    for (var side = 0; side < sides; side++)
                    {
                        var angle = (side + .5f) / sides * Mathf.PI * 2;
                        var wave = ringWave * Mathf.Sin(side * 2.31f + ring * 1.80f);
                        rings[ring, side] = sections[ring].Center + u * (Mathf.Cos(angle) * sections[ring].RadiusX) +
                            v * (Mathf.Sin(angle) * sections[ring].RadiusZ) + direction * wave;
                    }
                }
                for (var side = 0; side < sides; side++)
                {
                    var next = (side + 1) % sides;
                    var last = sections.Length - 1;
                    Triangle(sections[0].Material, sections[0].Center, rings[0, side], rings[0, next], -capNormals[0]);
                    Triangle(sections[last].Material, sections[last].Center, rings[last, side], rings[last, next], capNormals[last]);
                    for (var ring = 0; ring < last; ring++)
                    {
                        var outward = rings[ring, side] + rings[ring, next] - sections[ring].Center * 2;
                        Quad(sections[ring].Material, rings[ring, side], rings[ring, next], rings[ring + 1, next],
                            rings[ring + 1, side], outward);
                    }
                }

                float Alignment(Vector3 axis)
                {
                    var maximum = 0f;
                    foreach (var direction in capNormals)
                        maximum = Mathf.Max(maximum, Mathf.Abs(Vector3.Dot(direction, axis)));
                    return maximum;
                }
            }

            public void Decal(int material, Section[] sections, Vector3 facing, params Vector2[] outline)
            {
                Overlay(material, sections, facing, .015f, outline);
            }

            public void Overlay(int material, Section[] sections, Vector3 facing, float lift, params Vector2[] outline)
            {
                // Jersey side details sit on the octagonal cross sections at each authored height.
                // Splitting across ring heights keeps them above smooth changes in the surface taper.
                var center = Vector2.zero;
                foreach (var vertex in outline)
                    center += vertex;
                center /= outline.Length;
                for (var i = 0; i < outline.Length; i++)
                {
                    var a = outline[i];
                    var b = outline[(i + 1) % outline.Length];
                    const int slices = 4;
                    for (var slice = 0; slice < slices; slice++)
                    {
                        var p = Vector2.Lerp(a, b, slice / (float)slices);
                        var q = Vector2.Lerp(a, b, (slice + 1) / (float)slices);
                        var edge = Vector2.Lerp(center, p, .5f);
                        var next = Vector2.Lerp(center, q, .5f);
                        Triangle(material, OnSurface(center), OnSurface(edge), OnSurface(next), facing);
                        Quad(material, OnSurface(edge), OnSurface(p), OnSurface(q), OnSurface(next), facing);
                    }
                }

                Vector3 OnSurface(Vector2 uv)
                {
                    var lower = 0;
                    while (lower + 2 < sections.Length && sections[lower + 1].Center.y < uv.y)
                        lower++;
                    var a = sections[lower];
                    var b = sections[lower + 1];
                    var t = Mathf.InverseLerp(a.Center.y, b.Center.y, uv.y);
                    var centerline = Vector3.Lerp(a.Center, b.Center, t);
                    var rx = Mathf.Lerp(a.RadiusX, b.RadiusX, t);
                    var rz = Mathf.Lerp(a.RadiusZ, b.RadiusZ, t);
                    var across = Vector3.Cross(facing, Vector3.up);
                    var isChest = Mathf.Abs(facing.x) > .5f;
                    var tangentRadius = isChest ? rz : rx;
                    var normalRadius = isChest ? rx : rz;
                    var depth = .92388f - Mathf.Max(0, Mathf.Abs(uv.x) - .38268f);
                    return centerline + across * (uv.x * tangentRadius) + facing * (normalRadius * depth + lift);
                }
            }

            public void Ribbon(int material, Vector3 from, Vector3 to, float width, Vector3 normal)
            {
                var edge = Vector3.Cross(normal.normalized, (to - from).normalized) * (width * .5f);
                Quad(material, from - edge, to - edge, to + edge, from + edge, normal);
            }

            public void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                Triangle(material, a, b, c, normal);
                Triangle(material, a, c, d, normal);
            }

            public void Triangle(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                var cross = Vector3.Cross(b - a, c - a);
                if (cross.sqrMagnitude < .000000001f)
                    return;
                if (!triangles.TryGetValue(material, out var indices))
                    triangles.Add(material, indices = new List<int>());
                var index = vertices.Count;
                var sameDirection = Vector3.Dot(cross, normal) > 0;
                vertices.Add(a);
                vertices.Add(sameDirection ? b : c);
                vertices.Add(sameDirection ? c : b);
                indices.Add(index);
                indices.Add(index + 1);
                indices.Add(index + 2);
            }

            public void Save(Transform root, string name, Func<string, Mesh, Mesh> save, Material[] palette)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.subMeshCount = triangles.Count;
                var materials = new Material[triangles.Count];
                var submesh = 0;
                for (var slot = 0; slot < palette.Length; slot++)
                {
                    if (!triangles.TryGetValue(slot, out var indices))
                        continue;
                    mesh.SetTriangles(indices, submesh, false);
                    materials[submesh++] = palette[slot];
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var sculpture = new GameObject(name);
                sculpture.transform.SetParent(root, false);
                sculpture.AddComponent<MeshFilter>().sharedMesh = save(name, mesh);
                sculpture.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }
        }
    }
}
