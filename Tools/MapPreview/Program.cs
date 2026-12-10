using System;
using System.Collections.Generic;
using System.IO;
using LastFrontier.EditorTools;
using UnityEngine;

// Réplica de IslandBuilder (relieve, ríos, senderos, mapa) para validar el diseño fuera de Unity.
static class Program
{
    const int Res = IslandLayout.HeightmapResolution;
    const float Cell = IslandLayout.TerrainSize / (Res - 1);
    static float[,] H = new float[Res, Res], trail = new float[Res, Res], rdist = new float[Res, Res], rsurf = new float[Res, Res], rhalf = new float[Res, Res];

    static float G(float x, float z)
    {
        float fx = (x - IslandLayout.WorldMin.x) / Cell, fz = (z - IslandLayout.WorldMin.y) / Cell;
        int ix = Mathf.Clamp(Mathf.FloorToInt(fx), 0, Res - 2), iz = Mathf.Clamp(Mathf.FloorToInt(fz), 0, Res - 2);
        float tx = Mathf.Clamp01(fx - ix), tz = Mathf.Clamp01(fz - iz);
        return Mathf.Lerp(Mathf.Lerp(H[iz, ix], H[iz, ix + 1], tx), Mathf.Lerp(H[iz + 1, ix], H[iz + 1, ix + 1], tx), tz);
    }
    static float S(float[,] g, float x, float z) => g[Mathf.Clamp(Mathf.RoundToInt((z - IslandLayout.WorldMin.y) / Cell), 0, Res - 1), Mathf.Clamp(Mathf.RoundToInt((x - IslandLayout.WorldMin.x) / Cell), 0, Res - 1)];
    static float Slope(float x, float z) { float dx = G(x + 2, z) - G(x - 2, z), dz = G(x, z + 2) - G(x, z - 2); return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) / 4f) * Mathf.Rad2Deg; }

    delegate void V(int ix, int iz, float d, float t);
    static void Stamp(Vector2 a, Vector2 b, float m, V v)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt((Math.Min(a.x, b.x) - m - IslandLayout.WorldMin.x) / Cell), 0, Res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((Math.Max(a.x, b.x) + m - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((Math.Min(a.y, b.y) - m - IslandLayout.WorldMin.y) / Cell), 0, Res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((Math.Max(a.y, b.y) + m - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
        for (int iz = z0; iz <= z1; iz++) for (int ix = x0; ix <= x1; ix++)
        { var p = new Vector2(IslandLayout.WorldMin.x + ix * Cell, IslandLayout.WorldMin.y + iz * Cell); float d = IslandLayout.DistanceToSegment(p, a, b, out float t); if (d <= m) v(ix, iz, d, t); }
    }

    static void Main(string[] args)
    {
        for (int iz = 0; iz < Res; iz++) for (int ix = 0; ix < Res; ix++)
        { H[iz, ix] = IslandLayout.ShapedHeight(IslandLayout.WorldMin.x + ix * Cell, IslandLayout.WorldMin.y + iz * Cell); trail[iz, ix] = rdist[iz, ix] = float.MaxValue; }

        var rivers = IslandLayout.CreateRivers();
        foreach (var r in rivers)
        {
            r.Samples = IslandLayout.Resample(r.Points, 3f); r.Surface = new List<float>(); float cur = float.MaxValue;
            for (int i = 0; i < r.Samples.Count; i++)
            {
                var p = r.Samples[i];
                float bank = Mathf.Min(G(p.x, p.y), G(p.x + 3, p.y), G(p.x - 3, p.y), Mathf.Min(G(p.x, p.y + 3), G(p.x, p.y - 3)));
                float s = bank - 0.9f; if (i == 0 && r.StartsAtLake) s = IslandLayout.LakeLevel - 0.15f;
                cur = Mathf.Min(cur, s); if (r.EndsAtLake) cur = Mathf.Max(cur, IslandLayout.LakeLevel - 0.1f); cur = Mathf.Max(cur, IslandLayout.SeaLevel - 0.2f);
                r.Surface.Add(cur);
            }
            for (int i = 0; i < r.Samples.Count - 1; i++) { int ii = i; Stamp(r.Samples[i], r.Samples[i + 1], r.HalfWidth + 8f, (ix, iz, d, t) => { if (d >= rdist[iz, ix]) return; rdist[iz, ix] = d; rsurf[iz, ix] = Mathf.Lerp(r.Surface[ii], r.Surface[ii + 1], t); rhalf[iz, ix] = r.HalfWidth; }); }
        }
        for (int iz = 0; iz < Res; iz++) for (int ix = 0; ix < Res; ix++)
        {
            float d = rdist[iz, ix]; if (d == float.MaxValue) continue; float half = rhalf[iz, ix], s = rsurf[iz, ix], depth = half > 4f ? 1.3f : 0.9f;
            float target = d < half ? s - depth * (1f - (d / half) * (d / half)) - 0.15f : s + 0.2f + (d - half) * 0.7f;
            H[iz, ix] = Math.Min(H[iz, ix], target);
        }
        var trails = new List<List<Vector2>>();
        foreach (var t in IslandLayout.Trails) { var line = IslandLayout.Resample(t, 4f); trails.Add(line); for (int i = 0; i < line.Count - 1; i++) Stamp(line[i], line[i + 1], 6f, (ix, iz, d, _) => { if (d < trail[iz, ix]) trail[iz, ix] = d; }); }

        // ---------------- Comprobaciones
        float maxH = float.MinValue, minH = float.MaxValue; for (int iz = 0; iz < Res; iz++) for (int ix = 0; ix < Res; ix++) { maxH = Math.Max(maxH, H[iz, ix]); minH = Math.Min(minH, H[iz, ix]); }
        float terrainMax = IslandLayout.TerrainBaseY + IslandLayout.TerrainHeight;
        Console.WriteLine($"Altura mín {minH:0.0} / máx {maxH:0.0} (rango del terreno {IslandLayout.TerrainBaseY}..{terrainMax}) -> {(maxH <= terrainMax && minH >= IslandLayout.TerrainBaseY ? "OK" : "FUERA DE RANGO")}");
        Console.WriteLine($"Spawn: suelo {G(IslandLayout.Spawn.x, IslandLayout.Spawn.y):0.0} m, pendiente {Slope(IslandLayout.Spawn.x, IslandLayout.Spawn.y):0.0}°, río a {S(rdist, IslandLayout.Spawn.x, IslandLayout.Spawn.y):0.0} m, lago métrica {IslandLayout.LakeMetric(IslandLayout.Spawn.x, IslandLayout.Spawn.y):0.00}");
        foreach (var p in IslandLayout.Pois) Console.WriteLine($"  POI {p.Name,-22} suelo {G(p.Position.x, p.Position.y),6:0.0} m  pendiente {Slope(p.Position.x, p.Position.y),4:0}°");
        foreach (var z in IslandLayout.FlatZones) Console.WriteLine($"  Zona plana ({z.Center.x},{z.Center.y}) r{z.Radius}: suelo {G(z.Center.x, z.Center.y):0.0}, pendiente máx {MaxSlope(z.Center, z.Radius * 0.5f):0.0}°");
        float rimMin = float.MaxValue; for (int a = 0; a < 360; a++) { float r = a * MathF.PI / 180f; for (float k = 1.02f; k < 1.15f; k += 0.03f) { float x = IslandLayout.Lake.x + MathF.Cos(r) * IslandLayout.LakeRadiusX * k, z = IslandLayout.Lake.y + MathF.Sin(r) * IslandLayout.LakeRadiusZ * k; if (IslandLayout.LakeMetric(x, z) < 1.0f) continue; if (S(rdist, x, z) < 12f) continue; rimMin = Math.Min(rimMin, G(x, z)); } }
        Console.WriteLine($"Orilla del lago (fuera de ríos): mínimo {rimMin:0.00} m vs nivel {IslandLayout.LakeLevel} -> {(rimMin > IslandLayout.LakeLevel ? "OK" : "EL AGUA SE DESBORDA")}");
        Console.WriteLine($"Profundidad del lago en el centro: {IslandLayout.LakeLevel - G(IslandLayout.Lake.x + 30, IslandLayout.Lake.y + 20):0.0} m");
        foreach (var r in rivers)
        {
            float maxDrop = 0; int at = 0; for (int i = 1; i < r.Surface.Count; i++) { float d = r.Surface[i - 1] - r.Surface[i]; if (d > maxDrop) { maxDrop = d; at = i; } }
            var end = r.Samples[r.Samples.Count - 1];
            Console.WriteLine($"Río {r.Name}: superficie {r.Surface[0]:0.0} -> {r.Surface[r.Surface.Count - 1]:0.0} m, muestras {r.Samples.Count}, mayor caída {maxDrop:0.0} m en ({r.Samples[at].x:0},{r.Samples[at].y:0}); termina sobre suelo {G(end.x, end.y):0.0}");
        }
        Console.WriteLine($"Cascada: altura arriba {G(IslandLayout.WaterfallTop.x, IslandLayout.WaterfallTop.y):0.0}, abajo {G(IslandLayout.WaterfallBottom.x, IslandLayout.WaterfallBottom.y):0.0}");
        int landCells = 0; for (int iz = 0; iz < Res; iz++) for (int ix = 0; ix < Res; ix++) if (H[iz, ix] > 0) landCells++;
        Console.WriteLine($"Superficie de tierra firme: {landCells * Cell * Cell / 1e6:0.00} km²");
        int trailIssues = 0; foreach (var line in trails) foreach (var p in line) { float hh = G(p.x, p.y); if (hh < 0.3f || (IslandLayout.LakeMetric(p.x, p.y) < 0.98f && hh < IslandLayout.LakeLevel)) trailIssues++; }
        Console.WriteLine($"Puntos de sendero bajo el agua: {trailIssues}");
        for (int ti = 0; ti < trails.Count; ti++) foreach (var p in trails[ti]) { float hh = G(p.x, p.y); if (hh < 0.3f || (IslandLayout.LakeMetric(p.x, p.y) < 0.98f && hh < IslandLayout.LakeLevel)) Console.WriteLine($"   agua: sendero {ti} ({p.x:0},{p.y:0})"); if (Slope(p.x, p.y) > 40f) Console.WriteLine($"   empinado: sendero {ti} ({p.x:0},{p.y:0}) {Slope(p.x, p.y):0}°"); }
        int steepTrail = 0, total = 0; foreach (var line in trails) foreach (var p in line) { total++; if (Slope(p.x, p.y) > 40f) steepTrail++; }
        Console.WriteLine($"Puntos de sendero con pendiente > 40° (no transitables): {steepTrail}/{total}");

        Render(args.Length > 0 ? args[0] : "map.ppm", trails);
    }

    static float MaxSlope(Vector2 c, float r) { float m = 0; for (float x = -r; x <= r; x += 2) for (float z = -r; z <= r; z += 2) if (x * x + z * z <= r * r) m = Math.Max(m, Slope(c.x + x, c.y + z)); return m; }

    static void Render(string path, List<List<Vector2>> trails)
    {
        const int size = 1024; float mpp = IslandLayout.TerrainSize / size; var px = new float[size, size, 3];
        float lx = -0.6f, ly = 0.75f, lz = 0.45f; float ll = MathF.Sqrt(lx * lx + ly * ly + lz * lz); lx /= ll; ly /= ll; lz /= ll;
        var rnd = new System.Random(1234);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float wx = IslandLayout.WorldMin.x + (x + 0.5f) * mpp, wz = IslandLayout.WorldMin.y + (y + 0.5f) * mpp, h = G(wx, wz), n = LFEditorUtil.Fbm(wx * 0.05f, wz * 0.05f, 3);
            float r, g, b; float le = IslandLayout.LakeMetric(wx, wz); bool lake = le < 1.03f && h < IslandLayout.LakeLevel;
            bool river = S(rdist, wx, wz) < S(rhalf, wx, wz) + 0.8f && S(rsurf, wx, wz) > 0.2f;
            if (h < 0 && !lake) { float d = LFEditorUtil.SmoothStep01(0, 18, -h); r = L(0.2f, 0.05f, d); g = L(0.62f, 0.22f, d); b = L(0.66f, 0.34f, d); float f = LFEditorUtil.SmoothStep01(1.2f, 0.1f, -h) * 0.6f; r = L(r, 0.9f, f); g = L(g, 0.96f, f); b = L(b, 0.96f, f); }
            else if (lake) { float d = LFEditorUtil.SmoothStep01(0, 5, IslandLayout.LakeLevel - h); r = L(0.3f, 0.1f, d); g = L(0.75f, 0.42f, d); b = L(0.78f, 0.55f, d); }
            else if (river) { r = 0.22f; g = 0.6f; b = 0.72f; }
            else
            {
                float t = LFEditorUtil.SmoothStep01(10, 90, h); r = L(0.47f, 0.3f, t); g = L(0.64f, 0.47f, t); b = L(0.27f, 0.22f, t);
                float m = 0.9f + n * 0.2f; r *= m; g *= m; b *= m;
                if (h < 2.8f) { float f = LFEditorUtil.SmoothStep01(2.8f, 1.2f, h); r = L(r, 0.84f, f); g = L(g, 0.77f, f); b = L(b, 0.56f, f); }
                float sl = LFEditorUtil.SmoothStep01(33, 46, Slope(wx, wz)); r = L(r, 0.52f, sl); g = L(g, 0.49f, sl); b = L(b, 0.45f, sl);
                float hi = LFEditorUtil.SmoothStep01(115, 140, h) * 0.8f; r = L(r, 0.5f, hi); g = L(g, 0.47f, hi); b = L(b, 0.43f, hi);
                float sn = LFEditorUtil.SmoothStep01(128, 150, h + (n - 0.5f) * 14f); r = L(r, 0.94f, sn); g = L(g, 0.95f, sn); b = L(b, 0.96f, sn);
                float dv = Vector2.Distance(new Vector2(wx, wz), IslandLayout.Village);
                if (dv < 55 && dv > 18) { int c = (Mathf.FloorToInt((wx + 1000) / 9f) + Mathf.FloorToInt((wz + 1000) / 13f)) % 3; float fr = c == 0 ? 0.78f : c == 1 ? 0.55f : 0.62f, fg = c == 0 ? 0.66f : c == 1 ? 0.62f : 0.48f, fb = c == 0 ? 0.32f : c == 1 ? 0.27f : 0.3f; r = L(r, fr, 0.7f); g = L(g, fg, 0.7f); b = L(b, fb, 0.7f); }
                if (S(trail, wx, wz) < 1.6f) { r = 0.93f; g = 0.86f; b = 0.68f; }
            }
            if (!lake && h >= 0) { float hx = G(wx + 2, wz) - G(wx - 2, wz), hz = G(wx, wz + 2) - G(wx, wz - 2); float nx = -hx, ny = 4, nz = -hz, nl = MathF.Sqrt(nx * nx + ny * ny + nz * nz); float sh = Mathf.Clamp01((nx * lx + ny * ly + nz * lz) / nl); float k = 0.45f + sh * 0.75f; r *= k; g *= k; b *= k; }
            px[y, x, 0] = r; px[y, x, 1] = g; px[y, x, 2] = b;
        }
        // Árboles aproximados (misma regla de densidad que IslandBuilder.ChooseTree, sin ocupación).
        float[] rad = { 2.6f, 3.2f, 4.2f, 2.4f, 1.4f, 3.4f };
        float[][] col = { new[] { .16f, .32f, .17f }, new[] { .22f, .42f, .16f }, new[] { .25f, .5f, .17f }, new[] { .4f, .58f, .22f }, new[] { .26f, .46f, .18f }, new[] { .15f, .33f, .21f } };
        int trees = 0;
        for (float z = IslandLayout.WorldMin.y + 4; z < -IslandLayout.WorldMin.y; z += 7.5f) for (float x = IslandLayout.WorldMin.x + 4; x < -IslandLayout.WorldMin.x; x += 7.5f)
        {
            float px_ = x + ((float)rnd.NextDouble() - 0.5f) * 6.75f, pz = z + ((float)rnd.NextDouble() - 0.5f) * 6.75f; double roll = rnd.NextDouble();
            int proto = Choose(px_, pz, roll, rnd); if (proto < 0) continue; trees++;
            float cx = (px_ - IslandLayout.WorldMin.x) / mpp, cy = (pz - IslandLayout.WorldMin.y) / mpp, rr = rad[proto] / mpp;
            Disc(px, cx + rr * .35f, cy - rr * .35f, rr, new[] { .05f, .1f, .05f }, .35f); Disc(px, cx, cy, rr, col[proto], 1f); Disc(px, cx - rr * .3f, cy + rr * .3f, rr * .45f, new[] { col[proto][0] * 1.35f, col[proto][1] * 1.35f, col[proto][2] * 1.35f }, .6f);
        }
        Console.WriteLine($"Árboles (aprox.): {trees}");
        using var w = new BinaryWriter(File.Create(path)); w.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{size} {size}\n255\n"));
        for (int y = size - 1; y >= 0; y--) for (int x = 0; x < size; x++) for (int c = 0; c < 3; c++) w.Write((byte)Math.Clamp((int)(px[y, x, c] * 255), 0, 255));
    }

    static int Choose(float x, float z, double roll, System.Random rnd)
    {
        float h = G(x, z); if (h < 1.2f || h > 150f) return -1;
        if (h < 0.6f || (IslandLayout.LakeMetric(x, z) < 1.05f && h < IslandLayout.LakeLevel + 0.4f) || S(rdist, x, z) < 8f || S(trail, x, z) < 3.5f || Slope(x, z) > 36f || IslandLayout.LakeMetric(x, z) < 1.12f) return -1;
        var p = new Vector2(x, z); foreach (var zf in IslandLayout.FlatZones) if (Vector2.Distance(p, zf.Center) < zf.Radius * 0.75f) return -1;
        if (Vector2.Distance(p, IslandLayout.Spawn) < 18f) return -1;
        float fn = LFEditorUtil.Fbm(x * 0.012f + 500f, z * 0.012f + 500f, 3), cloud = LFEditorUtil.SmoothStep01(120, 60, Vector2.Distance(p, IslandLayout.CloudForest)), coast = IslandLayout.CoastMetric(x, z);
        if (cloud > 0.2f) { if (roll > 0.85f * cloud) return -1; return rnd.NextDouble() < 0.8 ? 5 : 4; }
        if (h < 7f && coast > 0.8f) return roll > 0.28 ? -1 : 3;
        float density = Mathf.Clamp01((fn - 0.22f) * 2.4f); if (h > 110f) density *= 0.35f; if (roll > density * 0.9f + 0.05f) return -1;
        double k = rnd.NextDouble(); if (k < 0.16) return 4; if (h > 70) return k < 0.8 ? 0 : 1; if (h > 40) return k < 0.45 ? 0 : 1; return k < 0.65 ? 2 : 1;
    }
    static float L(float a, float b, float t) => a + (b - a) * Mathf.Clamp01(t);
    static void Disc(float[,,] px, float cx, float cy, float r, float[] c, float alpha)
    {
        int n = px.GetLength(0);
        for (int y = Math.Max(0, (int)(cy - r - 1)); y <= Math.Min(n - 1, (int)(cy + r + 1)); y++) for (int x = Math.Max(0, (int)(cx - r - 1)); x <= Math.Min(n - 1, (int)(cx + r + 1)); x++)
        { float d = MathF.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy)); float a = Mathf.Clamp01(r - d) * alpha; if (a <= 0) continue; for (int k = 0; k < 3; k++) px[y, x, k] = L(px[y, x, k], c[k], a); }
    }
}
