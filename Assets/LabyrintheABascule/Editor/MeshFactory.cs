using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Labyrinthe.EditorTools
{
    /// <summary>
    /// Fabrique les maillages du plateau : fond percé de trous ronds, boîtes avec des UV
    /// à l'échelle (le bois n'est pas étiré), puits des trous, anneaux et disques.
    /// </summary>
    internal static class MeshFactory
    {
        /// <summary>Taille (m) couverte par une répétition de la texture de bois.</summary>
        public const float UvWorldSize = 4f;
        private const int CircleSegments = 32; // multiple de 4 : les coins du carré tombent sur un segment

        // ------------------------------------------------------------------ Fond du plateau

        /// <summary>
        /// Surface supérieure du plateau (y = 0), une case = cellSize × cellSize,
        /// avec un trou rond au centre des cases listées. Les sommets communs sont fusionnés :
        /// la bille roule sans à-coups d'une case à l'autre.
        /// </summary>
        public static Mesh Floor(MazeData maze, float cellSize, float holeRadius, Func<Vector2Int, Vector3> cellCenter)
        {
            var builder = new SurfaceBuilder();
            float h = cellSize * 0.5f;

            for (int r = 0; r < maze.Height; r++)
            {
                for (int c = 0; c < maze.Width; c++)
                {
                    var cell = new Vector2Int(c, r);
                    Vector3 center = cellCenter(cell);
                    if (maze.GetCell(cell) != CellKind.Hole)
                    {
                        Vector3 a = center + new Vector3(-h, 0f, -h);
                        Vector3 b = center + new Vector3(h, 0f, -h);
                        Vector3 cc = center + new Vector3(h, 0f, h);
                        Vector3 d = center + new Vector3(-h, 0f, h);
                        builder.AddTriangleUp(a, b, cc);
                        builder.AddTriangleUp(a, cc, d);
                        continue;
                    }

                    // Case percée : anneau entre le cercle du trou et le bord carré de la case.
                    for (int i = 0; i < CircleSegments; i++)
                    {
                        float a0 = Mathf.PI * 0.25f + i * Mathf.PI * 2f / CircleSegments;
                        float a1 = Mathf.PI * 0.25f + (i + 1) * Mathf.PI * 2f / CircleSegments;
                        Vector3 in0 = center + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * holeRadius;
                        Vector3 in1 = center + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * holeRadius;
                        Vector3 out0 = center + SquarePoint(a0, h);
                        Vector3 out1 = center + SquarePoint(a1, h);
                        builder.AddTriangleUp(in0, out0, out1);
                        builder.AddTriangleUp(in0, out1, in1);
                    }
                }
            }

            Mesh mesh = builder.ToMesh("Floor");
            return mesh;
        }

        /// <summary>Point du bord d'un carré de demi-côté h, dans la direction de l'angle.</summary>
        private static Vector3 SquarePoint(float angle, float h)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            float t = h / Mathf.Max(Mathf.Abs(cos), Mathf.Abs(sin));
            return new Vector3(cos * t, 0f, sin * t);
        }

        // ------------------------------------------------------------------ Boîtes

        /// <summary>Boîte centrée sur l'origine ; le fil du bois suit la plus grande dimension.</summary>
        public static Mesh Box(Vector3 size, string name)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            Vector3 half = size * 0.5f;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 n = axes[axis] * sign;
                    int ia = (axis + 1) % 3, ib = (axis + 2) % 3;
                    // u suit l'axe le plus long de la face (le fil du bois).
                    if (size[ib] > size[ia]) { int tmp = ia; ia = ib; ib = tmp; }
                    Vector3 A = axes[ia], B = axes[ib];
                    float ha = half[ia], hb = half[ib];
                    Vector3 c = n * half[axis];

                    int start = vertices.Count;
                    Vector3[] corners =
                    {
                        c - A * ha - B * hb, c + A * ha - B * hb, c + A * ha + B * hb, c - A * ha + B * hb
                    };
                    Vector2[] faceUv =
                    {
                        new Vector2(-ha, -hb), new Vector2(ha, -hb), new Vector2(ha, hb), new Vector2(-ha, hb)
                    };
                    for (int k = 0; k < 4; k++)
                    {
                        vertices.Add(corners[k]);
                        normals.Add(n);
                        uvs.Add(faceUv[k] / UvWorldSize);
                    }

                    // Ordre des sommets choisi pour que la face soit visible de l'extérieur.
                    bool outward = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), n) > 0f;
                    if (outward)
                        triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                    else
                        triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ Trous et repères

        /// <summary>Intérieur d'un trou : paroi cylindrique (vue de l'intérieur) + fond.</summary>
        public static Mesh Pit(float radius, float depth)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int i = 0; i <= CircleSegments; i++)
            {
                float a = i * Mathf.PI * 2f / CircleSegments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(dir * radius);
                vertices.Add(dir * radius + Vector3.down * depth);
                normals.Add(-dir);
                normals.Add(-dir);
            }
            for (int i = 0; i < CircleSegments; i++)
            {
                int t0 = i * 2, b0 = t0 + 1, t1 = t0 + 2, b1 = t0 + 3;
                AddFacing(triangles, vertices, t0, t1, b1, -FlatDir(vertices[t0] + vertices[t1]));
                AddFacing(triangles, vertices, t0, b1, b0, -FlatDir(vertices[t0] + vertices[t1]));
            }

            int centerIndex = vertices.Count;
            vertices.Add(Vector3.down * depth);
            normals.Add(Vector3.up);
            int ringStart = vertices.Count;
            for (int i = 0; i <= CircleSegments; i++)
            {
                float a = i * Mathf.PI * 2f / CircleSegments;
                vertices.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius + Vector3.down * depth);
                normals.Add(Vector3.up);
            }
            for (int i = 0; i < CircleSegments; i++)
                AddFacing(triangles, vertices, centerIndex, ringStart + i, ringStart + i + 1, Vector3.up);

            var mesh = new Mesh { name = "Pit" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Anneau plat (y = 0) entre deux rayons, tourné vers le haut.</summary>
        public static Mesh Ring(float innerRadius, float outerRadius, string name)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= CircleSegments; i++)
            {
                float a = i * Mathf.PI * 2f / CircleSegments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(dir * innerRadius);
                vertices.Add(dir * outerRadius);
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(i / (float)CircleSegments, 0f));
                uvs.Add(new Vector2(i / (float)CircleSegments, 1f));
            }
            for (int i = 0; i < CircleSegments; i++)
            {
                int i0 = i * 2, o0 = i0 + 1, i1 = i0 + 2, o1 = i0 + 3;
                AddFacing(triangles, vertices, i0, o0, o1, Vector3.up);
                AddFacing(triangles, vertices, i0, o1, i1, Vector3.up);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Disque plat (y = 0) tourné vers le haut.</summary>
        public static Mesh Disc(float radius, string name)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.up };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangles = new List<int>();
            for (int i = 0; i <= CircleSegments; i++)
            {
                float a = i * Mathf.PI * 2f / CircleSegments;
                vertices.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a)));
            }
            for (int i = 1; i <= CircleSegments; i++)
                AddFacing(triangles, vertices, 0, i, i + 1, Vector3.up);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 FlatDir(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0f ? v.normalized : Vector3.forward;
        }

        /// <summary>Ajoute un triangle en choisissant l'ordre des sommets pour qu'il regarde vers « facing ».</summary>
        private static void AddFacing(List<int> triangles, List<Vector3> v, int a, int b, int c, Vector3 facing)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, facing) >= 0f) triangles.AddRange(new[] { a, b, c });
            else triangles.AddRange(new[] { a, c, b });
        }

        // ------------------------------------------------------------------ Assemblage

        /// <summary>Surface plane tournée vers le haut, avec fusion des sommets identiques.</summary>
        private sealed class SurfaceBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();
            private readonly Dictionary<Vector3Int, int> lookup = new Dictionary<Vector3Int, int>();

            private int Vertex(Vector3 p)
            {
                // Clé arrondie au dixième de millimètre : deux cases voisines partagent leurs sommets.
                var key = new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
                if (lookup.TryGetValue(key, out int index)) return index;
                index = vertices.Count;
                vertices.Add(p);
                lookup[key] = index;
                return index;
            }

            public void AddTriangleUp(Vector3 a, Vector3 b, Vector3 c)
            {
                int ia = Vertex(a), ib = Vertex(b), ic = Vertex(c);
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y >= 0f) triangles.AddRange(new[] { ia, ib, ic });
                else triangles.AddRange(new[] { ia, ic, ib });
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                var normals = new List<Vector3>(vertices.Count);
                var uvs = new List<Vector2>(vertices.Count);
                foreach (Vector3 p in vertices)
                {
                    normals.Add(Vector3.up);
                    uvs.Add(new Vector2(p.x, p.z) / UvWorldSize);
                }
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }

    /// <summary>Range tous les maillages d'un niveau dans un seul fichier .asset.</summary>
    internal sealed class MeshStore
    {
        private readonly string path;
        private readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        private Mesh mainAsset;

        public MeshStore(string path)
        {
            this.path = path;
            Paths.EnsureFolder(Paths.Meshes);
            AssetDatabase.DeleteAsset(path);
        }

        public Mesh Get(string key, Func<Mesh> create)
        {
            if (cache.TryGetValue(key, out Mesh mesh)) return mesh;
            mesh = create();
            mesh.name = key;
            if (mainAsset == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                mainAsset = mesh;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, mainAsset);
            }
            cache[key] = mesh;
            return mesh;
        }
    }
}
