using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static BalanceBall.EditorTools.AnfieldDress;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldRoute
    {
        static readonly HashSet<string> ExternalSections = new()
        {
            "01 Lower ruins", "03 Eight launch pads and wire", "04 Rock and paired rails",
            "05 Mechanisms and upper slope", "Rising spiral wire", "Upper outer ring continuation",
        };

        static readonly HashSet<string> AnchorDecks = new()
        {
            "Cube wire entry", "Cube wire rest", "Cube wire exit", "Wire approach", "Outer ring return",
            "Wire start", "Wire rest", "Wire end", "Paired wire approach", "Spiral approach landing",
            "Spiral foot landing", "Spiral crown landing", "Spiral return landing",
        };

        public static void Build(AnfieldDress art, WhiteboxLevel level, Transform[] objects)
        {
            var surfaces = objects.Where(t => t.gameObject.layer == WhiteboxLevel.GroundLayer &&
                t.TryGetComponent<BoxCollider>(out var box) && !box.isTrigger).ToArray();
            var turf = surfaces.Where(t => t.GetComponent<BoxCollider>().sharedMaterial == level.launchTurf).ToArray();
            var cables = objects.Where(t => t.name == "Steel cable" && t.GetComponent<MeshCollider>()).ToArray();
            var tower = objects.Single(t => t.name == "Spiral support tower");
            var piers = objects.Where(t => t.name == "Ruins base").ToArray();
            var hurdles = objects.Where(t => t.name == "Wall" && t.parent.name == "03 Eight launch pads and wire").ToArray();
            var tiles = surfaces.Where(t => t.name == "Diagonal square").ToArray();
            if (turf.Length != 17 || cables.Length != 1172 || piers.Length != 18 || hurdles.Length != 4 ||
                tiles.Length != 29)
                throw new InvalidOperationException($"Unexpected L003 route inventory: {turf.Length} launching pads, " +
                    $"{cables.Length} cables, {piers.Length} masts, {hurdles.Length} hurdles, {tiles.Length} tiles.");

            foreach (var t in objects.Where(t => t.name is "Fractured pier" or "Lintel fragment"))
                art.Hide(t);
            Lighting(art, piers);
            Diagonals(art, tiles);
            LaunchPads(art, turf, surfaces);
            ZoneMarkings(art, level, objects);
            TrainingWalls(art, hurdles);
            Steelwork(art, cables, surfaces, tower);
            Climb(art, objects);
            Gate(art, objects.Where(t => t.name == "Slot side masonry").ToArray());
            ClockTower(art, tower);

            var roads = surfaces.Where(t => (ExternalSections.Contains(t.parent.name) ||
                t.name is "Wire approach" or "Outer ring return") && !turf.Contains(t) &&
                t.name is not ("Start" or "Tower entrance" or "Diagonal square" or "Rock transition" or
                    "Bearing ledge" or "Bearing edge" or "60 degree supporting flank"));
            Walkways(art, roads);
            Debug.Log($"Anfield route: {piers.Length} lamps and flags, {tiles.Length} diamonds, {turf.Length} launch decks, " +
                $"{hurdles.Length} hurdles, {cables.Length} cable sections.");
        }

        static Vector3 Top(Transform t) => t.position + t.up * (.5f * t.lossyScale.y);
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).normalized;

        static void ZoneMarkings(AnfieldDress art, WhiteboxLevel level, Transform[] objects)
        {
            art.HideMesh("Corner paint and corner poles");
            art.HideMesh("Midfield conversion circles and touchline markers");
            foreach (var t in objects.Where(t => t.name is "Checkpoint active" or "Checkpoint marker" or
                         "Active checkpoint" or "Converter"))
                art.Hide(t);
            var m = new AnfieldMesh();
            foreach (var converter in level.spiralRuins.converters)
            {
                m.Frame(converter.zone.transform.position, Quaternion.identity);
                m.Ring(Red, new(0,.052f,0), .97f, .136f);
                m.Ring(Gold, new(0,.054f,0), 1.06f, .04f);
                m.Ring(White, new(0,.056f,0), .882f, .052f);
                m.Disc(White, new(0,.057f,0), .115f);
                foreach (int side in new[] {-1,1})
                {
                    m.Box(White, new(side*.52f,.052f,0), new(.82f,.009f,.049f));
                    m.Box(Gold, new(side*1.18f,.052f,0), new(.17f,.008f,.082f));
                }
            }
            art.Install("Midfield - six inlaid conversion circles",m);
            var flags = new AnfieldMesh();
            var zones = objects.Where(t=>t.name=="Checkpoint").Select(t=>t.GetComponent<GameplayZone>())
                .Where(zone=>zone && zone.feedback).ToArray();
            if (zones.Length != 21) throw new InvalidOperationException("Unexpected L003 checkpoint count.");
            int number = 0;
            foreach (var zone in zones)
            {
                var t = zone.transform;
                var nearest = level.spiralRuins.converters.OrderBy(c=>
                    (c.zone.transform.position-t.position).sqrMagnitude).First().zone.transform.position;
                int side = Vector3.Dot(t.right,nearest-t.position)>0 ? -1 : 1;
                var foot = t.position + t.right*(side*1.10f) - t.forward*.92f;
                flags.Frame(foot,t.rotation);
                flags.Tube(Steel,new(0,-.04f,0),new(0,.085f,0),.158f);
                flags.Tube(Gold,new(0,.085f,0),new(0,.145f,0),.119f);
                flags.Tube(White,new(0,.145f,0),new(0,1.39f,0),.033f);
                flags.Tube(Gold,new(0,1.39f,0),new(0,1.46f,0),.054f);
                var end = new Vector3(side*.55f,1.195f,.10f);
                var middle = Vector3.up*1.195f;
                foreach(int sign in new[]{-1,1})
                {
                    var tip = middle + Vector3.up*(sign*.174f);
                    int cloth = sign>0 ? Red : White;
                    flags.Triangle(cloth,middle,tip,end);
                    flags.Triangle(cloth,middle,end,tip);
                }
                flags.Box(White,new(-side*.42f,.049f,0),new(.84f,.012f,.054f));
                flags.Box(White,new(0,.049f,.42f),new(.054f,.012f,.84f));
                var lit = new AnfieldMesh();
                lit.Frame(foot,t.rotation);
                Vector3 Arc(int j,float y) => new(-side*.73f*Mathf.Cos(j*Mathf.PI/24),y,.73f*Mathf.Sin(j*Mathf.PI/24));
                for(int j=0;j<12;j++)
                {
                    flags.Beam(Red,Arc(j,.049f),Arc(j+1,.049f),.127f,.012f);
                    flags.Beam(White,Arc(j,.058f),Arc(j+1,.058f),.055f,.01f);
                    lit.Beam(CheckpointGlow,Arc(j,.072f),Arc(j+1,.072f),.12f,.012f);
                }
                lit.Tube(CheckpointGlow,new(0,.15f,0),new(0,.47f,0),.058f);
                lit.Ring(GoldGlow,new(0,.071f,0),.235f,.051f,16);
                art.Install($"Corner feedback {++number:00}",lit,zone.feedback.transform);
            }
            art.Install("Twenty-one touchline corner standards",flags);
        }

        static void Lighting(AnfieldDress art, Transform[] piers)
        {
            var m = new AnfieldMesh();
            foreach (var t in piers)
            {
                art.Hide(t);
                // The old standards faced into the pitch. The front of each new banner is local -Z.
                var p = t.position + Vector3.up * .22f - t.forward * .62f;
                var rotation = Quaternion.LookRotation(-t.forward);
                m.Frame(p, rotation);
                m.Box(Steel, new(0, -.18f, 0), new(.82f, .35f, .82f));
                m.Box(Wine, new(0, .04f, 0), new(.66f, .19f, .65f));
                m.Box(Gold, new(0, .15f, 0), new(.58f, .045f, .54f));
                m.Tube(Red, new(0, .16f, 0), new(0, 3.55f, 0), .125f);
                m.Tube(Steel, new(0, .16f, 0), new(0, .60f, 0), .176f);
                m.Beam(Red, new(-.03f, 2.93f, 0), new(1.25f, 2.93f, 0), .076f, .076f);
                m.Beam(Steel, new(0, 3.37f, 0), new(.58f, 2.95f, 0), .065f, .065f);
                m.Box(Steel, new(0, 3.65f, -.06f), new(1.29f, .52f, .38f));
                m.Box(Red, new(0, 3.94f, -.06f), new(1.41f, .095f, .46f));
                for (var i = -2; i <= 2; i++)
                    m.Box(Lamp, new(i * .24f, 3.64f, -.263f), new(.187f, .34f, .061f));

                // Pleated red pennant with a raised gold crest and stitched white borders.
                for (var i = 0; i < 5; i++)
                {
                    var x0 = .18f + i * .2f;
                    var x1 = x0 + .2f;
                    var z0 = i % 2 == 0 ? -.045f : .026f;
                    var z1 = i % 2 == 0 ? .026f : -.045f;
                    var y0 = 1.17f + .52f * Mathf.Abs(x0 - .68f);
                    var y1 = 1.17f + .52f * Mathf.Abs(x1 - .68f);
                    var a = new Vector3(x0, y0, z0);
                    var b = new Vector3(x0, 2.92f, z0);
                    var c = new Vector3(x1, 2.92f, z1);
                    var d = new Vector3(x1, y1, z1);
                    m.Quad(i % 2 == 0 ? Red : Bright, a, b, c, d);
                    m.Quad(Wine, d, c, b, a);
                    m.Beam(White, a, d, .064f, .064f);
                }
                m.Box(White, new(.68f, 2.71f, -.06f), new(1, .064f, .048f));
                m.Bird(Gold, new(.68f, 2.09f, -.103f), .73f);
                foreach (var s in new[] { -1, 1 })
                {
                    m.Box(Steel, new(1.67f * s, .26f, -.17f), new(.085f, 1.02f, .12f));
                    m.Box(Red, new(.86f * s, .77f, -.17f), new(1.7f, .091f, .11f));
                    m.Box(White, new(.86f * s, .42f, -.17f), new(1.7f, .059f, .073f));
                }
            }
            art.Install("Pitch lighting and flags - eighteen red standards", m);
        }

        static void Diagonals(AnfieldDress art, Transform[] tiles)
        {
            var m = new AnfieldMesh();
            foreach (var t in tiles)
            {
                art.Hide(t);
                var d = t.lossyScale;
                var half = d.x * .5f;
                m.Frame(Top(t), t.rotation);
                m.Box(Steel, new(0, -.30f, 0), new(d.x - .12f, d.y - .04f, d.z - .12f));
                m.Box(Red, new(0, -.115f, 0), new(d.x, .23f, d.z));
                m.Box(Gold, new(0, -.005f, 0), new(d.x - .24f, .028f, d.z - .24f));
                m.Box(Concrete, new(0, .004f, 0), new(d.x - .36f, .021f, d.z - .36f));
                foreach (var a in new[] { -1, 1 })
                    foreach (var b in new[] { -1, 1 })
                        m.Disc(Gold, new(a * (half - .075f), .01f, b * (half - .075f)), .044f, 8);

                // Diagonal squares were authored with +45 degrees of yaw relative to travel.
                m.Frame(Top(t), t.rotation * Quaternion.Euler(0, -45f, 0));
                foreach (var s in new[] { -1, 1 })
                {
                    m.Beam(Wine, new(.46f * s, .023f, -.26f), new(0, .023f, .22f), .155f, .012f);
                    m.Beam(Red, new(.46f * s, .023f, .19f), new(0, .023f, .67f), .155f, .012f);
                    m.Beam(Gold, new(.24f * s, .024f, -.55f), new(0, .024f, -.31f), .079f, .012f);
                }
            }
            art.Install("Diagonal tactical tiles - 29 gold-edged chevrons", m);
        }

        static void LaunchPads(AnfieldDress art, Transform[] pads, Transform[] surfaces)
        {
            var m = new AnfieldMesh();
            foreach (var t in pads)
            {
                art.Hide(t);
                var top = Top(t);
                var d = t.lossyScale;
                var x = d.x * .5f;
                var z = d.z * .5f;
                var indoor = t.name == "Maze launch turf";
                m.Frame(top, t.rotation);
                m.Box(Steel, new(0, -d.y * .5f, 0), d);
                m.Box(Wine, new(0, -.32f, 0), new(d.x + .033f, .36f, d.z + .033f));
                m.Box(Red, new(0, -.126f, 0), new(d.x + .051f, .249f, d.z + .051f));
                for (var i = 0; i < 8; i++)
                {
                    var width = d.x / 8f;
                    m.Box(i % 2 == 0 ? Grass : GrassLight, new(-x + width * (i + .5f), -.016f, 0),
                        new(width, .038f, d.z));
                }
                foreach (var sign in new[] { -1, 1 })
                {
                    m.Box(White, new(sign * (x - .145f), .009f, 0), new(.067f, .009f, d.z - .22f));
                    m.Box(White, new(0, .009f, sign * (z - .145f)), new(d.x - .22f, .009f, .067f));
                    m.Box(White, new(sign * (x + .028f), -.20f, 0), new(.022f, .058f, d.z + .04f));
                    m.Box(White, new(0, -.20f, sign * (z + .028f)), new(d.x + .04f, .058f, .022f));
                    for (var i = -2; i <= 2; i++)
                    {
                        m.Box(White, new(sign * (x + .026f), -.32f, i * d.z * .186f), new(.025f, .14f, d.z * .068f));
                        m.Box(White, new(i * d.x * .186f, -.32f, sign * (z + .026f)), new(d.x * .068f, .14f, .025f));
                    }
                    var corner = new Vector3(sign * (x - .23f), 0, sign * (z - .23f));
                    var high = indoor ? .51f : .76f;
                    m.Disc(White, corner + Vector3.up * .018f, .083f, 10);
                    m.Tube(White, corner, corner + Vector3.up * high, .023f);
                    m.Box(Red, corner + new Vector3(-sign * .15f, high - .095f, 0), new(.3f, .19f, .025f));
                    m.Box(White, corner + new Vector3(-sign * .15f, high - .083f, 0), new(.302f, .035f, .029f));
                }

                var heading = TargetDirection(t, pads, surfaces);
                m.Frame(top, Quaternion.LookRotation(heading));
                m.Disc(White, new(0, .016f, 0), .12f, 16);
                m.Box(White, new(0, .014f, .32f), new(2.32f, .009f, .047f));
                for (var i = -11; i < 11; i++)
                    m.Beam(White, Arc(i), Arc(i + 1), .061f, .012f);
                foreach (var sign in new[] { -1, 1 })
                {
                    m.Box(White, new(sign * 1.142f, .014f, -.15f), new(.04f, .009f, .94f));
                    m.Beam(White, new(sign * .25f, .018f, 1.06f), new(0, .018f, 1.34f), .10f, .013f);
                }
            }
            art.Install("Launch turf - penalty arcs, striped aprons and flags", m);

            static Vector3 Arc(int i)
            {
                var angle = i * 6f * Mathf.Deg2Rad;
                return new Vector3(.82f * Mathf.Sin(angle), .015f, .82f * Mathf.Cos(angle));
            }
        }

        static Vector3 TargetDirection(Transform pad, Transform[] pads, Transform[] surfaces)
        {
            if (pad.name == "Maze launch turf")
            {
                var other = pads.FirstOrDefault(t => t != pad && t.parent == pad.parent &&
                    Mathf.Abs(t.position.z - pad.position.z) < .01f);
                return other ? Flat(other.position - pad.position) : Vector3.forward;
            }
            var target = pad.name switch
            {
                "Entrance launch" => "Tower entrance",
                "Upper grass" => "Upper grass landing",
                "First crown launch" => "Second crown launch",
                "Second crown launch" => "Tower crown landing",
                "Turf 8" => "Landing 8",
                _ => "Turf " + (int.Parse(pad.name.Substring(5)) + 1)
            };
            return Flat(surfaces.Single(t => t.name == target).position - pad.position);
        }

        static void TrainingWalls(AnfieldDress art, Transform[] hurdles)
        {
            var m = new AnfieldMesh();
            var sign = art.Sign("ANFIELD");
            foreach (var t in hurdles)
            {
                art.Hide(t);
                var d = t.lossyScale;
                var edge = d.x * .5f;
                m.Frame(t.position, t.rotation);
                m.Box(Wine, Vector3.zero, d);
                m.Box(White, new(0, d.y * .5f - .089f, 0), new(d.x + .04f, .18f, d.z));
                m.Box(Steel, new(0, -.42f * d.y, 0), new(d.x + .04f, .37f, d.z));
                foreach (var side in new[] { -1, 1 })
                {
                    m.Frame(t.position, Quaternion.LookRotation(t.right * side));
                    m.Box(Red, new(0, .018f, -edge - .007f), new(d.z - .19f, 1.90f, .027f));
                    m.Sign(sign, new(0, .095f, -edge - .032f), 2.18f, .66f);
                    for (var i = -2; i <= 2; i++)
                        m.Box(White, new(i * .88f, -.98f, -edge - .033f), new(.51f, .087f, .023f));
                    foreach (var flank in new[] { -1f, 1f })
                    {
                        var x = flank * 1.77f;
                        var z = -edge - .041f;
                        m.Box(White, new(x, .17f, z), new(.51f, .64f, .041f));
                        m.Box(Wine, new(x, .20f, z - .024f), new(.43f, .11f, .021f));
                        m.Box(Gold, new(x, .64f, z), new(.27f, .26f, .05f), Quaternion.Euler(0, 0, 45));
                        foreach (var s in new[] { -1, 1 })
                        {
                            m.Beam(White, new(x + s * .19f, .435f, z), new(x + s * .363f, .09f, z), .15f, .049f);
                            m.Beam(White, new(x + s * .116f, -.132f, z), new(x + s * .20f, -.70f, z), .152f, .049f);
                        }
                    }
                }
            }
            art.Install("Training walls - four red and white free-kick hurdles", m);
        }

        static void Steelwork(AnfieldDress art, Transform[] cables, Transform[] surfaces, Transform tower)
        {
            var fittings = new AnfieldMesh();
            foreach (var group in cables.GroupBy(c => c.parent))
            {
                var m = new AnfieldMesh();
                var segments = group.ToArray();
                for (var segment = 0; segment < segments.Length; segment++)
                {
                    var t = segments[segment];
                    art.Hide(t);
                    var axis = t.up;
                    var horizontal = Vector3.Cross(Vector3.up, axis).normalized;
                    var normal = Vector3.Cross(axis, horizontal);
                    var end = axis * t.lossyScale.y;
                    var radius = t.lossyScale.x * .5f;
                    var a = t.position - end;
                    var b = t.position + end;

                    // Neighbouring source cylinders already overlap by 9 cm. Leave their internal end caps out.
                    var previous = normal * radius;
                    for (var i = 1; i <= 12; i++)
                    {
                        var angle = i * Mathf.PI / 6f;
                        var spoke = (normal * Mathf.Cos(angle) + horizontal * Mathf.Sin(angle)) * radius;
                        m.Quad(Steel, a + previous, b + previous, b + spoke, a + spoke);
                        previous = spoke;
                    }

                    // Only the underside of the cable receives a clamp. The carrying surface remains unobstructed.
                    if (segment % 13 == 0)
                    {
                        fittings.Frame(t.position, Quaternion.LookRotation(axis, Vector3.up));
                        fittings.Box(Silver, new(0, -.087f, 0), new(.21f, .056f, .111f));
                        fittings.Box(Red, new(0, -.139f, 0), new(.25f, .056f, .17f));
                        fittings.Tube(Gold, new(-.14f, -.128f, 0), new(.14f, -.128f, 0), .023f);
                    }
                }
                art.Install("Cable - " + group.Key.name, m);
            }

            foreach (var deck in surfaces.Where(t => AnchorDecks.Contains(t.name)))
            {
                var p = Top(deck);
                var nearest = cables.OrderBy(t => (t.position - p).sqrMagnitude).First();
                var lateral = Vector3.Cross(Vector3.up, Flat(nearest.up));
                var away = deck.parent.name == "Rising spiral wire" ? p - tower.position : p;
                if (Vector3.Dot(lateral, away) < 0)
                    lateral = -lateral;
                var d = deck.lossyScale;
                // Project the entire footprint onto the anchor axis, including rotated and diagonal decks.
                var projection = .5f * (Mathf.Abs(Vector3.Dot(lateral, deck.right)) * d.x +
                    Mathf.Abs(Vector3.Dot(lateral, deck.forward)) * d.z);
                fittings.Frame(p + lateral * (projection + .31f), Quaternion.LookRotation(lateral));
                fittings.Box(Steel, new(0, -.46f, -.62f), new(.95f, .35f, 1.87f));
                fittings.Box(Red, new(0, -.26f, -.07f), new(.85f, .20f, .71f));
                foreach (var s in new[] { -1f, 1f })
                {
                    fittings.Beam(Red, new(s * .34f, -.17f, .03f), new(s * .20f, 1.77f, 0), .16f, .19f);
                    fittings.Beam(Steel, new(s * .33f, -.34f, -.22f), new(s * .19f, .98f, 0), .115f, .115f);
                    fittings.Beam(Steel, new(s * .22f, 1.57f, 0), new(s * .64f, -.69f, -.53f), .047f, .047f);
                }
                fittings.Box(White, new(0, 1.43f, 0), new(.69f, .12f, .21f));
                fittings.Box(Steel, new(0, 1.81f, 0), new(.76f, .18f, .39f));
                fittings.Box(Lamp, new(0, 1.91f, 0), new(.66f, .056f, .32f));
                fittings.Tube(Gold, new(0, .95f, -.17f), new(0, .95f, .17f), .161f);
            }

            // Distinct outboard A-frames at the staggered turns and the top and bottom spiral bends.
            foreach (var group in cables.GroupBy(t => t.parent))
            {
                var spiral = group.Key.name == "Rising spiral wire";
                var pieces = group.ToArray();
                var interval = spiral ? 43 : 64;
                for (var i = interval / 2; i < pieces.Length; i += interval)
                {
                    var t = pieces[i];
                    var p = t.position;
                    if (surfaces.Any(d => AnchorDecks.Contains(d.name) && (Top(d) - p).sqrMagnitude < 14f))
                        continue;
                    var outward = Flat(spiral ? p - tower.position : p);
                    fittings.Frame(p, Quaternion.LookRotation(outward));
                    fittings.Beam(Steel, new(0, -.19f, 0), new(0, -.58f, 3.8f), .13f, .115f);
                    fittings.Beam(Red, new(0, -.24f, .13f), new(0, -1.39f, 3.72f), .119f, .12f);
                    fittings.Box(Red, new(0, -.57f, 3.72f), new(.30f, 1.91f, .29f));
                    fittings.Box(Gold, new(0, .34f, 3.72f), new(.38f, .119f, .36f));
                }
            }
            art.Install("Wire saddles and red steel tension pylons", fittings);
        }

        static void Climb(AnfieldDress art, Transform[] objects)
        {
            var m = new AnfieldMesh();
            foreach (var t in objects.Where(t => t.name is "75 degree rock face" or "Rock transition" or
                         "Bearing ledge" or "60 degree supporting flank" or "Bearing edge"))
            {
                art.Hide(t);
                var d = t.lossyScale;
                var x = d.x * .5f;
                var z = d.z * .5f;
                if (t.name == "75 degree rock face")
                {
                    m.Frame(t.position, t.rotation);
                    m.Box(Brick, Vector3.zero, d);
                    foreach (var s in new[] { -1, 1 })
                    {
                        m.Box(Steel, new(s * (x - .054f), 0, -z), new(.138f, d.y, .16f));
                        m.Box(Red, new(s * (x - .054f), 0, z), new(.138f, d.y, .16f));
                    }
                    for (var rung = 0; rung < 3; rung++)
                    {
                        var y = -.5f * d.y + rung * d.y / 3;
                        m.Box(Steel, new(0, y, -z), new(d.x, .13f, .14f));
                        m.Beam(Red, new(-x + .16f, y, -z - .075f),
                            new(x - .16f, y + d.y / 3, -z - .075f), .092f, .093f);
                    }
                    m.Box(White, new(0, d.y * .5f, 0), new(d.x + .08f, .082f, d.z + .09f));
                    continue;
                }

                m.Frame(Top(t), t.rotation);
                var channel = t.name is "60 degree supporting flank" or "Bearing edge";
                var anchor = t.name == "Bearing ledge";
                m.Box(Steel, new(0, -d.y * .5f, 0), d);
                m.Box(channel ? Red : Rubber, new(0, -.04f, 0), new(d.x, .083f, d.z));
                if (channel)
                {
                    foreach (var s in new[] { -1f, 1f })
                    {
                        m.Box(Gold, new(s * (x - .043f), .013f, 0), new(.077f, .02f, d.z));
                        m.Box(White, new(s * x, -.155f, 0), new(.04f, .113f, d.z));
                    }
                    if (d.x > 1f)
                    {
                        m.Box(White, new(0, .008f, 0), new(.23f, .014f, d.z));
                        for (var i = 0; i < 8; i++)
                        {
                            var along = Mathf.Lerp(-z, z, (i + .5f) / 8);
                            m.Box(Steel, new(0, -.46f, along), new(d.x + .04f, .24f, .18f));
                        }
                    }
                    continue;
                }

                foreach (var s in new[] { -1f, 1f })
                {
                    m.Box(Red, new(s * (x - .09f), .008f, 0), new(.18f, .013f, d.z));
                    if (!anchor)
                        continue;
                    m.Box(White, new(0, .012f, s * (z - .074f)), new(d.x, .016f, .126f));
                    m.Box(Wine, new(0, -.24f, s * z), new(d.x, .17f, .036f));
                    for (var index = -4; index <= 4; index++)
                        m.Box(Red, new(index * .372f, .021f, s * (z - .074f)), new(.18f, .007f, .13f),
                            Quaternion.Euler(0, 19f, 0));
                }
                if (anchor)
                    for (var i = -2; i <= 2; i++)
                        m.Box(Concrete, new(0, .012f, i * .27f), new(d.x * .47f, .014f, .03f));
            }
            art.Install("Rock training - eleven brick buttresses, rubber steps and V rails", m);
        }

        static void Gate(AnfieldDress art, Transform[] jambs)
        {
            if (jambs.Length != 2)
                throw new InvalidOperationException("Expected a pair of narrow gate walls.");
            var m = new AnfieldMesh();
            var label = art.Sign("ANFIELD GATE");
            var center = (jambs[0].position + jambs[1].position) * .5f;
            var rotation = jambs[0].rotation;
            var size = jambs[0].lossyScale;
            var distance = Vector3.Distance(jambs[0].position, jambs[1].position) * .5f;
            var top = size.y * .5f;
            var z = size.z * .5f;
            foreach (var t in jambs)
            {
                art.Hide(t);
                m.Frame(t.position, t.rotation);
                m.Box(Brick, Vector3.zero, size);
                m.Box(Wine, new(0, top - .1f, 0), new(size.x, .2f, size.z + .05f));
                m.Box(Steel, new(0, -top + .21f, 0), new(size.x, .4f, size.z + .06f));
                // Recessed ribs sit within the existing 2.44 m pier width on the playable side.
                for (var i = 0; i <= 5; i++)
                {
                    var along = Mathf.Lerp(-z + .12f, z - .12f, i / 5f);
                    m.Box(Red, new(0, 0, along), new(size.x, size.y - .18f, .147f));
                }
            }
            for (var face = 0; face < 2; face++)
            {
                m.Frame(center, rotation * Quaternion.Euler(0, face * 180f, 0));
                m.Box(Steel, new(0, top + .307f, -z), new(distance * 2 + size.x, .58f, .46f));
                m.Box(Gold, new(0, top + .62f, -z), new(distance * 2 + size.x + .10f, .065f, .52f));
                m.Sign(label, new(0, top + .311f, -z - .236f), 3.82f, .54f);
                foreach (var side in new[] { -1, 1 })
                {
                    var x = side * distance;
                    var front = -z - .055f;
                    m.Box(Wine, new(x, .04f, front), new(1.76f, 2.47f, .144f));
                    m.Box(Steel, new(x, .04f, front - .08f), new(1.48f, 2.22f, .052f));
                    for (var i = -3; i <= 3; i++)
                        m.Box(Red, new(x + .21f * i, .04f, front - .13f), new(.078f, 2.16f, .083f));
                    m.Tube(Gold, new(x, -.24f, front - .16f), new(x, -.24f, front - .38f), .175f);
                    for (var i = 0; i < 3; i++)
                    {
                        var axis = Quaternion.Euler(0, 0, i * 120f) * Vector3.up;
                        var hub = new Vector3(x, -.24f, front - .33f);
                        m.Tube(Silver, hub, hub + axis * .705f, .06f);
                    }
                    m.Box(Lamp, new(x, 1.34f, front - .04f), new(1.47f, .082f, .16f));
                }
            }
            art.Install("Anfield Gate - turnstiles and brick slot portal", m);
        }

        static void ClockTower(AnfieldDress art, Transform tower)
        {
            art.Hide(tower);
            var m = new AnfieldMesh();
            m.Frame(tower.position, tower.rotation);
            m.Box(Steel, new(0, -4.47f, 0), new(2.21f, .29f, 2.21f));
            for (var i = 0; i <= 4; i++)
                m.Box(i == 4 ? White : Wine, new(0, -4.34f + i * 1.92f, 0), new(2, .19f, 2));
            for (var face = 0; face < 4; face++)
            {
                var rotation = tower.rotation * Quaternion.Euler(0, face * 90f, 0);
                m.Frame(tower.position, rotation);
                m.Box(Red, new(-.868f, -.42f, -.868f), new(.21f, 8.17f, .21f));
                for (var i = 0; i < 4; i++)
                {
                    var y = -4.31f + i * 1.92f;
                    m.Beam(Red, new(-.86f, y, -.90f), new(.86f, y + 1.92f, -.90f), .132f, .135f);
                    m.Beam(Red, new(.86f, y, -.90f), new(-.86f, y + 1.92f, -.90f), .132f, .135f);
                    m.Tube(Gold, new(0, y + .96f, -.94f), new(0, y + .96f, -1f), .108f);
                }
                m.Box(Wine, new(0, 4.16f, -.92f), new(2.02f, 1.83f, .19f));
                m.Box(Lamp, new(0, 3.21f, -.99f), new(1.76f, .085f, .134f));
                m.Frame(tower.position + rotation * new Vector3(0, 4.16f, -1.025f),
                    rotation * Quaternion.Euler(-90f, 0, 0));
                m.Disc(White, Vector3.zero, .76f, 24);
                m.Ring(Gold, Vector3.up * .012f, .762f, .09f, 24);
                for (var tick = 0; tick < 12; tick++)
                {
                    var axis = Quaternion.Euler(0, tick * 30f, 0) * Vector3.forward;
                    m.Beam(Wine, axis * .57f + Vector3.up * .025f, axis * .71f + Vector3.up * .025f, .047f, .033f);
                }
                m.Beam(Steel, Vector3.up * .05f, new(-.32f, .05f, .20f), .069f, .06f);
                m.Beam(Steel, Vector3.up * .05f, new(.36f, .05f, .41f), .055f, .055f);
                m.Disc(Gold, Vector3.up * .094f, .089f, 10);
            }
            m.Frame(tower.position, tower.rotation);
            m.Box(Steel, new(0, 5.13f, 0), new(2.22f, .18f, 2.22f));
            m.Box(Gold, new(0, 5.24f, 0), new(2.11f, .06f, 2.11f));
            m.Tube(Gold, new(0, 5.25f, 0), new(0, 5.95f, 0), .073f);
            m.Beam(Gold, new(-1.14f, 5.83f, 0), new(1.14f, 5.83f, 0), .082f, .082f);
            m.Beam(Gold, new(-1.15f, 5.83f, 0), new(-.87f, 6f, 0), .07f, .07f);
            m.Beam(Gold, new(-1.15f, 5.83f, 0), new(-.87f, 5.66f, 0), .07f, .07f);
            m.Bird(Gold, new(0, 6.64f, 0), 1.76f);
            art.Install("Spiral clock tower - scarlet truss and Liver Bird vane", m);
        }

        static void Walkways(AnfieldDress art, IEnumerable<Transform> roads)
        {
            foreach (var group in roads.GroupBy(t => t.parent))
            {
                var m = new AnfieldMesh();
                foreach (var t in group)
                {
                    var d = t.lossyScale;
                    var x = d.x * .5f;
                    var z = d.z * .5f;
                    var narrow = d.x < 1.5f;
                    art.Hide(t);
                    m.Frame(Top(t), t.rotation);
                    m.Box(Concrete, new(0, -d.y * .5f, 0), d);
                    foreach (var sign in new[] { -1f, 1f })
                    {
                        var edge = sign * x;
                        m.Box(Steel, new(edge, -.348f, 0), new(.052f, .32f, d.z * .96f));
                        m.Box(Wine, new(edge, -.126f, 0), new(.062f, .135f, d.z * .96f));
                        m.Box(Red, new(edge - sign * .066f, .006f, 0), new(.122f, .012f, d.z * .974f));
                        m.Box(White, new(edge - sign * .152f, .009f, 0), new(.049f, .013f, d.z * .94f));
                        if (narrow)
                            continue;
                        foreach (var end in new[] { -1f, 1f })
                            m.Box(Gold, new(edge + sign * .029f, -.259f, end * z * .77f), new(.044f, .069f, .23f));
                        if (AnchorDecks.Contains(t.name))
                            m.Box(White, new(0, .012f, sign * (z - .17f)), new(d.x - .36f, .016f, .063f));
                    }
                }
                art.Install("Outer route - " + group.Key.name, m);
            }
        }
    }
}
