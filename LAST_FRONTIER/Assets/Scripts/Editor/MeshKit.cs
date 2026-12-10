using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Construcción de mallas procedurales low-poly (estilo realista simplificado, sombreado plano)
    /// y combinación por material para minimizar draw calls en móvil.
    /// </summary>
    public class MeshKit
    {
        private readonly List<List<CombineInstance>> groups = new List<List<CombineInstance>>();

        public MeshKit(int materialCount)
        {
            for (int i = 0; i < materialCount; i++) groups.Add(new List<CombineInstance>());
        }

        public void Add(Mesh mesh, int materialIndex, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            groups[materialIndex].Add(new CombineInstance
            {
                mesh = mesh,
                transform = Matrix4x4.TRS(position, rotation, scale)
            });
        }

        public void Add(Mesh mesh, int materialIndex, Matrix4x4 matrix)
        {
            groups[materialIndex].Add(new CombineInstance { mesh = mesh, transform = matrix });
        }

        /// <summary>Una submalla por material (en el mismo orden que el array de materiales).</summary>
        public Mesh Build(string name)
        {
            var parts = new List<CombineInstance>();
            foreach (var g in groups)
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                if (g.Count > 0) m.CombineMeshes(g.ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }
            var result = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            result.CombineMeshes(parts.ToArray(), false, false);
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            result.RecalculateBounds();
            return result;
        }

        // ---------------------------------------------------------------- Primitivas

        private static readonly Dictionary<PrimitiveType, Mesh> primitiveCache = new Dictionary<PrimitiveType, Mesh>();

        public static Mesh Primitive(PrimitiveType type)
        {
            if (primitiveCache.TryGetValue(type, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            primitiveCache[type] = m;
            return m;
        }

        public static Mesh Cube => Primitive(PrimitiveType.Cube);
        public static Mesh Cylinder => Primitive(PrimitiveType.Cylinder);
        public static Mesh Sphere => Primitive(PrimitiveType.Sphere);

        /// <summary>Cono/tronco de cono con base en y=0 y punta en y=1, radio 0.5 (como el cilindro de Unity escalado).</summary>
        public static Mesh Cone(int segments, float topRadius = 0f, string name = "Cone")
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float r0 = 0.5f, r1 = topRadius * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, 0f, Mathf.Sin(a0) * r0);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0, 0f, Mathf.Sin(a1) * r0);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, 1f, Mathf.Sin(a0) * r1);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, 1f, Mathf.Sin(a1) * r1);
                AddQuad(verts, tris, b0, t0, t1, b1);
                // Base.
                AddTri(verts, tris, Vector3.zero, b0, b1);
                if (r1 > 0f) AddTri(verts, tris, new Vector3(0f, 1f, 0f), t1, t0);
            }
            return Finish(name, verts, tris);
        }

        /// <summary>Pirámide de base cuadrada 1x1 con punta en y=1 (techos de paja).</summary>
        public static Mesh Pyramid(string name = "Pyramid")
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 top = new Vector3(0f, 1f, 0f);
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f), b = new Vector3(0.5f, 0f, -0.5f),
                c = new Vector3(0.5f, 0f, 0.5f), d = new Vector3(-0.5f, 0f, 0.5f);
            AddTri(verts, tris, a, top, b);
            AddTri(verts, tris, b, top, c);
            AddTri(verts, tris, c, top, d);
            AddTri(verts, tris, d, top, a);
            AddTri(verts, tris, a, b, c);
            AddTri(verts, tris, a, c, d);
            return Finish(name, verts, tris);
        }

        /// <summary>Prisma triangular (techo a dos aguas) de 1x1x1, cumbrera en y=1 a lo largo de Z.</summary>
        public static Mesh Gable(string name = "Gable")
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 l0 = new Vector3(-0.5f, 0f, -0.5f), r0 = new Vector3(0.5f, 0f, -0.5f), t0 = new Vector3(0f, 1f, -0.5f);
            Vector3 l1 = new Vector3(-0.5f, 0f, 0.5f), r1 = new Vector3(0.5f, 0f, 0.5f), t1 = new Vector3(0f, 1f, 0.5f);
            AddTri(verts, tris, l0, t0, r0);
            AddTri(verts, tris, r1, t1, l1);
            AddQuad(verts, tris, l1, t1, t0, l0);
            AddQuad(verts, tris, r0, t0, t1, r1);
            AddQuad(verts, tris, l0, r0, r1, l1);
            return Finish(name, verts, tris);
        }

        /// <summary>Esfera low-poly (icosaedro subdividido) deformada con ruido: copas y rocas.</summary>
        public static Mesh Blob(int seed, float noise, int subdivisions = 1, string name = "Blob")
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;

            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(v, cache, a, b), bc = Mid(v, cache, b, c), ca = Mid(v, cache, c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }

            var rnd = new System.Random(seed);
            float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 p = v[i];
                float n = LFEditorUtil.Fbm(p.x * 1.7f + ox + p.z, p.y * 1.7f + oy + p.z * 0.5f, 2) - 0.5f;
                v[i] = p * (0.5f + n * noise);
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < f.Count; i += 3) AddTri(verts, tris, v[f[i]], v[f[i + 2]], v[f[i + 1]]);
            return Finish(name, verts, tris);
        }

        private static int Mid(List<Vector3> v, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
            if (cache.TryGetValue(key, out int idx)) return idx;
            v.Add(((v[a] + v[b]) * 0.5f).normalized);
            cache[key] = v.Count - 1;
            return v.Count - 1;
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddTri(verts, tris, a, b, c);
            AddTri(verts, tris, a, c, d);
        }

        private static Mesh Finish(string name, List<Vector3> verts, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            var uv = new Vector2[verts.Count];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(verts[i].x + verts[i].z, verts[i].y);
            m.uv = uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Cinta (ribbon) sobre una polilínea 3D: superficie de ríos y senderos.</summary>
        public static Mesh Ribbon(IList<Vector3> center, IList<float> halfWidths, string name)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float v = 0f;
            for (int i = 0; i < center.Count; i++)
            {
                Vector3 fwd = i < center.Count - 1 ? center[i + 1] - center[i] : center[i] - center[i - 1];
                fwd.y = 0f;
                Vector3 right = Vector3.Cross(Vector3.up, fwd.normalized);
                verts.Add(center[i] - right * halfWidths[i]);
                verts.Add(center[i] + right * halfWidths[i]);
                if (i > 0) v += Vector3.Distance(center[i], center[i - 1]) / (halfWidths[i] * 2f);
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
                if (i == 0) continue;
                int b = verts.Count - 4;
                tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Disco elíptico plano (superficie del lago y del mar).</summary>
        public static Mesh Disc(float radiusX, float radiusZ, int segments, string name)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts.Add(new Vector3(Mathf.Cos(a) * radiusX, 0f, Mathf.Sin(a) * radiusZ));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                if (i > 0) tris.AddRange(new[] { 0, i + 1, i });
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
