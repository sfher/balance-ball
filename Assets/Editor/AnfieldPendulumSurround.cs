using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldPendulumSurround
    {
        const int Red = 0;
        const int DeepRed = 1;
        const int Chalk = 2;
        const int Gold = 3;
        const int Steel = 4;
        const int Concrete = 5;
        const int SignalRed = 6;

        const float PedestalX = 2.925f;
        const float PedestalZ = 0.40f;
        const float StandingY = -4.35f;

        internal static void BuildPedestal(Transform root, Func<string, Mesh, Mesh> save, Material[] palette)
        {
            var deck = new AssemblyMesh();
            // The full deck stays within x = 2.25–3.60 m in the rest-pivot frame.
            deck.Casting(Concrete, PedestalX, PedestalZ, 1.35f, 2.22f, 0.16f, StandingY - 0.12f, StandingY);
            deck.Casting(Red, PedestalX, PedestalZ, 1.35f, 2.17f, 0.14f, StandingY - 0.42f, StandingY - 0.12f);
            deck.Casting(Steel, PedestalX, PedestalZ, 1.18f, 1.99f, 0.11f, StandingY - 0.57f, StandingY - 0.42f);
            deck.Casting(DeepRed, PedestalX, PedestalZ, 1.22f, 2.01f, 0.115f, StandingY - 0.445f, StandingY - 0.39f);

            foreach (var direction in new[] { -1f, 1f })
            {
                var edge = PedestalZ + direction * 1.085f;
                deck.Box(Chalk, new(PedestalX, StandingY - 0.19f, edge), new(0.99f, 0.048f, 0.016f));
                deck.Box(Steel, new(PedestalX, StandingY - 0.308f, edge), new(0.48f, 0.136f, 0.028f));

                for (var slat = -1; slat <= 1; slat++)
                {
                    var panelX = PedestalX + slat * 0.125f;
                    var z = edge + direction * 0.018f;
                    deck.Beam(Gold, new(panelX - 0.021f, StandingY - 0.347f, z),
                        new(panelX + 0.021f, StandingY - 0.268f, z), 0.037f, 0.012f);
                }

                var mountZ = PedestalZ + direction * 0.79f;
                deck.Casting(Steel, PedestalX, mountZ, 1.07f, 0.29f, 0.052f, StandingY - 0.69f, StandingY - 0.54f);
                deck.Box(Gold, new(PedestalX, StandingY + 0.002f, PedestalZ + direction * 0.925f),
                    new(0.69f, 0.006f, 0.047f));
                foreach (var x in new[] { 2.43f, 3.42f })
                    deck.Casting(Steel, x, mountZ, 0.087f, 0.087f, 0.019f, StandingY - 0.005f, StandingY + 0.026f);
            }

            deck.Casting(Steel, 2.96f, PedestalZ, 0.95f, 0.69f, 0.11f, -6.19f, -5.91f);
            deck.Casting(Concrete, 2.96f, PedestalZ, 1.07f, 0.78f, 0.14f, -6.29f, -6.17f);
            deck.Box(Steel, new(2.98f, -5.39f, PedestalZ), new(0.66f, 1.19f, 0.36f));
            deck.Box(Red, new(2.98f, -5.39f, PedestalZ), new(0.71f, 1.22f, 0.24f));
            foreach (var x in new[] { 2.55f, 3.37f })
            {
                foreach (var direction in new[] { -1f, 1f })
                    deck.Beam(Red, new(x, -5.98f, PedestalZ + direction * 0.19f),
                        new(x, -4.88f, PedestalZ + direction * 0.92f), 0.23f, 0.19f);
                deck.Beam(Steel, new(x, -5.11f, PedestalZ - 0.76f),
                    new(x, -5.11f, PedestalZ + 0.76f), 0.105f, 0.11f);
            }

            deck.Install(root, "OuterPedestal", save, palette, ShadowCastingMode.On);
        }

        internal static void BuildWarning(Transform root, float roadWidth, Func<string, Mesh, Mesh> save, Material[] palette)
        {
            var roadName = roadWidth > 3.8f ? "Trap detour" : "Pendulum slope";
            Physics.SyncTransforms();
            if (!RoadPoint(0, 0, 0, out _))
                throw new InvalidOperationException($"No '{roadName}' road below the pendulum warning zone.");

            var marking = new AssemblyMesh();
            var outer = roadWidth * 0.5f - 0.27f;
            var inner = outer - 0.10f;
            var bandCount = Mathf.RoundToInt(inner * 2 / 0.31f);
            const float halfLength = 0.62f;
            const float margin = 0.09f;
            const float slant = 0.62f;

            Strip(Steel, -halfLength, halfLength, _ => -outer, _ => outer, 0.022f);
            Strip(Gold, -halfLength + 0.028f, -halfLength + 0.056f, _ => -inner, _ => inner, 0.026f);
            Strip(Gold, halfLength - 0.056f, halfLength - 0.028f, _ => -inner, _ => inner, 0.026f);
            for (var band = -1; band <= bandCount; band++)
            {
                var left = -inner + band * inner * 2 / bandCount;
                var right = left + inner * 2 / bandCount;
                Strip(band % 2 == 0 ? SignalRed : Chalk, -halfLength + margin, halfLength - margin,
                    z => Mathf.Clamp(left + slant * z, -inner, inner),
                    z => Mathf.Clamp(right + slant * z, -inner, inner), 0.029f);
            }

            marking.Install(root, "Sweep warning stripes", save, palette, ShadowCastingMode.Off);

            void Strip(int material, float near, float far, Func<float, float> left, Func<float, float> right, float height)
            {
                var rows = Mathf.Max(1, Mathf.CeilToInt((far - near) / 0.12f));
                var columns = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(right(near) - left(near), right(far) - left(far)) / 0.18f));
                for (var row = 0; row < rows; row++)
                {
                    var z0 = Mathf.Lerp(near, far, row / (float)rows);
                    var z1 = Mathf.Lerp(near, far, (row + 1f) / rows);
                    var lowStart = left(z0);
                    var lowEnd = right(z0);
                    var highStart = left(z1);
                    var highEnd = right(z1);
                    if (lowEnd - lowStart < 0.0001f && highEnd - highStart < 0.0001f)
                        continue;
                    for (var column = 0; column < columns; column++)
                    {
                        var u0 = column / (float)columns;
                        var u1 = (column + 1f) / columns;
                        if (RoadPoint(Mathf.Lerp(lowStart, lowEnd, u0), z0, height, out var a) &&
                            RoadPoint(Mathf.Lerp(highStart, highEnd, u0), z1, height, out var b) &&
                            RoadPoint(Mathf.Lerp(highStart, highEnd, u1), z1, height, out var c) &&
                            RoadPoint(Mathf.Lerp(lowStart, lowEnd, u1), z0, height, out var d))
                            marking.Quad(material, a, b, c, d);
                    }
                }
            }

            bool RoadPoint(float x, float z, float height, out Vector3 point)
            {
                var reference = root.TransformPoint(new Vector3(x, StandingY, z));
                var farthest = float.NegativeInfinity;
                point = default;
                foreach (var hit in Physics.RaycastAll(reference + Vector3.up * 0.9f, Vector3.down, 1.8f,
                    1 << WhiteboxLevel.GroundLayer, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.name != roadName || hit.collider.gameObject.scene != root.gameObject.scene ||
                        hit.normal.y < 0.75f || hit.point.y <= farthest)
                        continue;
                    farthest = hit.point.y;
                    point = root.InverseTransformPoint(hit.point + Vector3.up * height);
                }
                return !float.IsNegativeInfinity(farthest);
            }
        }

        sealed class AssemblyMesh
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly SortedDictionary<int, List<int>> faces = new();

            internal void Casting(int material, float x, float z, float width, float length, float corner, float low, float high)
            {
                var left = x - width * 0.5f;
                var right = x + width * 0.5f;
                var front = z - length * 0.5f;
                var back = z + length * 0.5f;
                var rim = new Vector3[]
                {
                    new(left + corner, low, front), new(right - corner, low, front),
                    new(right, low, front + corner), new(right, low, back - corner),
                    new(right - corner, low, back), new(left + corner, low, back),
                    new(left, low, back - corner), new(left, low, front + corner)
                };
                var rise = Vector3.up * (high - low);
                for (var i = 0; i < rim.Length; i++)
                {
                    var a = rim[i];
                    var b = rim[(i + 1) % rim.Length];
                    Quad(material, a, a + rise, b + rise, b);
                    Triangle(material, new Vector3(x, low, z), a, b);
                    Triangle(material, new Vector3(x, high, z), b + rise, a + rise);
                }
            }

            internal void Box(int material, Vector3 center, Vector3 size, Quaternion? orientation = null)
            {
                var half = size * 0.5f;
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

            internal void Beam(int material, Vector3 start, Vector3 end, float width, float depth)
            {
                var axis = end - start;
                var orientation = Quaternion.LookRotation(axis);
                Box(material, (start + end) * 0.5f, new Vector3(width, depth, axis.magnitude), orientation);
            }

            internal void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(material, a, b, c);
                Triangle(material, a, c, d);
            }

            void Triangle(int material, Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-11f)
                    return;
                if (!faces.TryGetValue(material, out var indices))
                    faces.Add(material, indices = new List<int>());
                indices.Add(vertices.Count);
                indices.Add(vertices.Count + 1);
                indices.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                uv.Add(Vector2.zero);
                uv.Add(Vector2.up);
                uv.Add(Vector2.one);
            }

            internal void Install(Transform root, string name, Func<string, Mesh, Mesh> save, Material[] palette,
                ShadowCastingMode shadowCasting)
            {
                var mesh = new Mesh { name = name, subMeshCount = faces.Count };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                var materials = new Material[faces.Count];
                var slot = 0;
                foreach (var face in faces)
                {
                    mesh.SetTriangles(face.Value, slot);
                    materials[slot++] = palette[face.Key];
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var node = new GameObject(name);
                node.transform.SetParent(root, false);
                node.AddComponent<MeshFilter>().sharedMesh = save(name, mesh);
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = shadowCasting;
            }
        }
    }
}
