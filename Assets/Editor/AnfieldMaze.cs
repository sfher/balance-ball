using System;
using System.Linq;
using UnityEngine;
using static BalanceBall.EditorTools.AnfieldDress;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldMaze
    {
        const float HomeFloor = 9f;
        const float MuseumFloor = 16.5f;
        static readonly Vector3[] Cardinal = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

        public static void Build(AnfieldDress art, WhiteboxLevel level, Transform[] objects)
        {
            foreach (var oldMesh in new[]
            {
                "Dressing room lockers, benches and hanging kits",
                "Press and player lounge benches, water stations and boards",
                "Player tunnel portal rails and lintels", "Entry channel portal",
                "Two-sided teal tunnel door and brass handle", "Brass key blade, bow and teeth",
            })
                art.HideMesh(oldMesh);

            int lampNumber = 0, lightCount = 0;
            foreach (bool upper in new[] { false, true })
            {
                var floorName = upper ? "upper" : "lower";
                var storey = objects.Single(t => t.name == $"02 Tower maze {floorName} level");
                var walls = storey.Cast<Transform>().Where(t => t.name == "Wall").ToArray();
                var shell = new AnfieldMesh();
                var floor = new AnfieldMesh();
                var roof = new AnfieldMesh();
                foreach (Transform child in storey)
                {
                    switch (child.name)
                    {
                        case "Wall":
                            art.Hide(child);
                            Wall(shell, child, upper);
                            break;
                        case "Maze floor":
                            art.Hide(child);
                            Floor(floor, child, walls, upper);
                            break;
                        case "Maze ceiling":
                            art.Hide(child);
                            Ceiling(roof, child, upper);
                            break;
                        case "Maze wall lamp":
                            art.Hide(child);
                            Lantern(art, child, ++lampNumber);
                            break;
                        case "Maze lamp light":
                            var light = child.GetComponent<Light>();
                            light.color = new Color32(255, 212, 162, 255);
                            light.intensity = upper ? 3.5f : 3.8f;
                            lightCount++;
                            break;
                    }
                }
                art.Install($"Anfield {floorName} wall panels and pilasters", shell);
                art.Install($"Anfield {floorName} stone and carpet runners", floor);
                art.Install($"Anfield {floorName} roof beams and light troughs", roof);
            }
            if (lampNumber != 23 || lightCount != lampNumber)
                throw new InvalidOperationException($"Maze lantern anchors/lights are {lampNumber}/{lightCount}, expected 23/23.");

            var entry = objects.Single(t => t.name == "Tower entrance");
            art.Hide(entry);
            var landing = new AnfieldMesh();
            landing.Frame(entry.position, entry.rotation);
            landing.Box(Concrete, Vector3.zero, entry.lossyScale);
            landing.Box(Wine, new(0, .325f, 0), new(1.7f, .01f, 4.75f));
            foreach (int sign in new[] { -1, 1 })
            {
                landing.Box(Gold, new(sign * .78f, .334f, 0), new(.036f, .009f, 4.75f));
                landing.Box(Red, new(sign * 1.95f, .318f, 0), new(.10f, .025f, 4.75f));
            }
            art.Install("Entrance landing runner", landing);
            Portal(art, "main entrance", new(0, HomeFloor, -24.13f));
            Portal(art, "lift", new(-12, HomeFloor, -12.39f));
            Portal(art, "players exit", new(0, MuseumFloor, 15.79f));
            Rooms(art);
            Hatch(art, level.spiralRuins.liftHatch.transform);
            DoorsAndKeys(art, level);
        }

        static void Wall(AnfieldMesh m, Transform wall, bool upper)
        {
            m.Frame(wall.position, wall.rotation);
            var d = wall.lossyScale;
            var bottom = -d.y * .5f;
            var cap = d.y * .5f;
            bool raised = wall.position.y + bottom > (upper ? MuseumFloor : HomeFloor) + 2.5f;
            m.Box(upper ? Marble : White, Vector3.zero, d);
            if (!raised)
            {
                float height = upper ? .30f : 1.27f;
                m.Box(Wine, new(0, bottom + height * .5f, 0), new(d.x + .032f, height, d.z));
                if (!upper)
                    for (var panel = -1; panel <= 1; panel++)
                        m.Box(Red, new(0, bottom + .68f, panel * 1.3f), new(d.x + .046f, 1.04f, 1.225f));
                m.Box(Gold, new(0, bottom + height + .016f, 0), new(d.x + .073f, .069f, d.z));
                m.Box(Steel, new(0, bottom + .064f, 0), new(d.x + .068f, .128f, d.z));
            }
            m.Box(upper ? Gold : Steel, new(0, cap - .11f, 0), new(d.x + .055f, .16f, d.z));
            m.Box(upper ? Wine : Red, new(0, cap - .228f, 0), new(d.x + .039f, .072f, d.z));
            foreach (int side in new[] { -1, 1 })
            {
                float z = 1.84f * side;
                m.Box(upper ? Marble : Wine, new(0, 0, z), new(d.x + .081f, d.y, .169f));
                m.Box(upper ? Gold : Red, new(0, 0, z), new(d.x + .095f, d.y, .061f));
                m.Box(upper ? Gold : Steel, new(0, cap - .148f, z), new(d.x + .116f, .23f, .27f));
            }
        }

        static void Floor(AnfieldMesh m, Transform tile, Transform[] walls, bool upper)
        {
            var foot = tile.position + Vector3.up * tile.lossyScale.y * .5f;
            m.Frame(foot, Quaternion.identity);
            m.Box(Concrete, Vector3.down * .32f, tile.lossyScale);
            int fabric = upper ? Red : Wine;
            const float radius = .77f;
            m.Box(fabric, new(0, .007f, 0), new(radius * 2, .014f, radius * 2));
            // Derive the carpet junctions from the actual solid wall faces, preserving dead ends and the lift shaft.
            foreach (var dir in Cardinal)
            {
                var edge = foot + dir * 2;
                bool blocked = walls.Any(w => Mathf.Abs(w.position.x - edge.x) < .05f &&
                    Mathf.Abs(w.position.z - edge.z) < .05f && w.position.y - w.lossyScale.y * .5f < foot.y + .5f);
                m.Frame(foot, Quaternion.LookRotation(dir));
                if (blocked)
                {
                    m.Box(Gold, new(0, .015f, radius - .024f), new(1.51f, .004f, .039f));
                    continue;
                }
                float length = 2 - radius;
                m.Box(fabric, new(0, .007f, radius + length * .5f), new(radius * 2, .014f, length));
                foreach (int side in new[] { -1, 1 })
                {
                    m.Box(Gold, new(side * .741f, .015f, radius + length * .5f), new(.032f, .004f, length));
                    m.Box(upper ? Wine : Red, new(side * .68f, .015f, radius + length * .5f), new(.042f, .004f, length));
                }
            }
        }

        static void Ceiling(AnfieldMesh m, Transform ceiling, bool upper)
        {
            var underside = ceiling.position - Vector3.up * .17f;
            bool hall = underside.y > (upper ? MuseumFloor : HomeFloor) + 6f;
            m.Frame(underside, Quaternion.identity);
            m.Box(Steel, Vector3.up * .17f, ceiling.lossyScale);
            m.Box(upper ? Marble : Concrete, Vector3.down * .007f, new(3.84f, .014f, 3.78f));
            foreach (int sign in new[] { -1, 1 })
            {
                m.Box(Steel, new(sign * 1.80f, -.047f, 0), new(.15f, .095f, 4));
                m.Box(upper ? Gold : Wine, new(sign * .84f, -.048f, 0), new(.37f, .083f, 3.28f));
                m.Box(Lamp, new(sign * .84f, -.094f, 0), new(.19f, .022f, 3.07f));
            }
            if (!hall)
                return;
            m.Beam(Red, new(0, -.15f, -1.84f), new(0, -.15f, 1.84f), .11f, .11f);
            m.Beam(Red, new(0, -.68f, -1.84f), new(0, -.68f, 1.84f), .14f, .14f);
            for (var i = 0; i < 8; i++)
            {
                float z = -1.84f + i * .46f;
                m.Beam(Steel, new(0, i % 2 == 0 ? -.15f : -.68f, z),
                    new(0, i % 2 == 0 ? -.68f : -.15f, z + .46f), .078f, .078f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                var p = new Vector3(0, -.71f, side * 1.12f);
                m.Tube(Steel, p, p - Vector3.up * .23f, .195f);
                m.Tube(Lamp, p - Vector3.up * .23f, p - Vector3.up * .26f, .162f);
            }
        }

        static void Lantern(AnfieldDress art, Transform anchor, int number)
        {
            var m = new AnfieldMesh();
            m.Frame(anchor.position, anchor.rotation);
            m.Box(Steel, new(0, 0, -.062f), new(.267f, .536f, .087f));
            m.Box(Gold, new(0, 0, -.012f), new(.212f, .444f, .018f));
            m.Beam(Steel, new(0, -.16f, -.04f), new(0, -.245f, .155f), .058f, .058f);
            var axis = new Vector3(0, 0, .108f);
            m.Tube(Lamp, axis - Vector3.up * .181f, axis + Vector3.up * .178f, .14f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                var p = axis + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * .151f;
                m.Tube(Steel, p - Vector3.up * .205f, p + Vector3.up * .205f, .012f, 5);
            }
            foreach (var sign in new[] { -1, 1 })
            {
                var p = axis + Vector3.up * sign * .191f;
                m.Tube(Gold, p - Vector3.up * .026f, p + Vector3.up * .026f, .167f);
                m.Tube(Steel, p + Vector3.up * sign * .025f, p + Vector3.up * sign * .082f, .186f);
                m.Tube(Gold, p + Vector3.up * sign * .082f, p + Vector3.up * sign * .147f, .051f);
            }
            art.Install($"Anfield lantern {number:00}", m);
        }

        static void Portal(AnfieldDress art, string destination, Vector3 foot)
        {
            var m = new AnfieldMesh();
            m.Frame(foot, Quaternion.identity);
            foreach (var side in new[] { -1, 1 })
            {
                m.Box(Wine, new(side * 1.852f, 1.56f, 0), new(.258f, 3.12f, .24f));
                m.Box(Gold, new(side * 1.781f, 1.55f, -.13f), new(.048f, 2.98f, .032f));
                m.Box(Steel, new(side * 1.852f, .18f, 0), new(.31f, .36f, .285f));
                m.Box(White, new(side * 1.852f, 2.945f, -.015f), new(.327f, .38f, .312f));
            }
            m.Box(Wine, new(0, 2.965f, 0), new(3.81f, .51f, .235f));
            m.Box(Gold, new(0, 2.952f, -.137f), new(3.22f, .485f, .062f));
            m.Sign(art.Sign("THIS IS ANFIELD"), new(0, 2.952f, -.175f), 3.16f, .444f);
            m.Box(Lamp, new(0, 2.697f, 0), new(2.78f, .025f, .142f));
            art.Install("THIS IS ANFIELD - " + destination, m);
        }

        static void Rooms(AnfieldDress art)
        {
            var home = new AnfieldMesh();
            var gallery = new AnfieldMesh();
            Lockers(home, art, new(2, HomeFloor, -22), Vector3.right, 0);
            Lockers(home, art, new(-8, HomeFloor, -24), Vector3.back, 1);
            Lockers(home, art, new(8, HomeFloor, -16), Vector3.forward, 2);
            Lockers(home, art, new(14, HomeFloor, -18), Vector3.right, 0);
            Tactics(home, new(-14, HomeFloor, -18), Vector3.left);
            Tactics(home, new(6, HomeFloor, -18), Vector3.right);
            HonourWall(home, art, new(8, HomeFloor, -24), Vector3.back, false);
            HonourWall(home, art, new(-8, HomeFloor, -12), Vector3.forward, false);
            Heritage(home, art, new(-12, HomeFloor, -24), Vector3.back, "ANFIELD  ·  1892");
            Heritage(home, art, new(8, HomeFloor, -20), Vector3.forward, "THE KOP");
            Heritage(home, art, new(2, HomeFloor, -14), Vector3.right, "LFC");
            Press(gallery, art, new(-8, MuseumFloor, 0), Vector3.forward);
            Press(gallery, art, new(-12, MuseumFloor, -4), Vector3.forward);
            HonourWall(gallery, art, new(-12, MuseumFloor, 16), Vector3.forward, true);
            HonourWall(gallery, art, new(0, MuseumFloor, 0), Vector3.forward, true);
            HonourWall(gallery, art, new(2, MuseumFloor, 14), Vector3.right, true);
            Heritage(gallery, art, new(-8, MuseumFloor, 16), Vector3.forward, "THE KOP");
            Heritage(gallery, art, new(-4, MuseumFloor, -8), Vector3.back, "ANFIELD  ·  1892");
            Heritage(gallery, art, new(-14, MuseumFloor, 2), Vector3.left, "LFC");
            HallBanners(home, art, new(4, HomeFloor, -4), Vector3.forward);
            HallBanners(gallery, art, new(-8, MuseumFloor, 8), Vector3.forward);
            art.Install("Home changing bays, red kits and six-cup honour wall", home);
            art.Install("Anfield press desks, microphones and trophy vitrines", gallery);
        }

        // The back of each bay sits on the inner face of the 38 cm structural wall.
        static void Bay(AnfieldMesh m, Vector3 wallCenter, Vector3 outward)
        {
            m.Frame(wallCenter - outward * .255f, Quaternion.LookRotation(outward));
        }

        static void Lockers(AnfieldMesh m, AnfieldDress art, Vector3 wallCenter, Vector3 outward, int variant)
        {
            Bay(m, wallCenter, outward);
            m.Box(Wood, new(0, 1.28f, -.055f), new(3.26f, 2.38f, .11f));
            m.Box(Wine, new(0, 2.46f, -.21f), new(3.34f, .17f, .44f));
            m.Box(Gold, new(0, 2.552f, -.201f), new(3.38f, .024f, .434f));
            for (int divider = 0; divider <= 4; divider++)
            {
                float x = -.81f * 2 + divider * .81f;
                m.Box(Wood, new(x, 1.372f, -.194f), new(.064f, 2.1f, .358f));
                m.Box(Red, new(x, 1.372f, -.384f), new(.056f, 2.1f, .023f));
            }
            m.Box(Wood, new(0, 2.003f, -.2f), new(3.26f, .052f, .40f));
            m.Box(Leather(variant), new(0, .486f, -.445f), new(3.35f, .139f, .476f));
            m.Box(Wood, new(0, .379f, -.401f), new(3.35f, .093f, .518f));
            m.Box(Wood, new(0, .118f, -.366f), new(3.35f, .055f, .50f));
            foreach (var leg in new[] { -1.515f, 0f, 1.515f })
                m.Box(Steel, new(leg, .18f, -.39f), new(.071f, .36f, .35f));
            string[] shirts = { "11", "8", "9", "10", "21", "18" };
            for (var i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .81f;
                m.Box(Wine, new(x, 1.26f, -.121f), new(.743f, 1.394f, .037f));
                m.Box(Lamp, new(x, 1.94f, -.29f), new(.48f, .023f, .073f));
                m.Box(Bright, new(x, 2.175f, -.225f), new(.552f, .209f, .19f));
                m.Box(White, new(x, 2.175f, -.324f), new(.135f, .18f, .013f));
                m.Beam(Gold, new(x, 1.81f, -.204f), new(x, 1.94f, -.204f), .023f, .022f);
                m.Box(Red, new(x, 1.355f, -.257f), new(.453f, .766f, .107f));
                m.Box(Bright, new(x, 1.01f, -.32f), new(.449f, .035f, .025f));
                var number = shirts[(i + variant) % shirts.Length];
                Digits(m, number, new(x, 1.36f, -.32f), .031f);
                foreach (int sign in new[] { -1, 1 })
                {
                    var sleeve = Quaternion.Euler(0, 0, -sign * 28f);
                    m.Box(Red, new(x + sign * .236f, 1.584f, -.246f), new(.209f, .249f, .118f), sleeve);
                    m.Box(White, new(x + sign * .321f, 1.542f, -.245f), new(.035f, .245f, .125f), sleeve);
                    m.Beam(White, new(x, 1.64f, -.322f), new(x + sign * .095f, 1.745f, -.322f), .037f, .026f);
                    var shoe = new Vector3(x + sign * .101f, .213f, -.445f);
                    m.Box(Steel, shoe, new(.156f, .127f, .304f));
                    m.Box(White, shoe - Vector3.up * .051f, new(.164f, .027f, .314f));
                    m.Box(Gold, shoe + Vector3.up * .068f, new(.131f, .012f, .039f));
                }
            }

            static int Leather(int variant) => variant % 2 == 0 ? Red : Wine;
        }

        static void Digits(AnfieldMesh m, string number, Vector3 center, float pixel)
        {
            int columns = number.Length * 6 - 1;
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < columns; x++)
                    if (AnfieldLettering.Pixel(number, x, y))
                        m.Box(Gold, center + new Vector3((x - (columns - 1) * .5f) * pixel, (y - 3) * pixel, 0),
                            new(pixel * 1.01f, pixel * 1.01f, .014f));
        }

        static void Tactics(AnfieldMesh m, Vector3 wall, Vector3 outward)
        {
            Bay(m, wall, outward);
            m.Box(Wood, new(0, 1.645f, -.036f), new(2.46f, 1.41f, .103f));
            m.Box(Steel, new(0, 1.645f, -.099f), new(2.34f, 1.29f, .036f));
            m.Box(White, new(0, 1.64f, -.129f), new(.022f, 1.10f, .015f));
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(White, new(0, 1.64f + side * .54f, -.128f), new(2.11f, .018f, .015f));
                m.Box(White, new(side * 1.045f, 1.64f, -.129f), new(.018f, 1.09f, .015f));
                m.Box(White, new(side * .77f, 1.64f, -.129f), new(.018f, .55f, .015f));
                foreach (int edge in new[] { -1, 1 })
                    m.Box(White, new(side * .908f, 1.64f + edge * .27f, -.129f), new(.288f, .018f, .015f));
                foreach (var marker in new[] { new Vector2(.915f, 0), new(.65f, -.225f), new(.65f, .225f),
                    new(.41f, -.36f), new(.41f, .36f), new(.41f, 0), new(.181f, .17f), new(.181f, -.17f) })
                {
                    var p = new Vector3(side * marker.x, 1.64f + marker.y, -.145f);
                    m.Tube(side < 0 ? Bright : White, p, p + Vector3.back * .04f, .043f);
                }
            }
        }

        static void HonourWall(AnfieldMesh m, AnfieldDress art, Vector3 wall, Vector3 outward, bool glass)
        {
            Bay(m, wall, outward);
            m.Box(glass ? Marble : Wood, new(0, 1.455f, -.048f), new(3.41f, 2.09f, .105f));
            m.Box(Wine, new(0, 1.51f, -.127f), new(3.26f, 1.76f, .065f));
            m.Box(Gold, new(0, .882f, -.255f), new(3.38f, .065f, .40f));
            m.Box(White, new(0, .815f, -.251f), new(3.35f, .082f, .412f));
            m.Box(Lamp, new(0, 2.185f, -.283f), new(3.08f, .054f, .24f));
            m.Sign(art.Sign("ANFIELD  ·  EST. 1892"), new(0, 2.344f, -.29f), 2.96f, .298f);
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * .51f;
                var basePoint = new Vector3(x, .923f, -.302f);
                m.Box(Steel, basePoint + Vector3.up * .058f, new(.303f, .117f, .256f));
                m.Box(Gold, basePoint + new Vector3(0, .057f, -.13f), new(.212f, .063f, .018f));
                Cup(m, basePoint + Vector3.up * .123f, glass ? Silver : Gold);
                m.Box(Gold, new(x, 1.982f, -.172f), new(.071f, .071f, .02f), Quaternion.Euler(0, 0, 45));
            }
            if (glass)
            {
                m.Box(Glass, new(0, 1.543f, -.48f), new(3.26f, 1.24f, .012f));
                foreach (int side in new[] { -1, 1 })
                {
                    m.Box(Gold, new(side * 1.644f, 1.543f, -.305f), new(.062f, 1.305f, .395f));
                    m.Box(Silver, new(side * .523f, 1.543f, -.48f), new(.025f, 1.24f, .028f));
                }
            }
        }

        static void Cup(AnfieldMesh m, Vector3 p, int metal)
        {
            m.Tube(metal, p, p + Vector3.up * .047f, .14f, 12);
            m.Tube(metal, p + Vector3.up * .046f, p + Vector3.up * .205f, .042f);
            m.Tube(metal, p + Vector3.up * .183f, p + Vector3.up * .248f, .089f);
            m.Tube(metal, p + Vector3.up * .239f, p + Vector3.up * .557f, .122f, 12);
            m.Tube(metal, p + Vector3.up * .55f, p + Vector3.up * .60f, .144f, 12);
            m.Tube(Wine, p + Vector3.up * .599f, p + Vector3.up * .603f, .12f, 12);
            foreach (int side in new[] { -1, 1 })
            {
                var a = p + new Vector3(side * .105f, .28f, 0);
                var b = p + new Vector3(side * .204f, .511f, 0);
                var c = p + new Vector3(side * .211f, .679f, 0);
                var d = p + new Vector3(side * .147f, .685f, 0);
                m.Tube(metal, a, b, .021f);
                m.Tube(metal, b, c, .022f);
                m.Tube(metal, c, d, .023f);
                m.Tube(metal, d, p + new Vector3(side * .108f, .552f, 0), .018f);
            }
        }

        static void Heritage(AnfieldMesh m, AnfieldDress art, Vector3 wall, Vector3 outward, string text)
        {
            Bay(m, wall, outward);
            m.Box(Gold, new(0, 1.671f, -.061f), new(2.84f, 1.603f, .075f));
            m.Box(Wine, new(0, 1.671f, -.105f), new(2.756f, 1.52f, .034f));
            m.Bird(Gold, new(0, 1.917f, -.139f), .67f);
            m.Sign(art.Sign(text), new(0, 1.365f, -.15f), text == "LFC" ? .74f : 1.83f, .32f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(Red, new(side * 1.118f, 1.668f, -.156f), new(.252f, 1.454f, .045f));
                for (int stripe = 0; stripe < 5; stripe++)
                    m.Box(White, new(side * 1.118f, 1.125f + stripe * .277f, -.189f), new(.253f, .082f, .02f));
            }
        }

        static void Press(AnfieldMesh m, AnfieldDress art, Vector3 wall, Vector3 outward)
        {
            Bay(m, wall, outward);
            m.Box(Steel, new(0, 1.56f, -.043f), new(3.46f, 2.385f, .107f));
            m.Box(Wine, new(0, 1.56f, -.117f), new(3.376f, 2.293f, .068f));
            for (var row = 0; row < 4; row++)
                for (var column = 0; column < 5; column++)
                {
                    float x = (column - 2) * .643f;
                    float y = 1.23f + row * .406f;
                    m.Box((row + column) % 2 == 0 ? Red : Wine, new(x, y, -.172f), new(.625f, .382f, .033f));
                    if ((row + column) % 2 == 0)
                        m.Sign(art.Sign("LFC"), new(x, y, -.196f), .410f, .209f);
                    else
                        m.Bird(White, new(x, y, -.198f), .265f);
                }
            m.Box(Wood, new(0, .54f, -.44f), new(2.90f, .826f, .505f));
            m.Box(Steel, new(0, .967f, -.47f), new(3.06f, .097f, .62f));
            m.Box(Red, new(0, .582f, -.709f), new(2.79f, .612f, .033f));
            m.Sign(art.Sign("ANFIELD"), new(0, .593f, -.739f), 1.28f, .291f);
            foreach (int side in new[] { -1, 1 })
            {
                var basePoint = new Vector3(side * .69f, 1.032f, -.584f);
                m.Tube(Steel, basePoint, basePoint + Vector3.up * .043f, .137f);
                var tip = basePoint + new Vector3(-side * .123f, .391f, .164f);
                m.Tube(Silver, basePoint + Vector3.up * .037f, tip, .023f);
                m.Tube(Rubber, tip, tip + Vector3.forward * .147f, .074f);
                m.Box(White, basePoint + new Vector3(0, .251f, .092f), new(.142f, .115f, .137f));
                m.Box(Gold, new(side * 1.306f, .611f, -.733f), new(.043f, .506f, .02f));
            }
        }

        static void HallBanners(AnfieldMesh m, AnfieldDress art, Vector3 wall, Vector3 outward)
        {
            Bay(m, wall, outward);
            m.Box(Wine, new(2f, 4.74f, -.045f), new(7.95f, 1.89f, .098f));
            m.Sign(art.Sign("YOU'LL NEVER WALK ALONE"), new(2f, 4.735f, -.107f), 7.2f, .942f);
            foreach (int sign in new[] { -1, 1 })
                m.Box(White, new(2f, 4.74f + sign * .778f, -.117f), new(7.95f, .086f, .032f));
        }

        static void Hatch(AnfieldDress art, Transform deck)
        {
            art.Hide(deck);
            var m = new AnfieldMesh();
            m.Frame(deck.position, deck.rotation);
            m.Box(Steel, Vector3.zero, deck.lossyScale);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(side < 0 ? Wine : Red, new(side * .888f, .327f, 0), new(1.738f, .025f, 3.52f));
                m.Box(Gold, new(side * 1.80f, .325f, 0), new(.085f, .034f, 3.68f));
                m.Box(Gold, new(0, .325f, side * 1.80f), new(3.68f, .034f, .085f));
                for (int i = -3; i <= 3; i++)
                {
                    m.Box(Gold, new(side * 1.52f, .347f, i * .44f), new(.193f, .013f, .061f),
                        Quaternion.Euler(0, 40, 0));
                    m.Box(Rubber, new(side * 1.127f, .342f, i * .44f), new(.482f, .009f, .022f),
                        Quaternion.Euler(0, 40, 0));
                }
            }
            m.Ring(White, new(0, .363f, 0), .784f, .071f);
            m.Ring(Gold, new(0, .36f, 0), .885f, .032f);
            m.Box(White, new(0, .35f, 0), new(.047f, .012f, 3.491f));
            m.Disc(White, new(0, .366f, 0), .143f);
            art.Install("LFC collecting hatch", m, deck);
        }

        static void DoorsAndKeys(AnfieldDress art, WhiteboxLevel level)
        {
            var frames = new AnfieldMesh();
            int index = 0;
            foreach (var door in level.lockedDoors)
            {
                var panel = door.GetComponent<PermanentDoor>().doorPanel;
                art.Hide(panel);
                var leaf = new AnfieldMesh();
                var d = panel.lossyScale;
                leaf.Frame(panel.position, panel.rotation);
                leaf.Box(Steel, Vector3.zero, d);
                foreach (int face in new[] { -1, 1 })
                {
                    // Both sides of the plate carry the lock motif so the puzzle is readable on the return path.
                    var orientation = panel.rotation * Quaternion.Euler(0, face > 0 ? 180 : 0, 0);
                    leaf.Frame(panel.position + panel.forward * (face * d.z * .5f), orientation);
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = side * d.x * .247f;
                        leaf.Box(Wine, new(x, 0, -.021f), new(d.x * .478f, d.y - .10f, .047f));
                        leaf.Box(Red, new(x, 0, -.05f), new(d.x * .44f, d.y - .275f, .049f));
                        leaf.Box(Gold, new(side * .091f, 0, -.092f), new(.041f, d.y - .29f, .041f));
                        leaf.Box(Gold, new(x, d.y * .392f, -.078f), new(d.x * .439f, .043f, .024f));
                        leaf.Box(Gold, new(x, -d.y * .392f, -.078f), new(d.x * .439f, .043f, .024f));
                        leaf.Bird(Gold, new(x, .24f, -.114f), .68f);
                        leaf.Tube(Gold, new(side * .363f, -.42f, -.089f), new(side * .363f, -.42f, -.218f), .058f);
                        leaf.Tube(Gold, new(side * .363f, -.089f, -.089f), new(side * .363f, -.089f, -.218f), .058f);
                        leaf.Tube(Gold, new(side * .363f, -.42f, -.218f), new(side * .363f, -.089f, -.218f), .041f);
                    }
                    leaf.Tube(GoldGlow, new(0, .025f, -.107f), new(0, .025f, -.158f), .227f, 12);
                    leaf.Tube(Steel, new(0, .068f, -.163f), new(0, .068f, -.187f), .069f);
                    leaf.Box(Steel, new(0, -.028f, -.172f), new(.058f, .139f, .032f));
                }
                art.Install($"VIP player door {++index}", leaf, panel);
                frames.Frame(door.transform.position, door.transform.rotation);
                foreach (int side in new[] { -1, 1 })
                {
                    frames.Box(Steel, new(side * (d.x * .5f + .081f), d.y * .5f, 0), new(.167f, d.y, .734f));
                    frames.Box(Gold, new(side * (d.x * .5f + .074f), d.y * .5f, -.378f), new(.044f, d.y, .038f));
                }
                frames.Box(Wine, new(0, d.y + .134f, 0), new(d.x + .357f, .274f, .757f));
                if (door != level.spiralRuins.liftDoor)
                    frames.Sign(art.Sign("ANFIELD"), new(0, d.y + .134f, -.39f), 1.78f, .257f);
            }
            art.Install("Red steel and brass player door frames", frames);

            index = 0;
            foreach (var key in level.keys)
            {
                art.Hide(key.transform);
                var m = new AnfieldMesh();
                m.Frame(key.transform.position, key.transform.rotation);
                var center = new Vector3(0, .127f, 0);
                m.Tube(GoldGlow, center - Vector3.forward * .056f, center + Vector3.forward * .056f, .265f, 12);
                m.Tube(Gold, new(0, -.37f, 0), new(0, -.078f, 0), .056f);
                m.Box(Gold, new(.075f, -.354f, 0), new(.198f, .061f, .084f));
                m.Box(Gold, new(.046f, -.242f, 0), new(.154f, .054f, .073f));
                foreach (int face in new[] { -1, 1 })
                {
                    m.Frame(key.transform.position, key.transform.rotation * Quaternion.Euler(0, face > 0 ? 180 : 0, 0));
                    m.Tube(Wine, center + Vector3.back * .056f, center + Vector3.back * .077f, .209f, 12);
                    m.Bird(GoldGlow, center + Vector3.back * .085f, .319f);
                }
                art.Install($"Liver bird key {++index}", m, key.transform);
            }
        }
    }
}
