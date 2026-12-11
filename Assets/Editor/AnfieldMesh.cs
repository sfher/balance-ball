using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BalanceBall.EditorTools
{
    // Author in metres in a local work frame. Bake into the destination parent's space once.
    internal sealed class AnfieldMesh
    {
        public Vector3 Origin;
        public Quaternion Rotation = Quaternion.identity;
        readonly List<Vector3> positions = new();
        readonly List<Vector2> uvs = new();
        readonly SortedDictionary<int, List<int>> indices = new();

        public void Frame(Vector3 origin, Quaternion rotation)
        {
            Origin = origin;
            Rotation = rotation;
        }

        List<int> Faces(int color)
        {
            if (!indices.TryGetValue(color, out var faces))
                indices.Add(color, faces = new List<int>());
            return faces;
        }

        void Vertex(Vector3 point, float u, float v)
        {
            positions.Add(Origin + Rotation * point);
            uvs.Add(new Vector2(u, v));
        }

        public void Triangle(int color, Vector3 a, Vector3 b, Vector3 c)
        {
            var start = positions.Count;
            var faces = Faces(color);
            faces.Add(start);
            faces.Add(start + 1);
            faces.Add(start + 2);
            Vertex(a, 0, 0);
            Vertex(b, 0, 1);
            Vertex(c, 1, 1);
        }

        public void Quad(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var first = positions.Count;
            var faces = Faces(color);
            faces.Add(first);
            faces.Add(first + 1);
            faces.Add(first + 2);
            faces.Add(first);
            faces.Add(first + 2);
            faces.Add(first + 3);
            var u = 1f;
            var v = 1f;
            if (color == AnfieldDress.Brick)
            {
                u = Vector3.Distance(a, d) * .78f;
                v = Vector3.Distance(a, b) * 1.05f;
            }
            Vertex(a, 0, 0);
            Vertex(b, 0, v);
            Vertex(c, u, v);
            Vertex(d, u, 0);
        }

        public void Box(int color, Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var orientation = rotation ?? Quaternion.identity;
            var x = orientation * Vector3.right * (size.x * .5f);
            var y = orientation * Vector3.up * (size.y * .5f);
            var z = orientation * Vector3.forward * (size.z * .5f);
            Face(center - z, x, y);
            Face(center + z, -x, y);
            Face(center + x, z, y);
            Face(center - x, -z, y);
            Face(center + y, x, z);
            Face(center - y, -x, z);
            void Face(Vector3 p, Vector3 horizontal, Vector3 vertical)
            {
                Quad(color, p - horizontal - vertical, p - horizontal + vertical,
                    p + horizontal + vertical, p + horizontal - vertical);
            }
        }

        public void Beam(int color, Vector3 a, Vector3 b, float width, float depth)
        {
            var delta = b - a;
            if (delta.sqrMagnitude < 1e-10f) return;
            var up = Mathf.Abs(delta.normalized.y) > .995f ? Vector3.forward : Vector3.up;
            Box(color, (a + b) * .5f, new(width, depth, delta.magnitude), Quaternion.LookRotation(delta, up));
        }

        public void Tube(int color, Vector3 a, Vector3 b, float radius, int sides = 8)
        {
            var axis = (b - a).normalized;
            if (axis.sqrMagnitude < .5f) return;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .98f ? Vector3.up : Vector3.forward).normalized * radius;
            var v = Vector3.Cross(axis, u);
            var previous = u;
            for (var i = 1; i <= sides; i++)
            {
                var angle = i * 2 * Mathf.PI / sides;
                var next = Mathf.Cos(angle) * u + Mathf.Sin(angle) * v;
                Quad(color, a + previous, a + next, b + next, b + previous);
                Triangle(color, a, a + next, a + previous);
                Triangle(color, b, b + previous, b + next);
                previous = next;
            }
        }

        public static Vector3 Radial(float radians) => new(Mathf.Sin(radians), 0, Mathf.Cos(radians));

        public void Ring(int color, Vector3 center, float radius, float width, int sides = 40)
        {
            var outer = radius + width * .5f;
            var inner = radius - width * .5f;
            var a = Vector3.forward;
            for (var i = 1; i <= sides; i++)
            {
                var b = Radial(i * 2 * Mathf.PI / sides);
                Quad(color, center + a * inner, center + a * outer, center + b * outer, center + b * inner);
                a = b;
            }
        }

        public void Disc(int color, Vector3 center, float radius, int sides = 24)
        {
            var a = Vector3.forward * radius;
            for (var i = 1; i <= sides; i++)
            {
                var b = Radial(i * 2 * Mathf.PI / sides) * radius;
                Triangle(color, center, center + a, center + b);
                a = b;
            }
        }

        public void Sign(int color, Vector3 center, float width, float height)
        {
            var x = Vector3.right * (width * .5f);
            var y = Vector3.up * (height * .5f);
            Quad(color, center - x - y, center - x + y, center + x + y, center + x - y);
        }

        public void ArchedSign(int color, Vector3 center, float width, float height, float rise)
        {
            var faces = Faces(color);
            for (int i = 0; i <= 32; ++i)
            {
                float u = i / 32f, x = (u - .5f) * width;
                var p = center + new Vector3(x, rise * 4 * u * (1 - u), 0);
                int k = positions.Count;
                Vertex(p, u, 0);
                Vertex(p + Vector3.up * height, u, 1);
                if (i > 0) faces.AddRange(new[] { k-2, k-1, k+1, k-2, k+1, k });
            }
        }

        public void Bird(int color, Vector3 center, float height)
        {
            // A faceted cormorant with raised pinions, a split tail and a sprig in its bill.
            Vector3 P(float x, float y) => center + new Vector3(x, y, 0) * height;
            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                Triangle(color, a, b, c);
                Triangle(color, c, b, a);
            }
            var chest = P(-.16f, .06f);
            var back = P(.10f, .08f);
            var belly = P(-.04f, -.25f);
            var throat = P(-.24f, .31f);
            Facet(chest, back, belly);
            Facet(back, P(.24f, -.13f), belly);
            Facet(chest, throat, back);
            Facet(throat, P(-.10f, .35f), back);
            Facet(throat, P(-.21f, .45f), P(-.10f, .35f));
            Facet(P(-.40f, .34f), throat, P(-.21f, .42f));
            Facet(back, P(.34f, .50f), P(.28f, -.03f));
            Facet(back, P(.28f, -.03f), P(.12f, -.14f));
            Facet(back, P(.16f, .43f), P(.24f, .29f));
            Facet(P(.08f, -.17f), P(.21f, -.08f), P(.40f, -.35f));
            Facet(P(.03f, -.18f), P(.14f, -.13f), P(.20f, -.38f));
            foreach (var side in new[] { -1, 1 })
            {
                var x = side * .065f;
                Beam(color, P(x, -.17f), P(x + .018f, -.46f), .035f * height, .035f * height);
                Beam(color, P(x - .075f, -.46f), P(x + .035f, -.46f), .04f * height, .04f * height);
            }
            Beam(color, P(-.34f, .36f), P(-.28f, .17f), .017f * height, .017f * height);
            Facet(P(-.375f, .25f), P(-.28f, .17f), P(-.30f, .27f));
        }

        internal Mesh Bake(string name, Transform parent, IReadOnlyList<Material> palette, out Material[] materials)
        {
            if (positions.Count == 0)
                throw new InvalidOperationException($"Empty visual mesh: {name}");
            var mesh = new Mesh { name = name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var toLocal = parent.worldToLocalMatrix;
            mesh.SetVertices(positions.Select(toLocal.MultiplyPoint3x4).ToList());
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = indices.Count;
            materials = new Material[indices.Count];
            var slot = 0;
            foreach (var pair in indices)
            {
                materials[slot] = palette[pair.Key];
                mesh.SetTriangles(pair.Value, slot++, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
