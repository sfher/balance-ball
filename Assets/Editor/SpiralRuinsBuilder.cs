using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BalanceBall.Editor
{
    public sealed class SpiralRuinsBuilder
    {
        private const string ScenePath = "Assets/Scenes/L003_SpiralRuins.unity";
        private const string Art = "Assets/Art/Whitebox/";
        private const float Radius = 36f;
        private readonly List<GameplayZone> checkpoints = new();
        private readonly List<SpiralRuins.Converter> converters = new();
        private readonly List<KeyPickup> keys = new();
        private readonly List<GameplayZone> relics = new();
        private readonly List<GameplayZone> mazeJumpPads = new();
        private readonly List<LockedDoor> doors = new();
        private Transform section;
        private Transform traps;
        private WhiteboxLevel level;
        private SpiralRuins ruins;
        private Material stone, dark, blue, green, amber, white, turf, steel;
        private PhysicsMaterial grip;

        [MenuItem("Balance Ball/Generate Spiral Ruins")]
        public static void Generate()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/FootballWireLab.unity");
            new SpiralRuinsBuilder().Build(scene.GetRootGameObjects());
            EditorSceneManager.SaveScene(scene, ScenePath, false);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath)
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private void Build(GameObject[] roots)
        {
            level = roots.Select(root => root.GetComponent<WhiteboxLevel>()).First(component => component);
            ruins = level.gameObject.AddComponent<SpiralRuins>();
            level.spiralRuins = ruins;
            level.converter = level.checkpoint = level.goal = null;
            traps = level.trapCourse.transform;
            // Preserve the football rig, start marker, launch arrow and camera from the lab.
            foreach (GameObject root in roots)
            {
                if (root.name != "Terrain" && root.name != "Gameplay" && root.transform != traps)
                    continue;
                foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                {
                    if (level.player.transform.IsChildOf(child) || level.start.IsChildOf(child) ||
                        level.launchArrow.IsChildOf(child) || level.headingIndicator.IsChildOf(child))
                        continue;
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            stone = Load<Material>("Whitebox_627887.mat");
            dark = Load<Material>("Whitebox_32465D.mat");
            blue = Load<Material>("Whitebox_43D9E6.mat");
            green = Load<Material>("Whitebox_74E69E.mat");
            amber = Load<Material>("Whitebox_FFAC47.mat");
            white = Load<Material>("Whitebox_F4FAFF.mat");
            turf = Load<Material>("LaunchTurfVisual.mat");
            steel = Load<Material>("SteelWireVisual.mat");
            grip = Load<PhysicsMaterial>("GroundGrip.asset");
            FirstLap();
            Maze();
            SecondLap();
            ThirdLap();
            FourthLap();
            Summit();
            level.earlierCheckpoints = checkpoints.ToArray();
            level.keys = keys.ToArray();
            level.lockedDoors = doors.ToArray();
            ruins.converters = converters.ToArray();
            ruins.relics = relics.ToArray();
            ruins.mazeJumpPads = mazeJumpPads.ToArray();
        }

        private void FirstLap()
        {
            Section("01 Lower ruins");
            Vector3 start = Ring(0, 0);
            level.start.SetPositionAndRotation(start, Facing(Ring(5, 0) - start));
            Deck("Start", start, 6, 6);
            Arc("Banked climb", 0, 83, 0, 4.5f * 83 / 145, 5.5f, 5f);
            DressArc(0, 83, 0, 4.5f * 83 / 145);
            CubeWires(83, 132);
            Arc("Banked climb exit", 132, 145, 4.5f * 132 / 145, 4.5f, 5.5f, 5f);
            RelicSpur(Ring(66, 4.5f * 66 / 145), false, 8f);
            Vector3 last = Ring(145, 4.5f);
            for (int i = 1; i <= 7; i++)
            {
                Vector3 next = Ring(145 + i * 5, 4.5f + i * 0.08f);
                TrapTile(last, next, i % 2 == 0);
                last = next;
            }
            Vector3 landing = Ring(184, 5.15f);
            Link("Exit from collapse field", last, landing, 4.3f);
            Deck("Collapse field checkpoint", landing, 6, 6);
            Checkpoint(landing, Ring(189, 5.3f) - landing);
            Convert(landing + (Ring(189, 5.3f) - landing).normalized * 1.7f, Form.Icosahedron, "正二十面体");
            DiagonalSteps();
            Link("Entrance corner", Ring(348, 8.8f), Ring(360, 9), 6);
            Vector3 launch = Ring(360, 9);
            Deck("Entrance launch", launch, 6, 5, turf, level.launchTurf);
            Checkpoint(launch + Vector3.right * 1.3f, Vector3.forward);
            Convert(launch, Form.Football, "足球");
            Deck("Tower entrance", new Vector3(0, 9, -23.25f), 4f, 4.75f);
            mazeJumpPads.Add(Zone("Tower entrance launch", launch, new Vector3(6, 1.6f, 5)));
        }

        private void CubeWires(float from, float to)
        {
            Vector3 Point(float angle, float radius) => Ring(angle, 4.5f * angle / 145, radius);
            Deck("Cube wire entry", Point(from, Radius), 5, 5);
            Checkpoint(Point(from, Radius), Point(from + 1f, Radius) - Point(from, Radius));
            float middle = (from + to) / 2;
            Deck("Cube wire rest", Point(middle, Radius), 4, 4);
            Checkpoint(Point(middle, Radius), Point(middle + 1f, Radius) - Point(middle, Radius));
            Deck("Cube wire exit", Point(to, Radius), 5, 5);
            for (int i = 0; i < 2 * (to - from); i++)
            {
                float angle = from + i * 0.5f;
                foreach (float radius in new[] { Radius - 0.26f, Radius + 0.26f })
                    Wire(Point(angle, radius), Point(angle + 0.5f, radius));
            }
        }

        private void DiagonalSteps()
        {
            const int count = 28;
            for (int i = 0; i <= count; i++)
            {
                float angle = Mathf.Lerp(184, 348, i / (float)count);
                float height = Mathf.Lerp(5.15f, 8.8f, i / (float)count);
                Vector3 center = Ring(angle, height, Radius + 2.8f * Mathf.Sin(i * Mathf.PI / 6f));
                Vector3 forward = Ring(angle + 1, height) - Ring(angle - 1, height);
                Quaternion rotation = Facing(forward) * Quaternion.Euler(0, 45f, 0);
                Block("Diagonal square", center - Vector3.up * 0.28f, new Vector3(2.62f, 0.56f, 2.62f),
                    rotation, stone, WhiteboxLevel.GroundLayer, grip);
            }
        }

        private void Maze()
        {
            Section("02 Tower maze lower level");
            var lower = new MazeLayout(new Vector3(-12, 9, -22));
            lower.Path((3,0), (3,1), (2,1), (2,0), (1,0), (1,1), (0,1), (0,2), (0,3));
            lower.Path((3,1), (4,1), (4,0), (5,0), (6,0), (6,1), (6,2), (5,2), (5,3), (4,3), (3,3), (3,2), (2,2), (2,1));
            lower.Path((6,2), (6,3), (6,4), (5,4), (4,4), (3,4));
            lower.Path((2,2), (2,3), (1,3), (1,4), (2,4));
            lower.Path((0,1), (0,0));
            lower.Path((5,2), (4,2));
            lower.Path((2,2), (1,2));
            lower.Jump((6,4), (5,4), (4,4), (3,4));
            lower.Shaft = new Vector2Int(0, 3);
            lower.OpenFaces.Add((new Vector2Int(3, 0), Vector2Int.down));
            BuildMaze(lower, true);

            Key(lower.Point(new Vector2Int(3, 4)));
            Relic(lower.Point(new Vector2Int(2, 4)));
            Vector3 shaft = lower.Point(lower.Shaft.Value);
            ruins.liftDoor = Door(shaft - Vector3.forward * 2f, Vector3.forward, 3.88f, 3.23f);
            Vector3 landing = shaft + Vector3.up * 7.5f;

            Section("02 Tower maze upper level");
            var upper = new MazeLayout(landing);
            upper.Path((0,0), (0,1), (1,1), (1,2), (0,2), (0,3), (0,4), (1,4), (2,4), (3,4), (3,5), (2,5), (2,6), (3,6));
            upper.Path((1,1), (2,1), (3,1), (3,2), (2,2));
            upper.Path((0,3), (1,3), (2,3), (3,3));
            upper.Path((2,5), (1,5), (0,5), (0,6), (1,6));
            upper.Jump((0,4), (1,4), (2,4), (3,4));
            upper.Hatch = Vector2Int.zero;
            upper.OpenFaces.Add((new Vector2Int(3, 6), Vector2Int.up));
            BuildMaze(upper);
            ruins.liftLanding = Zone("Lift landing", landing + Vector3.up * 0.25f, new Vector3(3.95f, 1.6f, 3.95f));
            Checkpoint(upper.Point(new Vector2Int(0, 1)), Vector3.right);
            Checkpoint(upper.Point(new Vector2Int(0, 4)), Vector3.right);

            Deck("Wire approach", new Vector3(0, 16.5f, 16), 5, 4);
            Wire(new Vector3(0, 16.5f, 17.8f), new Vector3(0, 17, 33.5f));
            Deck("Outer ring return", Ring(180, 17), 6, 6);
        }

        private sealed class MazeLayout
        {
            private readonly Vector3 origin;
            public readonly HashSet<Vector2Int> Cells = new();
            public readonly HashSet<(Vector2Int Cell, Vector2Int Direction)> OpenFaces = new();
            public readonly HashSet<Vector2Int> JumpRoom = new();
            public readonly HashSet<Vector2Int> Void = new();
            public readonly HashSet<Vector2Int> Turf = new();
            public Vector2Int? Shaft;
            public Vector2Int? Hatch;

            public MazeLayout(Vector3 origin) => this.origin = origin;
            public Vector3 Point(Vector2Int cell) => origin + new Vector3(cell.x * 4, 0, cell.y * 4);

            public void Path(params (int X, int Z)[] path)
            {
                for (int i = 0; i < path.Length; i++)
                {
                    Vector2Int cell = new(path[i].X, path[i].Z);
                    Cells.Add(cell);
                    if (i == 0)
                        continue;
                    Vector2Int previous = new(path[i - 1].X, path[i - 1].Z);
                    OpenFaces.Add((previous, cell - previous));
                    OpenFaces.Add((cell, previous - cell));
                }
            }

            public void Jump(params (int X, int Z)[] cells)
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    Vector2Int cell = new(cells[i].X, cells[i].Z);
                    JumpRoom.Add(cell);
                    if (i == 0 || i == cells.Length - 1)
                        Turf.Add(cell);
                    else
                        Void.Add(cell);
                }
            }

            public float Ceiling(Vector2Int cell) => Shaft == cell ? 7.5f :
                JumpRoom.Contains(cell) ? 7.2f : Hatch == cell ? 4.7f : 3.25f;
        }

        private void BuildMaze(MazeLayout maze, bool rejectExteriorRoofLanding = false)
        {
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            foreach (Vector2Int cell in maze.Cells.OrderBy(cell => cell.y).ThenBy(cell => cell.x))
            {
                Vector3 foot = maze.Point(cell);
                float height = maze.Ceiling(cell);
                bool grass = maze.Turf.Contains(cell) || maze.Shaft == cell;
                if (!maze.Void.Contains(cell))
                {
                    GameObject floor = Deck(maze.Hatch == cell ? "Collecting hatch" :
                        grass ? "Maze launch turf" : "Maze floor", foot, 4, 4,
                        maze.Hatch == cell ? blue : grass ? turf : stone, grass ? level.launchTurf : grip);
                    if (maze.Hatch == cell)
                        ruins.liftHatch = floor.GetComponent<Collider>();
                    if (maze.Turf.Contains(cell))
                        mazeJumpPads.Add(Zone("Maze jump pad", foot, new Vector3(4, 1.6f, 4)));
                }
                if (maze.Shaft != cell)
                    Block("Maze ceiling", foot + Vector3.up * (height + 0.17f), new Vector3(4.05f, 0.34f, 4.05f),
                        Quaternion.identity, dark, WhiteboxLevel.WallLayer);

                if (rejectExteriorRoofLanding && height < 4f)
                {
                    GameplayZone roof = Zone("Exterior roof recovery", foot + Vector3.up * (height + 0.52f),
                        new Vector3(4.05f, 0.32f, 4.05f));
                    roof.gameObject.AddComponent<LethalTrap>();
                }

                bool lampPlaced = false;
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int neighbor = cell + direction;
                    bool hasNeighbor = maze.Cells.Contains(neighbor);
                    bool open = maze.OpenFaces.Contains((cell, direction));
                    float adjacentHeight = hasNeighbor ? maze.Ceiling(neighbor) : 0f;
                    if (hasNeighbor && (adjacentHeight > height ||
                        (adjacentHeight == height && (direction.x < 0 || direction.y < 0))))
                        continue;

                    Vector3 outward = new(direction.x, 0, direction.y);
                    Vector3 edge = foot + outward * 2f;
                    Vector3 across = Vector3.Cross(Vector3.up, outward) * 2f;
                    float bottom = open ? adjacentHeight : 0f;
                    if (height > bottom && (!open || hasNeighbor))
                        Wall(edge - across + Vector3.up * bottom, edge + across + Vector3.up * bottom, height - bottom);

                    if (!open && !lampPlaced && !maze.Void.Contains(cell) && (cell.x + cell.y) % 2 == 0)
                    {
                        MazeLamp(edge - outward * 0.29f + Vector3.up * 2.35f, -outward);
                        lampPlaced = true;
                    }
                }
            }
        }

        private void MazeLamp(Vector3 position, Vector3 facing)
        {
            Decoration("Maze wall lamp", position, new Vector3(0.33f, 0.36f, 0.2f), Facing(facing), amber);
            GameObject source = new("Maze lamp light");
            source.transform.SetParent(section, false);
            source.transform.position = position + facing * 0.22f;
            Light light = source.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6.5f;
            light.intensity = 2.7f;
            light.color = new Color(1f, 0.73f, 0.43f);
        }

        private void SecondLap()
        {
            Section("03 Eight launch pads and wire");
            Arc("Approach to the jumps", 180, 224, 17, 18, 6);
            Vector3 pad = Ring(224, 18);
            for (int i = 0; i <= 8; i++)
            {
                Deck(i == 8 ? "Landing 8" : $"Turf {i + 1}", pad, 5.4f, 5.4f,
                    i == 8 ? stone : turf, i == 8 ? grip : level.launchTurf);
                Vector3 next = Ring(224 + (i + 1) * 17, pad.y + (i < 4 ? 0.15f : 0.7f));
                if (i == 4)
                {
                    Checkpoint(pad, next - pad);
                    Vector3 side = pad + Outward(pad) * 6;
                    Link("Optional key branch", pad + Outward(pad) * 2, side, 2.5f);
                    Deck("Optional key ledge", side, 3.5f, 3.5f);
                    Key(side);
                }
                if (i >= 4 && i < 8)
                {
                    Vector3 board = Vector3.Lerp(pad, next, 0.68f);
                    Vector3 across = Vector3.Cross(Vector3.up, (next - pad).normalized);
                    Wall(board - across * 2.4f, board + across * 2.4f, 2.4f);
                }
                if (i == 8)
                    break;
                pad = next;
            }
            Checkpoint(pad, Ring(368, pad.y) - pad);
            Vector3 split = Ring(371, pad.y + 0.25f);
            Link("Fork", pad, split, 7);
            Vector3 entry = Ring(430, 24.5f);
            Vector3 shortcut = Ring(395, 22.6f, 32);
            Link("Shortcut ramp", split, shortcut, 3.5f);
            Vector3 gate = Vector3.Lerp(split, shortcut, 0.16f);
            Door(gate, shortcut - split, 4.1f, 2.6f);
            Link("Shortcut return", shortcut, entry, 3.5f);
            Vector3 detourStart = Ring(375, 22, 39);
            Link("Detour approach", split, detourStart, 4);
            Arc("Trap detour", 375, 424, 22, 24.1f, 4, radius: 39);
            Pendulum(Ring(390, 22.64f, 39), Ring(396, 22.9f, 39) - Ring(390, 22.64f, 39));
            Link("Detour return", Ring(424, 24.1f, 39), entry, 4);
            Deck("Wire fork reunion", entry, 6, 6);
            Rails(430, 474, 24.5f, 27, false, 452);
            Arc("Climb approach", 474, 514, 27, 27.3f, 5);
            DressArc(474, 514, 27, 27.3f);
            Rails(514, 540, 27.3f, 27.5f, false);
            RelicSpur(Ring(506, Mathf.Lerp(27, 27.5f, 32f / 66f)), true, 8f);
        }

        private void ThirdLap()
        {
            Section("04 Rock and paired rails");
            Vector3 first = Ring(540, 27.5f);
            Deck("Climb approach", first, 6, 6);
            Convert(first, Form.Dodecahedron, "正十二面体");
            Vector3 last = first;
            for (int i = 1; i <= 11; i++)
            {
                Vector3 next = Ring(540 + i * 3, 27.5f + i * 0.47f, Radius + Mathf.Sin(i * 0.8f) * 0.8f);
                Link("Rock transition", last, next, 4);
                Deck("Bearing ledge", next, 3.6f, 2.1f);
                Vector3 face = next - Outward(next) * 3.8f - Vector3.up * 3.4f;
                Block("75 degree rock face", face, new Vector3(1.3f, 7f, 2.6f),
                    Facing(-Outward(next)) * Quaternion.Euler(15f, 0, 0), dark, WhiteboxLevel.WallLayer);
                last = next;
            }

            Vector3 exit = Ring(590, 33.15f);
            Checkpoint(last, exit - last);
            ruins.climbTop = Zone("Climb summit", last, new Vector3(3.8f, 1.5f, 3.4f));
            Vector3 across = Vector3.Cross(Vector3.up, (exit - last).normalized);
            Vector3 entry = last + (exit - last).normalized * 1.2f;
            Link("Channel apron", last, entry, 3.2f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 flank = across * sign * 1.29f + Vector3.up * 0.38f;
                Link("60 degree supporting flank", entry + flank, exit + flank, 1.7f, roll: sign * 59f);
                Vector3 lip = across * sign * 0.92f + Vector3.up * 0.08f;
                Link("Bearing edge", entry + lip, exit + lip, 0.3f, roll: sign * 28f);
            }
            Deck("Channel exit", exit, 5, 5);
            Checkpoint(exit, Ring(598, 33.5f) - exit);
            Convert(exit + (Ring(598, 33.5f) - exit).normalized * 1.4f, Form.Icosahedron, "正二十面体");
            Link("Paired wire approach", exit, Ring(598, 33.5f), 5);
            Rails(598, 667, 33.5f, 36.5f, true, 621, 644);
            Arc("Upper outer ring", 667, 773, 36.5f, 36.95f, 5.5f);
            DressArc(667, 773, 36.5f, 36.95f);
            Rails(773, 848, 36.95f, 37.3f, true, 797, 823);
            Arc("Door approach ring", 848, 900, 37.3f, 37.5f, 5.5f);
            DressArc(848, 900, 37.3f, 37.5f);
            RelicSpur(Ring(749, Mathf.Lerp(36.5f, 37.5f, 82f / 233f)), false, 10f);
        }

        private void FourthLap()
        {
            Section("05 Mechanisms and upper slope");
            Vector3 entrance = Ring(900, 37.5f);
            Deck("Required door checkpoint", entrance, 7, 7);
            Checkpoint(entrance, Ring(910, 37.7f) - entrance);
            Vector3 key = Ring(894, 37.5f, 43);
            Link("Local key branch", entrance, key, 3);
            Deck("Local key ledge", key, 4, 4);
            Key(key);
            Vector3 gate = Ring(910, 37.7f);
            Vector3 opening = Ring(922, 38);
            Link("Door approach", entrance, gate, 5);
            Door(gate, opening - gate, 5.7f, 3.8f);
            Link("Narrow passage approach", gate, opening, 5);
            Vector3 tunnelEnd = Ring(932, 38.2f);
            Vector3 forward = (tunnelEnd - opening).normalized;
            Deck("Small-form converter", opening, 5, 5);
            Convert(opening, Form.Tetrahedron, "正四面体");
            Link("Tetrahedron slot", opening, tunnelEnd, 1.1f);
            Vector3 slotEntry = opening + forward * 2f;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 side = right * sign * 1.76f + Vector3.up * 1.45f;
                Vector3 span = tunnelEnd - slotEntry;
                Block("Slot side masonry", (slotEntry + tunnelEnd) * 0.5f + side,
                    new Vector3(2.44f, 3.1f, span.magnitude + 0.3f), Quaternion.LookRotation(span), dark,
                    WhiteboxLevel.WallLayer);
            }
            Vector3 landing = tunnelEnd + Vector3.ProjectOnPlane(forward, Vector3.up).normalized * 2.6f;
            Link("Slot exit", tunnelEnd, landing, 4);
            Deck("Football converter", landing, 4.5f, 4.5f);
            Convert(landing, Form.Football, "足球");
            Vector3 slope = Ring(955, 40);
            Link("Pendulum slope", landing, slope, 3.6f);
            Pendulum(Vector3.Lerp(landing, slope, 0.62f), slope - landing);
            Vector3 last = slope;
            for (int i = 1; i <= 7; i++)
            {
                Vector3 next = Ring(955 + i * 4, 40 + i * 0.23f);
                TrapTile(last, next, i % 2 == 0);
                last = next;
            }
            Deck("Upper grass", last + (Ring(999, 42) - last).normalized, 4, 4, turf, level.launchTurf);
            Deck("Upper grass landing", Ring(1003, 42.8f), 5, 5);
            Arc("Spiral cable approach", 1003, 1014, 42.8f, 43f, 5.5f);
            RisingWire();
            Arc("Upper relic gallery", 1084, 1160, 47.1f, 47.2f, 5.5f);
            DressArc(1084, 1160, 47.1f, 47.2f);
            RelicSpur(Ring(1143, Mathf.Lerp(47.1f, 47.2f, 59f / 76f)), true, 10f);
            Rails(1160, 1223, 47.2f, 47.35f, false, 1192);
            Arc("Final climb", 1223, 1260, 47.35f, 47.4f, 5.5f);
            DressArc(1223, 1260, 47.35f, 47.4f);
            Vector3 top = Ring(1260, 47.4f);
            Deck("Slope summit", top, 6, 6);
            Checkpoint(top, -Outward(top));
        }

        private void RisingWire()
        {
            Vector3 entry = Ring(1014, 43);
            Vector3 exit = Ring(1084, 47.1f);
            Vector3 center = Ring(1049, 43.25f, 42);
            Vector3 outward = Outward(center);
            Vector3 tangent = Vector3.Cross(outward, Vector3.up);
            const float radius = 5.7f;
            const float rise = 4.65f;
            const int count = 132;
            Vector3 Point(float t)
            {
                float angle = t * (3f * Mathf.PI);
                return center + radius * (outward * Mathf.Sin(angle) - tangent * Mathf.Cos(angle)) +
                    Vector3.up * (t * rise);
            }

            Vector3 start = Point(0);
            Vector3 end = Point(1);
            Section("Rising spiral wire");
            Deck("Spiral approach landing", entry, 5.5f, 5.5f);
            Checkpoint(entry, start - entry);
            Wire(entry, start);
            Deck("Spiral foot landing", start, 5f, 5f);
            Checkpoint(start, outward);
            Vector3 last = start;
            for (int i = 1; i <= count; i++)
            {
                Vector3 next = Point(i / (float)count);
                Wire(last, next);
                last = next;
            }
            Deck("Spiral crown landing", end, 5f, 5f);
            Checkpoint(end, exit - end);
            Link("Spiral exit walkway", end, exit, 3.8f);
            Deck("Spiral return landing", exit, 5.5f, 5.5f);
            Decoration("Spiral support tower", center + Vector3.up * 0.4f, new Vector3(1.8f, 9f, 1.8f),
                Facing(outward), dark);
            Section("Upper outer ring continuation");
        }

        private void Summit()
        {
            Section("06 Crown and spiral chute");
            Deck("First crown launch", new Vector3(0, 47.4f, 33.4f), 5, 4, turf, level.launchTurf);
            Deck("Second crown launch", new Vector3(0, 48.4f, 20), 6, 5, turf, level.launchTurf);
            Deck("Tower crown landing", new Vector3(0, 49.4f, 6.8f), 8, 6);
            const float top = 49.4f;
            const float holeRadius = 1.65f;
            Vector3 mouth = new(0, top, 0);
            for (int i = 0; i < 24; i++)
            {
                Vector3 inner = Ring(i * 15, top, holeRadius);
                Vector3 outer = Ring(i * 15, top, 5.2f);
                Link("Circular rim", inner, outer, 1.27f);
            }
            ruins.slideMouth = Zone("Crown aperture", mouth - Vector3.up * 0.5f, new Vector3(3.1f, 2.3f, 3.1f));
            Vector3 intake = new(0, 46.5f, -0.75f);
            var chutePath = new List<Vector3> { intake };
            Vector3 last = intake;
            Vector3 intakeEnd = Ring(90, 44, 5.4f);
            Vector3 lastRight = Vector3.back;
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f;
                float u = 1 - t;
                Vector3 next = u * u * u * intake + 3 * u * u * t * new Vector3(2.9f, 45.5f, -2.4f) +
                    3 * u * t * t * new Vector3(5.4f, 44.7f, -2.6f) + t * t * t * intakeEnd;
                Vector3 right = i == 10 ? Vector3.right : Vector3.Cross(Vector3.up,
                    Vector3.ProjectOnPlane(next - last, Vector3.up).normalized);
                chutePath.Add(next);
                Link("Chute intake", last, next, 3.25f, roll: 9f);
                for (int sign = -1; sign <= 1; sign += 2)
                    Wall(last + lastRight * sign * 1.59f - Vector3.up * 0.3f,
                        next + right * sign * 1.59f - Vector3.up * 0.3f, 1.9f);
                last = next;
                lastRight = right;
            }
            const int count = 60;
            for (int i = 1; i <= count; i++)
            {
                float angle = 90 + i * 12;
                float y = Mathf.Lerp(44, 24, i / (float)count);
                Vector3 next = Ring(angle, y, 5.4f);
                chutePath.Add(next);
                Link("Chute bed", last, next, 3.25f, roll: 10f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float r = 5.4f + sign * 1.59f;
                    Wall(Ring(angle - 12, last.y - 0.34f, r), Ring(angle, y - 0.34f, r), 1.8f);
                }
                last = next;
            }
            Vector3 lip = last + Vector3.forward * 2.5f - Vector3.up * 0.6f;
            chutePath.Add(lip);
            ruins.chutePath = chutePath.ToArray();
            Link("Chute drop lip", last, lip, 3.25f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 side = Vector3.right * sign * 1.59f - Vector3.up * 0.3f;
                Wall(last + side, lip + side, 1.8f);
            }

            Vector3 goal = new(lip.x, -2f, lip.z + 1.1f);
            ruins.chuteDropTarget = goal;
            Deck("Underground catch basin", goal, 7f, 7f, green);
            level.goal = Zone("Football goal", goal, new Vector3(4.8f, 2.3f, 4.8f));
        }

        private void DressArc(float from, float to, float low, float high)
        {
            for (float angle = from + 12f; angle < to - 8f; angle += 18f)
            {
                float height = Mathf.Lerp(low, high, (angle - from) / (to - from));
                Vector3 basePoint = Ring(angle, height, Radius + 2.4f);
                Quaternion facing = Facing(-Outward(basePoint));
                Decoration("Ruins base", basePoint - Vector3.up * 0.22f, new Vector3(1.4f, 0.33f, 0.95f),
                    facing, dark);
                Decoration("Fractured pier", basePoint + Vector3.up * 0.58f, new Vector3(0.65f, 1.4f, 0.65f),
                    facing * Quaternion.Euler(0, 0, 8), stone);
                Decoration("Lintel fragment", basePoint + Vector3.up * 1.24f, new Vector3(0.97f, 0.19f, 0.83f),
                    facing, white);
            }
        }

        private void Decoration(string name, Vector3 center, Vector3 size, Quaternion rotation, Material material)
        {
            Object.DestroyImmediate(Block(name, center, size, rotation, material, 0).GetComponent<Collider>());
        }

        private void RelicSpur(Vector3 fork, bool outward, float distance)
        {
            Vector3 path = Outward(fork) * (outward ? 1f : -1f);
            Vector3 bend = fork + path * (distance * 0.55f);
            Vector3 side = Vector3.Cross(Vector3.up, path);
            Vector3 end = fork + path * distance + side * 2.2f;
            Link("Relic spur", fork, bend, 3.8f).GetComponent<Renderer>().sharedMaterial = dark;
            Link("Relic spur turn", bend, end, 3.8f).GetComponent<Renderer>().sharedMaterial = dark;
            Deck("Relic alcove", end, 4.7f, 4.7f);
            Marker("Relic trail marker", fork + path * 2f, blue);
            Marker("Relic trail marker", bend, blue);
            Relic(end);
        }

        private void Relic(Vector3 end)
        {
            GameplayZone relic = Zone("Optional relic", end, new Vector3(2f, 2f, 2f));
            GameObject crystal = Block("Cyan relic", end + Vector3.up * 0.85f, Vector3.one * 0.72f,
                Quaternion.Euler(35f, 45f, 0), blue, 0);
            Object.DestroyImmediate(crystal.GetComponent<Collider>());
            crystal.transform.SetParent(relic.transform, true);
            Marker("Relic plinth", end, white);
            relics.Add(relic);
        }

        private void Rails(float from, float to, float low, float high, bool paired, params float[] stops)
        {
            Deck("Wire start", Ring(from, low), 5.5f, 5.5f);
            Deck("Wire end", Ring(to, high), 5.5f, 5.5f);
            float[] landings = new[] { from }.Concat(stops).Append(to).ToArray();

            for (int span = 0; span < landings.Length - 1; span++)
            {
                float startAngle = landings[span];
                float endAngle = landings[span + 1];
                Vector3 Point(float angle) => RailPoint(angle, startAngle, endAngle,
                    Mathf.Lerp(low, high, (angle - from) / (to - from)), paired);

                Vector3 start = Point(startAngle);
                if (span != 0)
                {
                    Checkpoint(start, Point(startAngle + 0.5f) - start);
                    Deck("Wire rest", start, 5.5f, 5.5f);
                }

                int segments = Mathf.CeilToInt((endAngle - startAngle) * 2f);
                Vector3 previousOffset = RailOffset(startAngle, startAngle, Point);
                for (int i = 1; i <= segments; i++)
                {
                    float angle = Mathf.Lerp(startAngle, endAngle, i / (float)segments);
                    Vector3 end = Point(angle);
                    if (!paired)
                        Wire(start, end);
                    else
                    {
                        Vector3 offset = RailOffset(angle, startAngle, Point);
                        Wire(start - previousOffset, end - offset);
                        Wire(start + previousOffset, end + offset);
                        previousOffset = offset;
                    }
                    start = end;
                }
            }
        }

        private static Vector3 RailPoint(float angle, float from, float to, float height, bool paired)
        {
            float meters = (angle - from) * Mathf.Deg2Rad * Radius;
            float remaining = (to - angle) * Mathf.Deg2Rad * Radius;
            float envelope = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.6f, 5.5f, Mathf.Min(meters, remaining)));
            // Long flats joined by eased lateral steps make the square-wave course rollable.
            float phase = Mathf.Repeat(meters, 13f);
            float square = Mathf.SmoothStep(-1f, 1f, Mathf.InverseLerp(1f, 5.4f, phase)) -
                2f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.5f, 11.9f, phase));
            float ripple = Mathf.Sin((meters - 3.8f) * (2f * Mathf.PI / 6.8f));
            return Ring(angle, height + ripple * envelope * (paired ? 0.43f : 0.36f),
                Radius + square * envelope * (paired ? 0.90f : 0.76f));
        }

        private static Vector3 RailOffset(float angle, float from, System.Func<float, Vector3> point)
        {
            Vector3 tangent = Vector3.ProjectOnPlane(point(angle + 0.12f) - point(angle - 0.12f), Vector3.up).normalized;
            return Vector3.Cross(Vector3.up, tangent) * 1.05f +
                Vector3.up * (0.16f * Mathf.Sin((angle - from) * 0.39f));
        }

        private void Wire(Vector3 from, Vector3 to)
        {
            Vector3 axis = to - from;
            GameObject wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wire.name = "Steel cable";
            wire.layer = WhiteboxLevel.GroundLayer;
            wire.transform.SetParent(section, false);
            wire.transform.SetPositionAndRotation((from + to) * 0.5f - Vector3.up * 0.08f,
                Quaternion.FromToRotation(Vector3.up, axis.normalized));
            wire.transform.localScale = new Vector3(0.18f, axis.magnitude * 0.5f + 0.045f, 0.18f);
            Object.DestroyImmediate(wire.GetComponent<Collider>());
            MeshCollider collider = wire.AddComponent<MeshCollider>();
            collider.sharedMesh = wire.GetComponent<MeshFilter>().sharedMesh;
            collider.sharedMaterial = level.wireSurface;
            wire.GetComponent<Renderer>().sharedMaterial = steel;
        }

        private void Arc(string name, float from, float to, float low, float high, float width,
            float bank = 0, float radius = Radius)
        {
            int count = Mathf.CeilToInt((to - from) / 6f);
            for (int i = 0; i < count; i++)
            {
                Vector3 start = Ring(Mathf.Lerp(from, to, i / (float)count), Mathf.Lerp(low, high, i / (float)count), radius);
                Vector3 end = Ring(Mathf.Lerp(from, to, (i + 1f) / count), Mathf.Lerp(low, high, (i + 1f) / count), radius);
                Link(name, start, end, width, roll: bank);
            }
        }

        private void TrapTile(Vector3 from, Vector3 to, bool recurring)
        {
            GameObject tile = Link(recurring ? "Returning block" : "Crumbling block", from, to, 4.3f);
            tile.transform.SetParent(traps, true);
            var floor = new SerializedObject(tile.AddComponent<TrapFloor>());
            floor.FindProperty("recurring").boolValue = recurring;
            floor.FindProperty("restoreOnDeath").boolValue = true;
            floor.FindProperty("secondsBeforeDrop").floatValue = 0.95f;
            floor.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Pendulum(Vector3 foot, Vector3 forward)
        {
            GameObject pivot = new("Pendulum pivot");
            pivot.transform.SetParent(traps, false);
            pivot.transform.SetPositionAndRotation(foot + Vector3.up * 4.35f, Facing(forward));
            pivot.AddComponent<Rigidbody>().isKinematic = true;
            GameObject head = Block("Pendulum head", foot + Vector3.up * 0.95f,
                new Vector3(1.3f, 1.55f, 1.3f), pivot.transform.rotation, amber, WhiteboxLevel.WallLayer);
            head.transform.SetParent(pivot.transform, true);
            GameObject arm = Block("Pendulum arm", foot + Vector3.up * 2.7f,
                new Vector3(0.19f, 3.2f, 0.19f), pivot.transform.rotation, dark, WhiteboxLevel.WallLayer);
            arm.transform.SetParent(pivot.transform, true);
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            var trap = new SerializedObject(pivot.AddComponent<PendulumTrap>());
            trap.FindProperty("head").objectReferenceValue = head.GetComponent<Collider>();
            trap.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Key(Vector3 foot)
        {
            GameObject key = Block("Key", foot + Vector3.up * 0.5f, Vector3.one * 0.62f,
                Quaternion.Euler(0, 45, 0), amber, 0);
            key.GetComponent<Collider>().isTrigger = true;
            keys.Add(key.AddComponent<KeyPickup>());
        }

        private LockedDoor Door(Vector3 foot, Vector3 forward, float width, float height)
        {
            GameObject frame = new("Key door");
            frame.transform.SetParent(section, false);
            frame.transform.SetPositionAndRotation(foot, Facing(forward));
            Transform panel = Block("Lock panel", foot + Vector3.up * height * 0.5f,
                new Vector3(width, height, 0.55f), frame.transform.rotation, amber,
                WhiteboxLevel.WallLayer).transform;
            panel.SetParent(frame.transform, true);
            var permanent = frame.AddComponent<PermanentDoor>();
            permanent.doorPanel = panel;
            permanent.openOffset = Vector3.up * (height + 0.3f);
            LockedDoor door = frame.AddComponent<LockedDoor>();
            doors.Add(door);
            return door;
        }

        private void Checkpoint(Vector3 foot, Vector3 forward)
        {
            GameplayZone zone = Zone("Checkpoint", foot, new Vector3(2.4f, 1.3f, 2.4f));
            zone.respawnPoint = zone.transform;
            zone.transform.rotation = Facing(forward);
            Marker("Checkpoint marker", foot, blue);
            zone.feedback = Marker("Active checkpoint", foot + Vector3.up * 0.018f, green);
            zone.feedback.SetActive(false);
            checkpoints.Add(zone);
        }

        private void Convert(Vector3 foot, Form form, string name)
        {
            Marker("Converter", foot, white);
            converters.Add(new SpiralRuins.Converter
            {
                zone = Zone(name, foot, new Vector3(2.7f, 1.35f, 2.7f)),
                form = form
            });
        }

        private GameObject Marker(string name, Vector3 foot, Material material)
        {
            GameObject marker = Block(name, foot + Vector3.up * 0.043f, new Vector3(1.6f, 0.025f, 1.6f),
                Quaternion.identity, material, 0);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            return marker;
        }

        private GameplayZone Zone(string name, Vector3 center, Vector3 size)
        {
            GameObject zone = new(name);
            zone.transform.SetParent(section, false);
            zone.transform.position = center;
            var region = zone.AddComponent<BoxCollider>();
            region.size = size;
            region.isTrigger = true;
            GameplayZone gameplay = zone.AddComponent<GameplayZone>();
            gameplay.region = region;
            return gameplay;
        }

        private void Wall(Vector3 from, Vector3 to, float height)
        {
            Vector3 axis = to - from;
            Block("Wall", (from + to) * 0.5f + Vector3.up * (height * 0.5f),
                new Vector3(0.38f, height, axis.magnitude + 0.32f),
                Quaternion.LookRotation(axis, Vector3.up), dark, WhiteboxLevel.WallLayer);
        }

        private GameObject Deck(string name, Vector3 foot, float width, float length,
            Material material = null, PhysicsMaterial surface = null)
        {
            if (surface == level.launchTurf)
                foot.y += 0.025f;
            return Block(name, foot - Vector3.up * 0.32f, new Vector3(width, 0.64f, length),
                Quaternion.identity, material ? material : stone, WhiteboxLevel.GroundLayer,
                surface ? surface : grip);
        }

        private GameObject Link(string name, Vector3 from, Vector3 to, float width, float roll = 0)
        {
            Vector3 axis = to - from;
            Quaternion rotation = Quaternion.LookRotation(axis, Vector3.up) * Quaternion.Euler(0, 0, roll);
            return Block(name, (from + to) * 0.5f - rotation * Vector3.up * 0.28f,
                new Vector3(width, 0.56f, axis.magnitude + 0.35f), rotation, stone,
                WhiteboxLevel.GroundLayer, grip);
        }

        private GameObject Block(string name, Vector3 center, Vector3 size, Quaternion rotation,
            Material material, int layer, PhysicsMaterial surface = null)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = layer;
            box.transform.SetParent(section, false);
            box.transform.SetPositionAndRotation(center, rotation);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            box.GetComponent<Collider>().sharedMaterial = surface;
            return box;
        }

        private void Section(string name) => section = new GameObject(name).transform;
        private static T Load<T>(string asset) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Art + asset);
        private static Quaternion Facing(Vector3 path) => Quaternion.LookRotation(Vector3.ProjectOnPlane(path, Vector3.up));
        private static Vector3 Outward(Vector3 point) => Vector3.ProjectOnPlane(point, Vector3.up).normalized;

        private static Vector3 Ring(float angle, float height, float radius = Radius)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, height, -Mathf.Cos(radians) * radius);
        }
    }
}
