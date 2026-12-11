using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Palette = BalanceBall.EditorTools.AnfieldStageOneBuilder.AnfieldPalette;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldStadiumGeometry
    {
        const float InnerHalfX = 49f;
        const float InnerHalfZ = 64f;
        const float CornerRadius = 7f;
        const float PitchY = -8.7f;
        const float StandDepth = 31f;

        static readonly string[] StandNames = { "The Kop", "Main Stand", "Anfield Road", "Sir Kenny Dalglish Stand" };
        static readonly int[] Rows = { 20, 21, 19, 18 };
        static readonly float[] Heights = { 32f, 43f, 38f, 34f };

        public static void Build(Transform root, Palette art)
        {
            BuildLowerPitch(root, art);
            BuildBowlBase(root, art);
            for (var side = 0; side < StandNames.Length; side++)
            {
                BuildStand(root, art, side);
                BuildCanopy(root, art, side);
                BuildCorner(root, art, side);
            }
        }

        static Vector3 At(int side, float along, float offset, float y)
        {
            var x = InnerHalfX - CornerRadius;
            var z = InnerHalfZ - CornerRadius;
            return side switch
            {
                0 => new Vector3(Mathf.LerpUnclamped(-x, x, along), y, InnerHalfZ + offset),
                1 => new Vector3(InnerHalfX + offset, y, Mathf.LerpUnclamped(z, -z, along)),
                2 => new Vector3(Mathf.LerpUnclamped(x, -x, along), y, -InnerHalfZ - offset),
                _ => new Vector3(-InnerHalfX - offset, y, Mathf.LerpUnclamped(-z, z, along)),
            };
        }

        static Vector3 Arc(int side, float progress, float offset, float y)
        {
            var center = At(side, 1, -CornerRadius, y);
            var angle = (side + progress) * Mathf.PI * .5f;
            return center + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (CornerRadius + offset);
        }

        static Quaternion Rotation(int side) => Quaternion.Euler(0, 90 * side, 0);

        static void BuildLowerPitch(Transform root, Palette art)
        {
            var field = new Surface(art.GrassDark, art.GrassLight, art.Chalk, art.Steel, art.Red, art.Net, art.Shade);
            const float width = 36.5f;
            const float length = 55.5f;
            field.Top(0, -46f, -60.9f, 46f, 60.9f, PitchY - .032f, 40, 50);
            for (var stripe = 0; stripe < 16; stripe++)
                field.Top(stripe % 2, -width - 3, -58.5f + 117f * stripe / 16, width + 3,
                    -58.5f + 117f * (stripe + 1) / 16, PitchY, 22, 3);

            var lineY = PitchY + .018f;
            Vector3 Line(float x, float z) => new(x, lineY, z);
            Mark(Line(-width, -length), Line(width, -length));
            Mark(Line(width, -length), Line(width, length));
            Mark(Line(width, length), Line(-width, length));
            Mark(Line(-width, length), Line(-width, -length));
            Mark(Line(-width, 0), Line(width, 0));
            Circle(Vector3.up * lineY, 9.15f, 0, 360, 64);
            field.Disc(2, Line(0, 0), .22f, 12);
            foreach (var sign in new[] { -1, 1 })
            {
                LinesAtEnd(20.16f, 16.5f);
                LinesAtEnd(9.16f, 5.5f);
                var spotZ = sign * (length - 11f);
                field.Disc(2, Line(0, spotZ), .19f, 12);
                Circle(Line(0, spotZ), 9.15f, sign > 0 ? 127f : -53f, sign > 0 ? 233f : 53f, 24);
                AddGoal(sign);
                foreach (var x in new[] { -1, 1 })
                {
                    var flag = Line(x * width, sign * length);
                    var angle = (x, sign) switch { (1, 1) => 180, (-1, 1) => 90, (1, -1) => 270, _ => 0 };
                    Circle(flag, 1.1f, angle, angle + 90f, 12);
                    field.Beam(2, flag, flag + Vector3.up * 2.35f, .09f, .09f);
                    field.Box(4, flag + new Vector3(.30f, 2.06f, 0), new Vector3(.60f, .47f, .055f));
                    field.Box(2, flag + new Vector3(.33f, 2.06f, 0), new Vector3(.60f, .09f, .061f));
                }

                void LinesAtEnd(float boxWidth, float boxDepth)
                {
                    var back = sign * length;
                    var inside = sign * (length - boxDepth);
                    Mark(Line(-boxWidth, back), Line(-boxWidth, inside));
                    Mark(Line(-boxWidth, inside), Line(boxWidth, inside));
                    Mark(Line(boxWidth, inside), Line(boxWidth, back));
                }
            }

            foreach (var z in new[] { -13f, 13f })
                AddDugout(z);
            field.Save(root, "Floodlit match pitch, markings, goal nets and dugouts", art);

            void Mark(Vector3 a, Vector3 b) => field.Mark(2, a, b, .22f);
            void Circle(Vector3 center, float radius, float from, float to, int pieces)
            {
                for (var i = 0; i < pieces; i++)
                    Mark(Point(i), Point(i + 1));
                Vector3 Point(int i)
                {
                    var radians = Mathf.Lerp(from, to, i / (float)pieces) * Mathf.Deg2Rad;
                    return center + new Vector3(Mathf.Sin(radians), 0, Mathf.Cos(radians)) * radius;
                }
            }

            void AddGoal(int direction)
            {
                const float crossbarHeight = 2.68f;
                const float uprightX = 4.04f;
                var front = direction * length;
                var rear = direction * (length + 3.3f);
                var bottom = PitchY + .02f;
                var high = bottom + crossbarHeight;
                field.Beam(2, new(-uprightX, high, front), new(uprightX, high, front), .20f, .20f);
                field.Beam(4, new(-uprightX, high - .28f, rear), new(uprightX, high - .28f, rear), .14f, .14f);
                foreach (var x in new[] { -uprightX, uprightX })
                {
                    field.Beam(2, new(x, bottom, front), new(x, high, front), .19f, .19f);
                    field.Beam(4, new(x, bottom, rear), new(x, high - .28f, rear), .15f, .15f);
                    field.Beam(2, new(x, high, front), new(x, high - .28f, rear), .13f, .13f);
                    for (var rung = 1; rung < 6; rung++)
                    {
                        var y = bottom + crossbarHeight * rung / 6;
                        field.Beam(5, new(x, y, front), new(x, y - .18f, rear), .036f, .036f);
                        field.Beam(5, new(-uprightX, y - .18f, rear), new(uprightX, y - .18f, rear), .036f, .036f);
                    }
                    for (var strand = 1; strand < 7; strand++)
                    {
                        var zz = Mathf.Lerp(front, rear, strand / 7f);
                        field.Beam(5, new(x, bottom, zz), new(x, high - .28f * strand / 7f, zz), .036f, .036f);
                    }
                }
                for (var strand = 1; strand < 17; strand++)
                {
                    var x = Mathf.Lerp(-uprightX, uprightX, strand / 17f);
                    field.Beam(5, new(x, bottom, rear), new(x, high - .28f, rear), .036f, .036f);
                    field.Beam(5, new(x, high, front), new(x, high - .28f, rear), .036f, .036f);
                }
            }

            void AddDugout(float z)
            {
                const float x = 44;
                field.Box(3, new(x, PitchY + .20f, z), new(4.5f, .4f, 15f));
                field.Box(6, new(x + 2.15f, PitchY + 1.65f, z), new(.18f, 3.3f, 15f));
                field.Box(4, new(x, PitchY + 3.5f, z), new(4.6f, .20f, 15.2f));
                field.Box(2, new(x - 2.23f, PitchY + 3.29f, z), new(.20f, .42f, 15.2f));
                foreach (var dz in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                    field.Beam(3, new(x - 2.15f, PitchY, z + dz), new(x - 2.15f, PitchY + 3.5f, z + dz), .15f, .15f);
                for (var seat = 0; seat < 10; seat++)
                {
                    var zz = z - 6.75f + seat * 1.5f;
                    field.Box(4, new(x + .6f, PitchY + .67f, zz), new(1, .28f, 1.23f));
                    field.Box(4, new(x + 1.03f, PitchY + 1.10f, zz), new(.20f, .9f, 1.23f));
                }
            }
        }

        static void BuildBowlBase(Transform root, Palette art)
        {
            var foundation = new Surface(art.Steel, art.Concrete);
            const float bottom = -23f;
            const float wall = StandDepth + 5;
            var edge = new List<Vector3>();
            for (var side = 0; side < 4; side++)
            {
                edge.Add(At(side, 0, wall, bottom));
                for (var corner = 0; corner <= 8; corner++)
                    edge.Add(Arc(side, corner / 8f, wall, bottom));
                var a = At(side, 0, -6, PitchY - .06f);
                var b = At(side, 1, -6, PitchY - .06f);
                var c = At(side, 1, 5, PitchY - .06f);
                var d = At(side, 0, 5, PitchY - .06f);
                foundation.Quad(1, a, b, c, d, true, 22, 2);
            }
            for (var i = 0; i < edge.Count; i++)
            {
                var a = edge[i];
                var b = edge[(i + 1) % edge.Count];
                var c = b + Vector3.up * (PitchY - bottom);
                var d = a + Vector3.up * (PitchY - bottom);
                foundation.Triangle(0, Vector3.up * bottom, b, a);
                foundation.Triangle(0, Vector3.up * (PitchY - .16f), a + Vector3.up * (PitchY - .16f - bottom),
                    b + Vector3.up * (PitchY - .16f - bottom));
                foundation.Quad(0, a, b, c, d);
            }
            foundation.Save(root, "Sealed charcoal foundation and perimeter concourse", art);
        }

        static void BuildStand(Transform root, Palette art, int side)
        {
            var structure = new Surface(art.Shade, art.Red, art.Concrete, art.Brick, art.Steel, art.Chalk, art.Gold,
                art.Bright, art.Seat, art.Ribbon, art.Lamp, art.Display, art.RoadDisplay);
            var end = side % 2 == 0;
            var kop = side == 0;
            var main = side == 1;
            var count = Rows[side];
            var columns = end ? 62 : 76;
            const string seatLetters = "THE KOP";
            var letterStart = (columns - (seatLetters.Length * 6 - 1)) / 2;
            var dy = (Heights[side] - PitchY - 6) / count;
            var depth = StandDepth / count;
            var step = Vector3.Distance(At(side, 0, 0, 0), At(side, 1, 0, 0)) / columns;
            var rotation = Rotation(side);
            var top = Heights[side] - 3f;
            var tiers = main ? new[] { 7, 14 } : kop ? Array.Empty<int>() : new[] { count / 2 };

            Panel(0, 0, 1, 0, PitchY, PitchY + 2.9f);
            Panel(5, 0, 1, -.052f, PitchY + 2.78f, PitchY + 3f);
            Panel(9, 0, 1, -.10f, PitchY + .53f, PitchY + 2.08f, repeatX: end ? 4 : 6);
            Panel(3, 0, 1, StandDepth + 4f, PitchY, top + 1.75f, outward: true, repeatX: 20, repeatY: 15);
            Panel(4, 0, 1, StandDepth + 4.1f, top + 1.75f, top + 3f, outward: true);
            Panel(0, 0, 1, StandDepth, top - 5, top + 1.5f);
            for (var row = 0; row < count; row++)
            {
                var d = row * depth;
                var y = PitchY + 3.0f + row * dy;
                var tierBreak = Array.IndexOf(tiers, row) >= 0;
                Panel(0, 0, 1, d, y - dy, y);
                Level(2, 0, 1, d, d + depth, y);
                if (tierBreak)
                {
                    Panel(9, 0, 1, d - .06f, y - 1.57f, y - .2f, repeatX: end ? 4 : 6);
                    continue;
                }

                for (var column = 0; column < columns; column++)
                {
                    var t = (column + .5f) / columns;
                    var aisle = kop ? column < 3 || column >= columns - 3 || (column % 12 == 3 && row is < 6 or >= 14)
                        : column % 13 is 0 or 1;
                    if (aisle)
                    {
                        Level(5, t - .33f / columns, t + .33f / columns, d + .08f, d + depth * .45f, y + .013f);
                        continue;
                    }
                    var letter = kop && AnfieldLettering.Pixel(seatLetters, column - letterStart, row - 7);
                    var color = letter ? 5 : (row * 5 + column * 3) % 13 < 5 ? 8 : 1;
                    structure.Seat(color, At(side, t, d + depth * .47f, y + .055f), step * .76f, depth * .31f, rotation);
                }
            }

            // Facing the pitch, the red and white scarf flags repeat in front of the single-tier Kop.
            if (kop)
            {
                for (var i = 0; i < 16; i++)
                {
                    var t = (i + .5f) / 16;
                    var h = PitchY + 3.7f;
                    Panel(1, t - .022f, t + .022f, -.18f, h - .89f, h);
                    Panel(5, t - .022f, t + .022f, -.21f, h - .57f, h - .36f);
                    Panel(6, t - .002f, t + .002f, -.23f, h - .89f, h - .76f);
                }
            }
            if (end)
            {
                var h = top + 3.2f;
                Panel(6, .234f, .766f, StandDepth - .61f, h - 4.2f, h + 6.8f);
                Panel(kop ? 11 : 12, .24f, .76f, StandDepth - .72f, h - 4f, h + 6.6f);
                Panel(4, .23f, .77f, StandDepth + .07f, h - 4.26f, h + 6.91f, outward: true);
            }

            // Extruded brick piers, lintels and arched window heads at the rear concourse.
            var bays = end ? 8 : 11;
            for (var i = 0; i < bays; i++)
            {
                var t = (i + .5f) / bays;
                var centerY = PitchY + 7.8f;
                var offset = StandDepth + 4.12f;
                var bayWidth = (end ? 84f : 114f) / bays;
                structure.Box(3, At(side, t + .48f / bays, offset, (top + PitchY) / 2),
                    new(1.5f, top - PitchY, 1.5f), rotation);
                for (var floor = 0; floor < (main ? 3 : 2); floor++)
                {
                    var p = At(side, t, offset, centerY + floor * 10f);
                    var radius = bayWidth * .30f;
                    var right = rotation * Vector3.right;
                    var outward = rotation * Vector3.forward;
                    var spring = p + Vector3.up * 2.75f;
                    structure.Box(4, p, new(radius * 2, 5.5f, .12f), rotation);
                    structure.Box(10, p + Vector3.up * .4f + outward * .1f, new(radius * 1.55f, 2.3f, .07f), rotation);
                    for (var arch = 0; arch < 8; arch++)
                    {
                        var a = spring + Arch(arch);
                        var b = spring + Arch(arch + 1);
                        structure.Triangle(4, spring, a, b);
                        structure.Beam(3, a + outward * .19f, b + outward * .19f, .44f, .57f);
                    }
                    Vector3 Arch(int point)
                    {
                        var angle = point / 8f * Mathf.PI;
                        return (right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * radius;
                    }
                }
            }
            structure.Save(root, StandNames[side] + " seats and brick concourse", art);

            void Panel(int material, float a, float b, float d, float y0, float y1, bool outward = false,
                float repeatX = 1, float repeatY = 1)
            {
                structure.Quad(material, At(side, a, d, y0), At(side, b, d, y0),
                    At(side, b, d, y1), At(side, a, d, y1), !outward, repeatX, repeatY);
            }
            void Level(int material, float a, float b, float d0, float d1, float y)
            {
                structure.Quad(material, At(side, a, d0, y), At(side, b, d0, y),
                    At(side, b, d1, y), At(side, a, d1, y), true);
            }
        }

        static void BuildCanopy(Transform root, Palette art, int side)
        {
            var roof = new Surface(art.Red, art.Shade, art.Chalk, art.Steel, art.Lamp);
            var h = Heights[side] + 5f;
            const float front = 3f;
            const float back = StandDepth + 5.7f;
            var bays = side % 2 == 0 ? 12 : 16;
            for (var i = 0; i < bays; i++)
            {
                var a = i / (float)bays;
                var b = (i + 1) / (float)bays;
                var mid = .5f * (a + b);
                var nose = At(side, a, front, h);
                var beam = At(side, a, back, h + 7f);
                roof.Quad(2, nose, At(side, b, front, h), At(side, b, back, h + 7),
                    beam);
                roof.Quad(1, nose + Vector3.up * .24f, At(side, b, front, h + .24f),
                    At(side, b, back, h + 7.24f), beam + Vector3.up * .24f, true);
                roof.Beam(0, nose, beam, .62f, .67f);
                roof.Beam(0, At(side, a, back - .4f, h + 7), At(side, a, back - .4f, h + 14), .75f, .75f);
                roof.Beam(0, At(side, a, front + 1, h + .25f), At(side, a, back, h + 14), .75f, .78f);
                roof.Beam(0, At(side, a, back, h + 7), At(side, b, back, h + 14), .5f, .53f);
                roof.Beam(0, At(side, a, back, h + 14), At(side, b, back, h + 14), .9f, .94f);
                roof.Beam(0, At(side, a, front - .1f, h), At(side, b, front - .1f, h), .82f, 1.12f);
                roof.Beam(1, At(side, a, front - .065f, h + .57f), At(side, b, front - .065f, h + .57f), .22f, .35f);
                roof.Box(3, At(side, mid, front + .4f, h - .83f), new(5.1f, .75f, .69f), Rotation(side));
                for (var lamp = -3; lamp <= 3; lamp++)
                    roof.Box(4, At(side, mid, front - .01f, h - .91f) + Rotation(side) * new Vector3(lamp * .64f, 0, 0),
                        new(.50f, .37f, .21f), Rotation(side));
            }
            roof.Save(root, StandNames[side] + " red steel truss canopy", art);
        }

        static void BuildCorner(Transform root, Palette art, int side)
        {
            var corner = new Surface(art.Shade, art.Brick, art.Steel, art.Red, art.Chalk, art.Lamp, art.Ribbon);
            for (var strip = 0; strip < 10; strip++)
            {
                var a = strip / 10f;
                var b = (strip + 1) / 10f;
                var wall = StandDepth + 3.9f;
                var topA = Mathf.Lerp(Heights[side], Heights[(side + 1) % 4], a) - 3f;
                var topB = Mathf.Lerp(Heights[side], Heights[(side + 1) % 4], b) - 3f;
                corner.Quad(1, Arc(side, a, wall, PitchY), Arc(side, b, wall, PitchY),
                    Arc(side, b, wall, topB), Arc(side, a, wall, topA), false, 2, 12);
                corner.Quad(0, Arc(side, a, 0, PitchY), Arc(side, b, 0, PitchY),
                    Arc(side, b, 0, PitchY + 3), Arc(side, a, 0, PitchY + 3), true);
                corner.Quad(6, Arc(side, a, -.06f, PitchY + .5f), Arc(side, b, -.06f, PitchY + .5f),
                    Arc(side, b, -.06f, PitchY + 2.08f), Arc(side, a, -.06f, PitchY + 2.08f), true);
                for (var terrace = 0; terrace < 9; terrace++)
                {
                    var near = terrace * StandDepth / 9;
                    var far = near + StandDepth / 9;
                    var highA = Mathf.Lerp(PitchY + 3, topA, terrace / 8f);
                    var highB = Mathf.Lerp(PitchY + 3, topB, terrace / 8f);
                    var lowA = Mathf.Lerp(PitchY + 3, topA, Mathf.Max(0, terrace - 1) / 8f);
                    var lowB = Mathf.Lerp(PitchY + 3, topB, Mathf.Max(0, terrace - 1) / 8f);
                    if (terrace != 0)
                        corner.Quad(0, Arc(side, a, near, lowA), Arc(side, b, near, lowB),
                            Arc(side, b, near, highB), Arc(side, a, near, highA), true);
                    corner.Quad(terrace % 4 == 0 ? 4 : 3, Arc(side, a, near, highA), Arc(side, b, near, highB),
                        Arc(side, b, far, highB), Arc(side, a, far, highA), true);
                }
            }

            // An enclosed end wall covers the different aisle and corner stair profiles on each junction.
            foreach (var at in new[] { 0f, 1f })
                for (var step = 0; step < 9; step++)
                {
                    var near = step * StandDepth / 9f;
                    var far = near + StandDepth / 9f + .06f;
                    var adjacent = at == 0 ? side : (side + 1) % 4;
                    var h = Mathf.Lerp(PitchY + 3, Heights[adjacent] - 3, step / 8f);
                    var y = (PitchY + h) * .5f;
                    var a = Arc(side, at, near, y);
                    var b = Arc(side, at, far, y);
                    corner.Beam(0, a, b, .8f, h - PitchY);
                }

            var basePoint = Arc(side, .5f, StandDepth + 1.1f, PitchY);
            var topPoint = new Vector3(basePoint.x, 64 + (side % 2) * 2f, basePoint.z);
            var facing = Vector3.ProjectOnPlane(-topPoint, Vector3.up).normalized;
            var rotation = Quaternion.LookRotation(facing);
            var right = rotation * Vector3.right;
            var forward = rotation * Vector3.forward;
            for (var leg = -1; leg <= 1; leg += 2)
            {
                var ground = basePoint + right * leg * 2.15f;
                var peak = topPoint + right * leg * 1.18f;
                corner.Beam(2, ground, peak, .74f, .74f);
                for (var section = 0; section < 11; section++)
                {
                    var a = Vector3.Lerp(ground, peak, section / 11f);
                    var b = Vector3.Lerp(ground, peak, (section + 1) / 11f);
                    corner.Beam(3, a, b - right * leg * Mathf.Lerp(4.3f, 2.36f, (section + 1) / 11f),
                        .32f, .32f);
                }
            }
            corner.Box(2, topPoint - Vector3.up * 2.5f, new(12, 5.8f, 1.22f), rotation);
            corner.Box(3, topPoint + Vector3.up * .6f, new(12.65f, .45f, 1.49f), rotation);
            for (var row = 0; row < 3; row++)
                for (var lens = 0; lens < 8; lens++)
                {
                    var p = topPoint + right * ((lens - 3.5f) * 1.41f) + Vector3.down * (row * 1.55f + .73f)
                        + forward * .72f;
                    corner.Box(4, p, new(1.17f, 1.13f, .35f), rotation);
                    corner.Box(5, p + forward * .22f, new(.94f, .91f, .25f), rotation);
                }
            var group = corner.Save(root, StandNames[side] + " corner terrace and floodlight tower", art);
            var fixture = new GameObject(StandNames[side] + " pitch fill");
            fixture.transform.SetParent(group.transform, false);
            fixture.transform.SetLocalPositionAndRotation(topPoint + facing, Quaternion.LookRotation(-topPoint + Vector3.up * PitchY));
            var light = fixture.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = Palette.ColorOf("FFEBD4");
            light.range = 170f;
            light.spotAngle = 85f;
            light.innerSpotAngle = 52f;
            light.intensity = 38f;
            light.shadows = LightShadows.None;
        }

        sealed class Surface
        {
            readonly Material[] materials;
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<int>[] faces;

            public Surface(params Material[] materials)
            {
                this.materials = materials;
                faces = materials.Select(_ => new List<int>()).ToArray();
            }

            public void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool reverse = false,
                float u = 1, float v = 1)
            {
                var first = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                uv.Add(Vector2.zero);
                uv.Add(new Vector2(u, 0));
                uv.Add(new Vector2(u, v));
                uv.Add(new Vector2(0, v));
                var target = faces[material];
                target.Add(first);
                target.Add(first + (reverse ? 2 : 1));
                target.Add(first + (reverse ? 1 : 2));
                target.Add(first);
                target.Add(first + (reverse ? 3 : 2));
                target.Add(first + (reverse ? 2 : 3));
            }

            public void Triangle(int material, Vector3 a, Vector3 b, Vector3 c)
            {
                var target = faces[material];
                target.Add(vertices.Count);
                target.Add(vertices.Count + 1);
                target.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                uv.Add(Vector2.zero);
                uv.Add(Vector2.right);
                uv.Add(Vector2.up);
            }

            public void Box(int material, Vector3 center, Vector3 size, Quaternion? orientation = null)
            {
                var half = size * .5f;
                var rotation = orientation ?? Quaternion.identity;
                Vector3 P(float x, float y, float z) => center + rotation * Vector3.Scale(half, new Vector3(x, y, z));
                var a = P(-1, -1, -1);
                var b = P(1, -1, -1);
                var c = P(1, -1, 1);
                var d = P(-1, -1, 1);
                var e = P(-1, 1, -1);
                var f = P(1, 1, -1);
                var g = P(1, 1, 1);
                var h = P(-1, 1, 1);
                Quad(material, a, b, c, d);
                Quad(material, e, h, g, f);
                Quad(material, a, e, f, b);
                Quad(material, d, c, g, h);
                Quad(material, a, d, h, e);
                Quad(material, b, f, g, c);
            }

            public void Seat(int material, Vector3 origin, float width, float depth, Quaternion rotation)
            {
                var half = width * .5f;
                Vector3 P(float x, float y, float z) => origin + rotation * new Vector3(x, y, z);
                Quad(material, P(-half, .15f, -depth), P(-half, .22f, depth), P(half, .22f, depth), P(half, .15f, -depth));
                Quad(material, P(-half, .22f, depth), P(-half * .9f, 1.18f, depth * 1.13f),
                    P(half * .9f, 1.18f, depth * 1.13f), P(half, .22f, depth));
                Quad(material, P(-half, 0, -depth), P(-half, .15f, -depth), P(half, .15f, -depth), P(half, 0, -depth));
            }

            public void Beam(int material, Vector3 a, Vector3 b, float width, float height)
            {
                var axis = b - a;
                var up = Mathf.Abs(Vector3.Dot(axis.normalized, Vector3.up)) > .97f ? Vector3.forward : Vector3.up;
                Box(material, (a + b) * .5f, new Vector3(width, height, axis.magnitude), Quaternion.LookRotation(axis, up));
            }

            public void Top(int material, float x0, float z0, float x1, float z1, float y, float u, float v)
            {
                Quad(material, new(x0, y, z0), new(x1, y, z0), new(x1, y, z1), new(x0, y, z1), true, u, v);
            }

            public void Mark(int material, Vector3 a, Vector3 b, float thickness)
            {
                var right = Vector3.Cross(Vector3.up, b - a).normalized * (.5f * thickness);
                Quad(material, a - right, b - right, b + right, a + right);
            }

            public void Disc(int material, Vector3 center, float radius, int pieces)
            {
                var previous = center + Vector3.forward * radius;
                for (var piece = 1; piece <= pieces; piece++)
                {
                    var next = center + Quaternion.Euler(0, piece * 360f / pieces, 0) * Vector3.forward * radius;
                    Triangle(material, center, previous, next);
                    previous = next;
                }
            }

            public GameObject Save(Transform root, string name, Palette palette)
            {
                var used = Enumerable.Range(0, faces.Length).Where(i => faces[i].Count != 0).ToArray();
                var mesh = new Mesh
                {
                    name = name,
                    indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = used.Length;
                for (var i = 0; i < used.Length; i++)
                    mesh.SetTriangles(faces[used[i]], i, false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var target = new GameObject(name);
                target.transform.SetParent(root, false);
                target.AddComponent<MeshFilter>().sharedMesh = palette.Save(mesh);
                var renderer = target.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = used.Select(i => materials[i]).ToArray();
                // The near gameplay objects retain their own shadows. The remote stands should not shade the level.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return target;
            }
        }
    }
}
