using System.Collections.Generic;
using UnityEngine;

namespace Warsztat.Interaction
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WorkshopPropMesh : MonoBehaviour
    {
        public enum Shape { Arrow, Wrench, Nut, Tape, TapeCore }

        [SerializeField] Shape shape;
        Mesh _mesh;

        public void SetShape(Shape value)
        {
            shape = value;
            Rebuild();
        }

        void OnEnable() => Rebuild();

        void OnDisable() => ReleaseMesh();

        void Rebuild()
        {
            ReleaseMesh();
            _mesh = shape switch
            {
                Shape.Arrow => BuildArrow(),
                Shape.Wrench => BuildWrench(),
                Shape.Nut => BuildRing(6, 0.015f, 0.0075f, 0.012f),
                Shape.Tape => BuildRing(48, 0.034f, 0.022f, 0.023f),
                Shape.TapeCore => BuildRing(48, 0.0223f, 0.018f, 0.025f),
                _ => null
            };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void ReleaseMesh()
        {
            if (_mesh == null) return;
            GetComponent<MeshFilter>().sharedMesh = null;
            if (Application.IsPlaying(gameObject)) Destroy(_mesh);
            else DestroyImmediate(_mesh);
            _mesh = null;
        }

        static Mesh BuildArrow()
        {
            Vector2[] outline =
            {
                new(-0.018f, 0.07f), new(-0.018f, -0.005f), new(-0.056f, -0.005f),
                new(0f, -0.07f), new(0.056f, -0.005f), new(0.018f, -0.005f), new(0.018f, 0.07f)
            };
            int[] face = { 0, 1, 5, 0, 5, 6, 2, 3, 1, 1, 3, 5, 5, 3, 4 };
            return Extrude(outline, face, 0.018f, true, "Strzałka");
        }

        static Mesh BuildWrench()
        {
            Vector2[] outline =
            {
                new(-0.11f, -0.015f), new(0.065f, -0.015f), new(0.093f, -0.032f),
                new(0.145f, -0.035f), new(0.145f, -0.018f), new(0.111f, -0.012f),
                new(0.105f, 0f), new(0.111f, 0.012f), new(0.145f, 0.018f), new(0.145f, 0.035f),
                new(0.093f, 0.032f), new(0.065f, 0.015f), new(-0.11f, 0.015f),
                new(-0.12f, 0.007f), new(-0.12f, -0.007f)
            };
            int[] face =
            {
                14, 0, 1, 1, 2, 3, 1, 3, 4, 14, 1, 4, 14, 4, 5, 14, 5, 6,
                14, 6, 7, 14, 7, 8, 8, 9, 10, 8, 10, 11, 14, 8, 11, 14, 11, 12, 12, 13, 14
            };
            return Extrude(outline, face, 0.02f, false, "Klucz płaski");
        }

        static Mesh Extrude(Vector2[] outline, int[] face, float depth, bool upright, string name)
        {
            var surface = new MeshSurface();
            Vector3 Point(int index, float side)
            {
                Vector2 point = outline[index];
                float edge = side * depth / 2f;
                return upright ? new Vector3(point.x, point.y, edge) : new Vector3(point.x, -edge, point.y);
            }

            for (int i = 0; i < face.Length; i += 3)
            {
                int a = face[i], b = face[i + 1], c = face[i + 2];
                surface.Triangle(Point(a, 1), Point(b, 1), Point(c, 1));
                surface.Triangle(Point(c, -1), Point(b, -1), Point(a, -1));
            }
            for (int a = 0; a < outline.Length; a++)
            {
                int b = (a + 1) % outline.Length;
                surface.Quad(Point(b, 1), Point(a, 1), Point(a, -1), Point(b, -1));
            }
            return surface.Create(name);
        }

        static Mesh BuildRing(int sides, float outerRadius, float innerRadius, float height)
        {
            var surface = new MeshSurface();
            Vector3 Point(int index, float radius, float y)
            {
                float angle = (index % sides) * (2f * Mathf.PI / sides);
                return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }

            float top = height / 2f;
            for (int i = 0; i < sides; i++)
            {
                int next = i + 1;
                Vector3 outerA = Point(i, outerRadius, top), outerB = Point(next, outerRadius, top);
                Vector3 innerA = Point(i, innerRadius, top), innerB = Point(next, innerRadius, top);
                Vector3 drop = Vector3.down * height;
                surface.Quad(innerA, innerB, outerB, outerA);
                surface.Quad(outerA + drop, outerB + drop, innerB + drop, innerA + drop);
                surface.Quad(outerA, outerB, outerB + drop, outerA + drop);
                surface.Quad(innerB, innerA, innerA + drop, innerB + drop);
            }
            return surface.Create("Pierścień");
        }

        sealed class MeshSurface
        {
            readonly List<Vector3> _vertices = new();
            readonly List<Vector2> _uv = new();
            readonly List<int> _indices = new();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                AddVertex(a);
                AddVertex(b);
                AddVertex(c);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            void AddVertex(Vector3 point)
            {
                _indices.Add(_vertices.Count);
                _vertices.Add(point);
                _uv.Add(new Vector2(point.x, point.z) * 10f);
            }

            public Mesh Create(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
