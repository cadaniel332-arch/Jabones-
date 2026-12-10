// Réplica simplificada de Mathf/Vector2 de Unity para ejecutar IslandLayout.cs en .NET.
// Mathf.PerlinNoise se aproxima con ruido Perlin propio: el relieve es equivalente, no idéntico, al de Unity.
using System;
namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator *(float d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && v == this;
        public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-6f ? this / m : new Vector2(0, 0); } }
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
    }
    public static class Mathf
    {
        public const float PI = MathF.PI, Rad2Deg = 180f / MathF.PI, Deg2Rad = MathF.PI / 180f;
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Abs(float f) => MathF.Abs(f);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Min(params float[] v) { float m = v[0]; foreach (var x in v) m = MathF.Min(m, x); return m; }
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Atan(float f) => MathF.Atan(f);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
        public static int RoundToInt(float f) => (int)MathF.Round(f);
        static readonly int[] p = Build();
        static int[] Build() { var r = new System.Random(0); var a = new int[256]; for (int i = 0; i < 256; i++) a[i] = i; for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } var q = new int[512]; for (int i = 0; i < 512; i++) q[i] = a[i & 255]; return q; }
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        static float Grad(int h, float x, float y) { switch (h & 7) { case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y; case 4: return x; case 5: return -x; case 6: return y; default: return -y; } }
        public static float PerlinNoise(float x, float y)
        {
            int X = (int)MathF.Floor(x) & 255, Y = (int)MathF.Floor(y) & 255;
            x -= MathF.Floor(x); y -= MathF.Floor(y);
            float u = Fade(x), v = Fade(y);
            int a = p[X] + Y, b = p[X + 1] + Y;
            float n = Lerp(Lerp(Grad(p[a], x, y), Grad(p[b], x - 1, y), u), Lerp(Grad(p[a + 1], x, y - 1), Grad(p[b + 1], x - 1, y - 1), u), v);
            return Clamp01(n * 0.7f + 0.5f);
        }
    }
}
namespace LastFrontier.World { public enum POIType { Landmark, Volcano, Lake, River, Forest, Settlement, Ruins, Cave, Waterfall, Camp } }
namespace LastFrontier.EditorTools
{
    using UnityEngine;
    public static class LFEditorUtil
    {
        public static float Fbm(float x, float y, int octaves, float lacunarity = 2f, float gain = 0.5f)
        { float sum = 0f, amp = 1f, norm = 0f; for (int i = 0; i < octaves; i++) { sum += Mathf.PerlinNoise(x + i * 17.31f, y + i * 9.73f) * amp; norm += amp; amp *= gain; x *= lacunarity; y *= lacunarity; } return sum / norm; }
        public static float Ridged(float x, float y, int octaves)
        { float sum = 0f, amp = 1f, norm = 0f; for (int i = 0; i < octaves; i++) { float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x + i * 31.7f, y + i * 11.1f) * 2f - 1f); sum += n * n * amp; norm += amp; amp *= 0.5f; x *= 2f; y *= 2f; } return sum / norm; }
        public static float SmoothStep01(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
    }
}
