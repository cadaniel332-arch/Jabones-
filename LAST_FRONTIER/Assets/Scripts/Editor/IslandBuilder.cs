using System.Collections.Generic;
using LastFrontier.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Genera la isla "Tierra Verde": terreno, texturizado, ríos, lago, mar, vegetación, rocas,
    /// recursos, puntos de interés, zonas de niebla y la textura del mapa.
    /// </summary>
    public class IslandBuilder
    {
        private const int Res = IslandLayout.HeightmapResolution;
        private const float Cell = IslandLayout.TerrainSize / (Res - 1);

        private readonly ArtFactory art;
        private readonly float[,] heights = new float[Res, Res]; // [z, x] en metros (Y mundial)
        private readonly float[,] trailDist = new float[Res, Res];
        private readonly float[,] riverDist = new float[Res, Res];
        private readonly float[,] riverSurf = new float[Res, Res];
        private readonly float[,] riverHalf = new float[Res, Res];
        private IslandLayout.RiverDef[] rivers;
        private readonly List<List<Vector2>> trails = new List<List<Vector2>>();
        private readonly List<(Vector2 pos, int proto)> treePositions = new List<(Vector2, int)>();
        private readonly List<Vector3> occupied = new List<Vector3>(); // (x, z, radio) de objetos colocados

        public Terrain Terrain { get; private set; }
        public Texture2D MapTexture { get; private set; }
        public IReadOnlyList<IslandLayout.RiverDef> Rivers => rivers;
        public IReadOnlyList<List<Vector2>> TrailLines => trails;

        public IslandBuilder(ArtFactory art)
        {
            this.art = art;
        }

        // =================================================================== Consulta de altura

        public float GroundY(float x, float z)
        {
            float fx = (x - IslandLayout.WorldMin.x) / Cell, fz = (z - IslandLayout.WorldMin.y) / Cell;
            int ix = Mathf.Clamp(Mathf.FloorToInt(fx), 0, Res - 2), iz = Mathf.Clamp(Mathf.FloorToInt(fz), 0, Res - 2);
            float tx = Mathf.Clamp01(fx - ix), tz = Mathf.Clamp01(fz - iz);
            float a = Mathf.Lerp(heights[iz, ix], heights[iz, ix + 1], tx);
            float b = Mathf.Lerp(heights[iz + 1, ix], heights[iz + 1, ix + 1], tx);
            return Mathf.Lerp(a, b, tz);
        }

        public Vector3 Ground(float x, float z) => new Vector3(x, GroundY(x, z), z);
        public Vector3 Ground(Vector2 p) => Ground(p.x, p.y);

        public float SlopeDegrees(float x, float z)
        {
            float dx = GroundY(x + 2f, z) - GroundY(x - 2f, z);
            float dz = GroundY(x, z + 2f) - GroundY(x, z - 2f);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) / 4f) * Mathf.Rad2Deg;
        }

        public float TrailDistance(float x, float z) => SampleGrid(trailDist, x, z);
        public float RiverDistance(float x, float z) => SampleGrid(riverDist, x, z);

        private static float SampleGrid(float[,] g, float x, float z)
        {
            int ix = Mathf.Clamp(Mathf.RoundToInt((x - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
            int iz = Mathf.Clamp(Mathf.RoundToInt((z - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
            return g[iz, ix];
        }

        public bool IsWater(float x, float z)
        {
            float y = GroundY(x, z);
            if (y < IslandLayout.SeaLevel + 0.6f) return true;
            if (IslandLayout.LakeMetric(x, z) < 1.05f && y < IslandLayout.LakeLevel + 0.4f) return true;
            int ix = Mathf.Clamp(Mathf.RoundToInt((x - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
            int iz = Mathf.Clamp(Mathf.RoundToInt((z - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
            return riverDist[iz, ix] < riverHalf[iz, ix] + 1.5f;
        }

        /// <summary>Reserva un círculo para que la vegetación y los recursos no se superpongan.</summary>
        public void Occupy(Vector2 p, float radius) => occupied.Add(new Vector3(p.x, p.y, radius));

        public bool IsOccupied(Vector2 p, float radius)
        {
            foreach (var o in occupied)
            {
                float r = o.z + radius;
                if ((new Vector2(o.x, o.y) - p).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        // =================================================================== Proceso completo

        public void Build(Transform environmentRoot)
        {
            EditorUtility.DisplayProgressBar("Last Frontier", "Calculando relieve...", 0.05f);
            ComputeHeights();
            EditorUtility.DisplayProgressBar("Last Frontier", "Tallando ríos y senderos...", 0.2f);
            ComputeRivers();
            ComputeTrails();
            ReserveLandmarks();
            EditorUtility.DisplayProgressBar("Last Frontier", "Creando terreno...", 0.35f);
            CreateTerrain(environmentRoot);
            EditorUtility.DisplayProgressBar("Last Frontier", "Agua...", 0.5f);
            CreateWater(environmentRoot);
        }

        /// <summary>Se ejecuta después de las estructuras para no plantar árboles dentro de ellas.</summary>
        public void Populate(Transform environmentRoot, Transform resourcesRoot, Transform poiRoot)
        {
            EditorUtility.DisplayProgressBar("Last Frontier", "Plantando vegetación...", 0.6f);
            PlantTrees();
            PaintDetails();
            EditorUtility.DisplayProgressBar("Last Frontier", "Rocas y recursos...", 0.72f);
            PlaceRocks(environmentRoot);
            PlaceResources(resourcesRoot);
            CreatePois(poiRoot);
            CreateFogZones(environmentRoot);
            EditorUtility.DisplayProgressBar("Last Frontier", "Dibujando el mapa...", 0.85f);
            MapTexture = RenderMapTexture();
            EditorUtility.SetDirty(Terrain.terrainData);
        }

        // =================================================================== Relieve

        private void ComputeHeights()
        {
            for (int iz = 0; iz < Res; iz++)
            for (int ix = 0; ix < Res; ix++)
            {
                float x = IslandLayout.WorldMin.x + ix * Cell, z = IslandLayout.WorldMin.y + iz * Cell;
                heights[iz, ix] = IslandLayout.ShapedHeight(x, z);
                trailDist[iz, ix] = float.MaxValue;
                riverDist[iz, ix] = float.MaxValue;
            }
        }

        private void ComputeRivers()
        {
            rivers = IslandLayout.CreateRivers();
            foreach (var r in rivers)
            {
                r.Samples = IslandLayout.Resample(r.Points, 3f);
                r.Surface = new List<float>();
                float current = float.MaxValue;
                for (int i = 0; i < r.Samples.Count; i++)
                {
                    Vector2 p = r.Samples[i];
                    float bank = Mathf.Min(GroundY(p.x, p.y), GroundY(p.x + 3f, p.y), GroundY(p.x - 3f, p.y),
                        Mathf.Min(GroundY(p.x, p.y + 3f), GroundY(p.x, p.y - 3f)));
                    float s = bank - 0.9f;
                    if (i == 0 && r.StartsAtLake) s = IslandLayout.LakeLevel - 0.15f;
                    current = Mathf.Min(current, s);
                    if (r.EndsAtLake) current = Mathf.Max(current, IslandLayout.LakeLevel - 0.1f);
                    current = Mathf.Max(current, IslandLayout.SeaLevel - 0.2f);
                    r.Surface.Add(current);
                }

                // Campo de distancias y tallado del cauce.
                for (int i = 0; i < r.Samples.Count - 1; i++)
                    StampSegment(r.Samples[i], r.Samples[i + 1], r.HalfWidth + 8f, (ix, iz, d, t) =>
                    {
                        if (d >= riverDist[iz, ix]) return;
                        riverDist[iz, ix] = d;
                        riverSurf[iz, ix] = Mathf.Lerp(r.Surface[i], r.Surface[i + 1], t);
                        riverHalf[iz, ix] = r.HalfWidth;
                    });
            }

            for (int iz = 0; iz < Res; iz++)
            for (int ix = 0; ix < Res; ix++)
            {
                float d = riverDist[iz, ix];
                if (d == float.MaxValue) continue;
                float half = riverHalf[iz, ix], s = riverSurf[iz, ix];
                float depth = half > 4f ? 1.3f : 0.9f;
                float target = d < half
                    ? s - depth * (1f - (d / half) * (d / half)) - 0.15f
                    : s + 0.2f + (d - half) * 0.7f;
                heights[iz, ix] = Mathf.Min(heights[iz, ix], target);
            }
        }

        private void ComputeTrails()
        {
            foreach (var t in IslandLayout.Trails)
            {
                var line = IslandLayout.Resample(t, 4f);
                trails.Add(line);
                for (int i = 0; i < line.Count - 1; i++)
                    StampSegment(line[i], line[i + 1], 6f, (ix, iz, d, _) =>
                    {
                        if (d < trailDist[iz, ix]) trailDist[iz, ix] = d;
                    });
            }

            // Suaviza ligeramente el relieve bajo los senderos para que sean transitables.
            var copy = (float[,])heights.Clone();
            for (int iz = 1; iz < Res - 1; iz++)
            for (int ix = 1; ix < Res - 1; ix++)
            {
                float d = trailDist[iz, ix];
                if (d > IslandLayout.TrailHalfWidth + 2f) continue;
                float avg = 0f;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++) avg += copy[iz + dz, ix + dx];
                avg /= 9f;
                float w = LFEditorUtil.SmoothStep01(IslandLayout.TrailHalfWidth + 2f, IslandLayout.TrailHalfWidth, d) * 0.7f;
                if (riverDist[iz, ix] > riverHalf[iz, ix] + 1f) heights[iz, ix] = Mathf.Lerp(copy[iz, ix], avg - 0.05f, w);
            }
        }

        private delegate void CellVisitor(int ix, int iz, float distance, float t);

        private static void StampSegment(Vector2 a, Vector2 b, float margin, CellVisitor visit)
        {
            float minX = Mathf.Min(a.x, b.x) - margin, maxX = Mathf.Max(a.x, b.x) + margin;
            float minZ = Mathf.Min(a.y, b.y) - margin, maxZ = Mathf.Max(a.y, b.y) + margin;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((minX - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((maxX - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((minZ - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((maxZ - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
            for (int iz = z0; iz <= z1; iz++)
            for (int ix = x0; ix <= x1; ix++)
            {
                Vector2 p = new Vector2(IslandLayout.WorldMin.x + ix * Cell, IslandLayout.WorldMin.y + iz * Cell);
                float d = IslandLayout.DistanceToSegment(p, a, b, out float t);
                if (d <= margin) visit(ix, iz, d, t);
            }
        }

        private void ReserveLandmarks()
        {
            foreach (var z in IslandLayout.FlatZones) Occupy(z.Center, z.Radius * 0.75f);
            Occupy(IslandLayout.WaterfallBottom, 14f);
            Occupy(IslandLayout.CaveHill, 22f);
        }

        // =================================================================== Terreno

        private void CreateTerrain(Transform parent)
        {
            var data = new TerrainData { name = "TD_TierraVerde" };
            data.heightmapResolution = Res;
            data.size = new Vector3(IslandLayout.TerrainSize, IslandLayout.TerrainHeight, IslandLayout.TerrainSize);
            data.alphamapResolution = 512;
            data.baseMapResolution = 512;
            data.SetDetailResolution(512, 32);

            var normalized = new float[Res, Res];
            for (int iz = 0; iz < Res; iz++)
            for (int ix = 0; ix < Res; ix++)
                normalized[iz, ix] = Mathf.Clamp01((heights[iz, ix] - IslandLayout.TerrainBaseY) / IslandLayout.TerrainHeight);
            data.SetHeights(0, 0, normalized);

            // Capas: 0 hierba, 1 tierra/arena, 2 roca, 3 ceniza/nieve volcánica.
            data.terrainLayers = new[]
            {
                Layer("TL_Grass", art.GrassTex, 8f, 0.05f),
                Layer("TL_Dirt", art.DirtTex, 6f, 0.05f),
                Layer("TL_Rock", art.RockTex, 10f, 0.1f),
                Layer("TL_SnowAsh", art.SnowTex, 12f, 0.2f)
            };
            PaintSplat(data);

            // Prototipos de árboles y detalles.
            data.treePrototypes = new[]
            {
                new TreePrototype { prefab = art.Pine },
                new TreePrototype { prefab = art.Oak },
                new TreePrototype { prefab = art.Tropical },
                new TreePrototype { prefab = art.Palm },
                new TreePrototype { prefab = art.Bush },
                new TreePrototype { prefab = art.CloudTree }
            };
            data.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    prototypeTexture = art.GrassBladeTex,
                    renderMode = DetailRenderMode.GrassBillboard,
                    minWidth = 0.5f, maxWidth = 0.9f, minHeight = 0.35f, maxHeight = 0.75f,
                    healthyColor = new Color(0.62f, 0.78f, 0.4f), dryColor = new Color(0.72f, 0.7f, 0.42f),
                    noiseSpread = 0.3f
                }
            };

            data = LFEditorUtil.SaveAsset(data, $"{LFEditorUtil.GeneratedEnvironment}/TD_TierraVerde.asset");

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(IslandLayout.WorldMin.x, IslandLayout.TerrainBaseY, IslandLayout.WorldMin.y);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

            Terrain = go.GetComponent<Terrain>();
            Terrain.heightmapPixelError = 8f;
            Terrain.basemapDistance = 250f;
            Terrain.treeDistance = 260f;
            Terrain.treeBillboardDistance = 400f;
            Terrain.treeMaximumFullLODCount = 400;
            Terrain.detailObjectDistance = 55f;
            Terrain.detailObjectDensity = 0.8f;
            Terrain.drawInstanced = true;
            Terrain.shadowCastingMode = ShadowCastingMode.On;

            Shader terrainShader = LFEditorUtil.IsURP ? Shader.Find("Universal Render Pipeline/Terrain/Lit") : null;
            if (terrainShader != null)
            {
                var mat = new Material(terrainShader) { name = "M_Terrain" };
                Terrain.materialTemplate = LFEditorUtil.SaveAsset(mat, $"{LFEditorUtil.GeneratedMaterials}/M_Terrain.mat");
            }
        }

        private static TerrainLayer Layer(string name, Texture2D tex, float tile, float smoothness)
        {
            var layer = new TerrainLayer
            {
                name = name,
                diffuseTexture = tex,
                tileSize = new Vector2(tile, tile),
                smoothness = smoothness,
                metallic = 0f
            };
            return LFEditorUtil.SaveAsset(layer, $"{LFEditorUtil.GeneratedEnvironment}/{name}.terrainlayer");
        }

        private void PaintSplat(TerrainData data)
        {
            int res = data.alphamapResolution;
            var maps = new float[res, res, 4];
            float step = IslandLayout.TerrainSize / res;
            for (int az = 0; az < res; az++)
            for (int ax = 0; ax < res; ax++)
            {
                float x = IslandLayout.WorldMin.x + (ax + 0.5f) * step, z = IslandLayout.WorldMin.y + (az + 0.5f) * step;
                float h = GroundY(x, z);
                float slope = SlopeDegrees(x, z);
                float n = LFEditorUtil.Fbm(x * 0.03f, z * 0.03f, 3);

                float rock = LFEditorUtil.SmoothStep01(33f, 45f, slope + (n - 0.5f) * 8f);
                float snow = LFEditorUtil.SmoothStep01(128f, 150f, h + (n - 0.5f) * 14f);
                float dirt = 0f;
                if (h < 3f) dirt = Mathf.Max(dirt, LFEditorUtil.SmoothStep01(3f, 1.5f, h)); // playa
                float td = TrailDistance(x, z);
                dirt = Mathf.Max(dirt, LFEditorUtil.SmoothStep01(IslandLayout.TrailHalfWidth + 1.2f, IslandLayout.TrailHalfWidth * 0.5f, td + (n - 0.5f) * 1.5f));
                float rd = RiverDistance(x, z);
                dirt = Mathf.Max(dirt, LFEditorUtil.SmoothStep01(9f, 4f, rd) * 0.8f);
                float le = IslandLayout.LakeMetric(x, z);
                if (le < 1.12f) dirt = Mathf.Max(dirt, LFEditorUtil.SmoothStep01(1.12f, 1.0f, le) * 0.85f);
                foreach (var zone in IslandLayout.FlatZones)
                {
                    float d = Vector2.Distance(new Vector2(x, z), zone.Center);
                    dirt = Mathf.Max(dirt, LFEditorUtil.SmoothStep01(zone.Radius * 0.7f, zone.Radius * 0.2f, d) * (0.35f + n * 0.4f));
                }
                if (h > 115f) rock = Mathf.Max(rock, LFEditorUtil.SmoothStep01(115f, 140f, h) * 0.8f);

                float wSnow = snow;
                float wRock = rock * (1f - wSnow);
                float wDirt = dirt * (1f - wSnow) * (1f - wRock);
                float wGrass = Mathf.Max(0f, 1f - wSnow - wRock - wDirt);
                maps[az, ax, 0] = wGrass;
                maps[az, ax, 1] = wDirt;
                maps[az, ax, 2] = wRock;
                maps[az, ax, 3] = wSnow;
            }
            data.SetAlphamaps(0, 0, maps);
        }

        // =================================================================== Agua

        private void CreateWater(Transform parent)
        {
            var waterRoot = new GameObject("Water").transform;
            waterRoot.SetParent(parent, false);

            // Mar.
            Mesh seaMesh = LFEditorUtil.SaveAsset(MeshKit.Disc(2600f, 2600f, 48, "SeaDisc"), $"{LFEditorUtil.GeneratedMeshes}/SeaDisc.asset");
            var sea = MeshObject("Sea", waterRoot, seaMesh, art.Sea, new Vector3(0f, IslandLayout.SeaLevel, 0f), false);
            AddWaterVolume(sea, IslandLayout.SeaLevel, new Vector3(5200f, 40f, 5200f), "El mar es demasiado peligroso. Vuelves a la orilla.");

            // Lago Esperanza.
            Mesh lakeMesh = LFEditorUtil.SaveAsset(MeshKit.Disc(IslandLayout.LakeRadiusX * 1.35f, IslandLayout.LakeRadiusZ * 1.35f, 64, "LakeDisc"),
                $"{LFEditorUtil.GeneratedMeshes}/LakeDisc.asset");
            var lake = MeshObject("Lago_Esperanza", waterRoot,
                lakeMesh, art.Lake, new Vector3(IslandLayout.Lake.x, IslandLayout.LakeLevel, IslandLayout.Lake.y), false);
            AddWaterVolume(lake, IslandLayout.LakeLevel,
                new Vector3(IslandLayout.LakeRadiusX * 2.1f, 14f, IslandLayout.LakeRadiusZ * 2.1f), "El lago es muy profundo aquí. Vuelves a la orilla.");

            // Ríos (y espuma en tramos con mucha pendiente: la cascada).
            foreach (var r in rivers)
            {
                var pts = new List<Vector3>();
                var widths = new List<float>();
                for (int i = 0; i < r.Samples.Count; i++)
                {
                    pts.Add(new Vector3(r.Samples[i].x, r.Surface[i], r.Samples[i].y));
                    widths.Add(r.HalfWidth + 1.2f);
                }
                Mesh m = LFEditorUtil.SaveAsset(MeshKit.Ribbon(pts, widths, r.Name), $"{LFEditorUtil.GeneratedMeshes}/{r.Name}.asset");
                MeshObject(r.Name, waterRoot, m, art.River, Vector3.zero, false);

                var foamPts = new List<Vector3>();
                var foamW = new List<float>();
                for (int i = 1; i < pts.Count; i++)
                {
                    float drop = pts[i - 1].y - pts[i].y;
                    bool steep = drop > 1.2f;
                    if (steep)
                    {
                        if (foamPts.Count == 0) { foamPts.Add(pts[i - 1] + Vector3.up * 0.05f); foamW.Add(r.HalfWidth + 0.5f); }
                        foamPts.Add(pts[i] + Vector3.up * 0.05f);
                        foamW.Add(r.HalfWidth + 0.5f);
                    }
                    if ((!steep || i == pts.Count - 1) && foamPts.Count >= 2)
                    {
                        Mesh fm = LFEditorUtil.SaveAsset(MeshKit.Ribbon(foamPts, foamW, r.Name + "_Foam" + i),
                            $"{LFEditorUtil.GeneratedMeshes}/{r.Name}_Foam{i}.asset");
                        MeshObject(r.Name + "_Cascada", waterRoot, fm, art.Foam, Vector3.zero, false);
                        foamPts = new List<Vector3>();
                        foamW = new List<float>();
                    }
                    else if (!steep) { foamPts.Clear(); foamW.Clear(); }
                }
            }

            // Bruma de la cascada.
            Vector3 mistPos = Ground(IslandLayout.WaterfallBottom) + Vector3.up * 0.5f;
            CreateParticles("Bruma_Cascada", waterRoot, mistPos, art.Smoke, new Color(0.95f, 0.98f, 1f, 0.35f), 2.5f, 3f, 1.5f, 6f, 25f);
        }

        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static void AddWaterVolume(GameObject water, float surface, Vector3 size, string message)
        {
            var volume = new GameObject("WaterVolume");
            volume.transform.SetParent(water.transform, false);
            volume.layer = 2; // Ignore Raycast
            var box = volume.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = new Vector3(0f, -size.y * 0.5f, 0f);
            volume.AddComponent<WaterVolume>().EditorSetup(surface, message);
        }

        public static ParticleSystem CreateParticles(string name, Transform parent, Vector3 position, Material mat, Color color,
            float startSize, float lifetime, float speed, float radius, float rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize * 1.4f);
            main.startColor = color;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = radius;
            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // =================================================================== Vegetación

        private void PlantTrees()
        {
            var data = Terrain.terrainData;
            var rnd = new System.Random(1234);
            var instances = new List<TreeInstance>();
            const float spacing = 7.5f;

            for (float z = IslandLayout.WorldMin.y + 4f; z < -IslandLayout.WorldMin.y; z += spacing)
            for (float x = IslandLayout.WorldMin.x + 4f; x < -IslandLayout.WorldMin.x; x += spacing)
            {
                float px = x + ((float)rnd.NextDouble() - 0.5f) * spacing * 0.9f;
                float pz = z + ((float)rnd.NextDouble() - 0.5f) * spacing * 0.9f;
                double roll = rnd.NextDouble();
                if (!ChooseTree(px, pz, roll, rnd, out int proto)) continue;

                float y = GroundY(px, pz);
                float scale = 0.75f + (float)rnd.NextDouble() * 0.55f;
                if (proto == 4) scale *= 0.9f;
                instances.Add(new TreeInstance
                {
                    prototypeIndex = proto,
                    position = new Vector3((px - IslandLayout.WorldMin.x) / IslandLayout.TerrainSize,
                        (y - IslandLayout.TerrainBaseY) / IslandLayout.TerrainHeight,
                        (pz - IslandLayout.WorldMin.y) / IslandLayout.TerrainSize),
                    widthScale = scale * (0.9f + (float)rnd.NextDouble() * 0.2f),
                    heightScale = scale,
                    rotation = (float)rnd.NextDouble() * Mathf.PI * 2f,
                    color = Color.Lerp(Color.white, new Color(0.85f, 0.9f, 0.8f), (float)rnd.NextDouble()),
                    lightmapColor = Color.white
                });
                treePositions.Add((new Vector2(px, pz), proto));
            }

            data.SetTreeInstances(instances.ToArray(), true);
            Debug.Log($"[Last Frontier] Árboles y arbustos plantados: {instances.Count}");
        }

        private bool ChooseTree(float x, float z, double roll, System.Random rnd, out int proto)
        {
            proto = -1;
            float h = GroundY(x, z);
            if (h < 1.2f || h > 150f) return false;
            if (IsWater(x, z)) return false;
            if (RiverDistance(x, z) < 8f) return false;
            if (TrailDistance(x, z) < 3.5f) return false;
            if (SlopeDegrees(x, z) > 36f) return false;
            if (IslandLayout.LakeMetric(x, z) < 1.12f) return false;
            Vector2 p = new Vector2(x, z);
            if (IsOccupied(p, 2.5f)) return false;
            if (Vector2.Distance(p, IslandLayout.Spawn) < 18f) return false;

            float forestNoise = LFEditorUtil.Fbm(x * 0.012f + 500f, z * 0.012f + 500f, 3);
            float cloud = LFEditorUtil.SmoothStep01(120f, 60f, Vector2.Distance(p, IslandLayout.CloudForest));
            float coast = IslandLayout.CoastMetric(x, z);

            if (cloud > 0.2f)
            {
                if (roll > 0.85f * cloud) return false;
                proto = rnd.NextDouble() < 0.8 ? 5 : 4;
                return true;
            }
            if (h < 7f && coast > 0.8f)
            {
                if (roll > 0.28f) return false;
                proto = 3;
                return true;
            }

            float density = Mathf.Clamp01((forestNoise - 0.22f) * 2.4f);
            if (h > 110f) density *= 0.35f;
            if (roll > density * 0.9f + 0.05f) return false;

            double kind = rnd.NextDouble();
            if (kind < 0.16) { proto = 4; return true; }
            if (h > 70f) proto = kind < 0.8 ? 0 : 1;
            else if (h > 40f) proto = kind < 0.45 ? 0 : 1;
            else proto = kind < 0.65 ? 2 : 1;
            return true;
        }

        private void PaintDetails()
        {
            var data = Terrain.terrainData;
            int res = data.detailResolution;
            var map = new int[res, res];
            float step = IslandLayout.TerrainSize / res;
            var rnd = new System.Random(77);
            for (int dz = 0; dz < res; dz++)
            for (int dx = 0; dx < res; dx++)
            {
                float x = IslandLayout.WorldMin.x + (dx + 0.5f) * step, z = IslandLayout.WorldMin.y + (dz + 0.5f) * step;
                float h = GroundY(x, z);
                if (h < 2.5f || h > 115f || IsWater(x, z) || TrailDistance(x, z) < 2f) continue;
                if (SlopeDegrees(x, z) > 30f || IslandLayout.LakeMetric(x, z) < 1.08f) continue;
                float n = LFEditorUtil.Fbm(x * 0.05f, z * 0.05f, 2);
                int count = Mathf.FloorToInt(n * 4.5f - 0.8f + (float)rnd.NextDouble());
                map[dz, dx] = Mathf.Clamp(count, 0, 4);
            }
            data.SetDetailLayer(0, 0, 0, map);
        }

        // =================================================================== Rocas

        private void PlaceRocks(Transform parent)
        {
            var root = new GameObject("Rocks").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(99);
            int placed = 0;

            void Rock(Vector2 p, float size, Material mat)
            {
                Vector3 g = Ground(p);
                var go = new GameObject("Rock");
                go.transform.SetParent(root, false);
                go.transform.position = g - Vector3.up * size * 0.25f;
                go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 20f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 20f);
                go.transform.localScale = new Vector3(size * (0.8f + (float)rnd.NextDouble() * 0.6f), size * (0.6f + (float)rnd.NextDouble() * 0.4f), size);
                Mesh m = art.RockMeshes[rnd.Next(art.RockMeshes.Count)];
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<MeshCollider>().sharedMesh = m;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                Occupy(p, size * 0.6f);
                placed++;
            }

            // Rocas dispersas por la isla.
            for (int i = 0; i < 1400 && placed < 170; i++)
            {
                Vector2 p = new Vector2(((float)rnd.NextDouble() - 0.5f) * 860f, ((float)rnd.NextDouble() - 0.5f) * 680f);
                float h = GroundY(p.x, p.y);
                if (h < 1.5f || IsWater(p.x, p.y) || TrailDistance(p.x, p.y) < 3f || IsOccupied(p, 2f)) continue;
                float slope = SlopeDegrees(p.x, p.y);
                bool rocky = slope > 22f || h > 80f || Vector2.Distance(p, IslandLayout.CaveHill) < 90f;
                if (!rocky && rnd.NextDouble() > 0.25) continue;
                Rock(p, 0.8f + (float)rnd.NextDouble() * (rocky ? 3.5f : 1.6f), h > 90f ? art.DarkRock : art.Rock);
            }

            // Cantos rodados junto a ríos.
            foreach (var r in rivers)
                for (int i = 2; i < r.Samples.Count - 2; i += 5)
                {
                    Vector2 a = r.Samples[i], b = r.Samples[i + 1];
                    Vector2 side = new Vector2(-(b - a).y, (b - a).x).normalized;
                    float s = rnd.NextDouble() < 0.5 ? 1f : -1f;
                    Vector2 p = a + side * s * (r.HalfWidth + 1.5f + (float)rnd.NextDouble() * 2f);
                    if (GroundY(p.x, p.y) < 0.5f || TrailDistance(p.x, p.y) < 3f || IsOccupied(p, 1f)) continue;
                    Rock(p, 0.6f + (float)rnd.NextDouble() * 1.2f, art.Rock);
                }
            Debug.Log($"[Last Frontier] Rocas: {placed}");
        }

        // =================================================================== Recursos

        private void PlaceResources(Transform parent)
        {
            var rnd = new System.Random(2024);
            int total = 0;

            void Spawn(GameObject prefab, Vector2 p)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = Ground(p);
                go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                Occupy(p, 1.5f);
                total++;
            }

            bool Valid(Vector2 p, bool nearWaterOk = false)
            {
                float h = GroundY(p.x, p.y);
                if (h < 1.5f || h > 125f || SlopeDegrees(p.x, p.y) > 26f) return false;
                if (!nearWaterOk && IsWater(p.x, p.y)) return false;
                if (TrailDistance(p.x, p.y) < 2.5f || IsOccupied(p, 2f)) return false;
                return true;
            }

            void Scatter(GameObject prefab, int count, System.Func<Vector2, bool> rule)
            {
                int n = 0;
                for (int i = 0; i < 6000 && n < count; i++)
                {
                    Vector2 p = new Vector2(((float)rnd.NextDouble() - 0.5f) * 840f, ((float)rnd.NextDouble() - 0.5f) * 660f);
                    if (!Valid(p) || !rule(p)) continue;
                    Spawn(prefab, p);
                    n++;
                }
            }

            // Garantiza recursos de cada tipo cerca del punto de inicio.
            GameObject[] starters = { art.WoodNode, art.StoneNode, art.FiberNode, art.FruitNode, art.WoodNode, art.StoneNode };
            for (int i = 0; i < starters.Length; i++)
            {
                for (int tries = 0; tries < 60; tries++)
                {
                    float a = (i / (float)starters.Length) * Mathf.PI * 2f + tries * 0.37f;
                    float r = 10f + tries * 0.6f;
                    Vector2 p = IslandLayout.Spawn + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!Valid(p) || Vector2.Distance(p, IslandLayout.CrashSite) < 9f) continue;
                    Spawn(starters[i], p);
                    break;
                }
            }

            Scatter(art.WoodNode, 34, p => GroundY(p.x, p.y) > 8f);
            Scatter(art.StoneNode, 26, p => SlopeDegrees(p.x, p.y) > 8f || RiverDistance(p.x, p.y) < 25f || GroundY(p.x, p.y) > 60f);
            Scatter(art.FiberNode, 22, p => GroundY(p.x, p.y) < 60f);
            Scatter(art.FruitNode, 22, p => GroundY(p.x, p.y) < 45f);

            // Manantiales: orillas del lago y riberas.
            int springs = 0;
            for (int i = 0; i < 4000 && springs < 6; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector2 p = IslandLayout.Lake + new Vector2(Mathf.Cos(a) * IslandLayout.LakeRadiusX * 1.12f, Mathf.Sin(a) * IslandLayout.LakeRadiusZ * 1.15f);
                if (!Valid(p) || IslandLayout.LakeMetric(p.x, p.y) < 1.05f) continue;
                Spawn(art.WaterNode, p);
                springs++;
            }
            foreach (var r in rivers)
                for (int i = 10; i < r.Samples.Count - 10; i += 28)
                {
                    Vector2 a = r.Samples[i], b = r.Samples[i + 1];
                    Vector2 side = new Vector2(-(b - a).y, (b - a).x).normalized;
                    Vector2 p = a + side * (r.HalfWidth + 3.5f);
                    if (!Valid(p)) p = a - side * (r.HalfWidth + 3.5f);
                    if (!Valid(p)) continue;
                    Spawn(art.WaterNode, p);
                }
            Debug.Log($"[Last Frontier] Recursos colocados: {total}");
        }

        // =================================================================== Puntos de interés y niebla

        private void CreatePois(Transform parent)
        {
            foreach (var poi in IslandLayout.Pois)
            {
                var go = new GameObject("POI_" + poi.Id);
                go.transform.SetParent(parent, false);
                go.transform.position = Ground(poi.Position);
                go.AddComponent<WorldPOI>().EditorSetup(poi.Id, poi.Name, poi.Type, poi.Radius);
            }
        }

        private void CreateFogZones(Transform parent)
        {
            var root = new GameObject("FogZones").transform;
            root.SetParent(parent, false);
            root.gameObject.AddComponent<FogZoneManager>();

            var cloud = new GameObject("Niebla_BosqueNuboso");
            cloud.transform.SetParent(root, false);
            cloud.transform.position = Ground(IslandLayout.CloudForest);
            cloud.AddComponent<FogZone>().EditorSetup(55f, 130f, 0.028f, new Color(0.78f, 0.83f, 0.83f));

            var summit = new GameObject("Niebla_Cumbre");
            summit.transform.SetParent(root, false);
            summit.transform.position = Ground(IslandLayout.Volcano);
            summit.AddComponent<FogZone>().EditorSetup(45f, 110f, 0.02f, new Color(0.85f, 0.86f, 0.88f));

            // Fumarola del volcán (visible desde toda la isla).
            Vector3 crater = Ground(IslandLayout.Volcano) + Vector3.up * 4f;
            CreateParticles("Fumarola_Volcan", root, crater, art.Smoke, new Color(0.9f, 0.9f, 0.9f, 0.45f), 22f, 14f, 3f, 8f, 3f);
        }

        // =================================================================== Textura del mapa

        private Texture2D RenderMapTexture()
        {
            const int size = 1024;
            float mpp = IslandLayout.TerrainSize / size; // metros por píxel
            var px = new Color[size * size];
            Vector3 light = new Vector3(-0.6f, 0.75f, 0.45f).normalized; // luz desde el noroeste

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = IslandLayout.WorldMin.x + (x + 0.5f) * mpp, wz = IslandLayout.WorldMin.y + (y + 0.5f) * mpp;
                float h = GroundY(wx, wz);
                float n = LFEditorUtil.Fbm(wx * 0.05f, wz * 0.05f, 3);
                Color c;

                float le = IslandLayout.LakeMetric(wx, wz);
                bool lake = le < 1.03f && h < IslandLayout.LakeLevel;
                float rd = RiverDistance(wx, wz);
                int gx = Mathf.Clamp(Mathf.RoundToInt((wx - IslandLayout.WorldMin.x) / Cell), 0, Res - 1);
                int gz = Mathf.Clamp(Mathf.RoundToInt((wz - IslandLayout.WorldMin.y) / Cell), 0, Res - 1);
                bool river = rd < riverHalf[gz, gx] + 0.8f && riverSurf[gz, gx] > IslandLayout.SeaLevel + 0.2f;

                if (h < IslandLayout.SeaLevel && !lake)
                {
                    float depth = IslandLayout.SeaLevel - h;
                    c = Color.Lerp(new Color(0.20f, 0.62f, 0.66f), new Color(0.05f, 0.22f, 0.34f), LFEditorUtil.SmoothStep01(0f, 18f, depth));
                    c = Color.Lerp(c, new Color(0.9f, 0.96f, 0.96f), LFEditorUtil.SmoothStep01(1.2f, 0.1f, depth) * 0.6f);
                    c *= 0.94f + n * 0.12f;
                }
                else if (lake)
                {
                    float depth = IslandLayout.LakeLevel - h;
                    c = Color.Lerp(new Color(0.30f, 0.75f, 0.78f), new Color(0.10f, 0.42f, 0.55f), LFEditorUtil.SmoothStep01(0f, 5f, depth));
                }
                else if (river)
                {
                    c = new Color(0.22f, 0.6f, 0.72f);
                }
                else
                {
                    float slope = SlopeDegrees(wx, wz);
                    Color low = new Color(0.47f, 0.64f, 0.27f), high = new Color(0.30f, 0.47f, 0.22f);
                    c = Color.Lerp(low, high, LFEditorUtil.SmoothStep01(10f, 90f, h));
                    c *= 0.9f + n * 0.2f;
                    if (h < 2.8f) c = Color.Lerp(c, new Color(0.84f, 0.77f, 0.56f), LFEditorUtil.SmoothStep01(2.8f, 1.2f, h));
                    c = Color.Lerp(c, new Color(0.52f, 0.49f, 0.45f), LFEditorUtil.SmoothStep01(33f, 46f, slope));
                    c = Color.Lerp(c, new Color(0.5f, 0.47f, 0.43f), LFEditorUtil.SmoothStep01(115f, 140f, h) * 0.8f);
                    c = Color.Lerp(c, new Color(0.94f, 0.95f, 0.96f), LFEditorUtil.SmoothStep01(128f, 150f, h + (n - 0.5f) * 14f));

                    // Campos de cultivo de la aldea.
                    float dv = Vector2.Distance(new Vector2(wx, wz), IslandLayout.Village);
                    if (dv < 55f && dv > 18f)
                    {
                        int cell = (Mathf.FloorToInt((wx + 1000f) / 9f) + Mathf.FloorToInt((wz + 1000f) / 13f)) % 3;
                        Color field = cell == 0 ? new Color(0.78f, 0.66f, 0.32f) : cell == 1 ? new Color(0.55f, 0.62f, 0.27f) : new Color(0.62f, 0.48f, 0.3f);
                        c = Color.Lerp(c, field, 0.7f);
                    }
                    if (TrailDistance(wx, wz) < 1.6f) c = new Color(0.93f, 0.86f, 0.68f);
                }

                // Sombreado del relieve.
                if (!lake && !(h < IslandLayout.SeaLevel))
                {
                    float hx = GroundY(wx + 2f, wz) - GroundY(wx - 2f, wz);
                    float hz = GroundY(wx, wz + 2f) - GroundY(wx, wz - 2f);
                    Vector3 normal = new Vector3(-hx, 4f, -hz).normalized;
                    float shade = Mathf.Clamp01(Vector3.Dot(normal, light));
                    c *= 0.45f + shade * 0.75f;
                }
                c.a = 1f;
                px[y * size + x] = c;
            }

            // Copas de los árboles (punteado como en el mapa de referencia).
            float[] radii = { 2.6f, 3.2f, 4.2f, 2.4f, 1.4f, 3.4f };
            Color[] colors =
            {
                new Color(0.16f, 0.32f, 0.17f), new Color(0.22f, 0.42f, 0.16f), new Color(0.25f, 0.5f, 0.17f),
                new Color(0.4f, 0.58f, 0.22f), new Color(0.26f, 0.46f, 0.18f), new Color(0.15f, 0.33f, 0.21f)
            };
            foreach (var (pos, proto) in treePositions)
            {
                float r = radii[proto] / mpp;
                float cx = (pos.x - IslandLayout.WorldMin.x) / mpp, cy = (pos.y - IslandLayout.WorldMin.y) / mpp;
                StampDisc(px, size, cx + r * 0.35f, cy - r * 0.35f, r, new Color(0.05f, 0.1f, 0.05f), 0.35f);
                StampDisc(px, size, cx, cy, r, colors[proto], 1f);
                StampDisc(px, size, cx - r * 0.3f, cy + r * 0.3f, r * 0.45f, colors[proto] * 1.35f, 0.6f);
            }

            // Nubes en los bordes y alrededor de la cumbre.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = IslandLayout.WorldMin.x + (x + 0.5f) * mpp, wz = IslandLayout.WorldMin.y + (y + 0.5f) * mpp;
                float edge = Mathf.Max(Mathf.Abs(wx) / 512f, Mathf.Abs(wz) / 512f);
                float cloudN = LFEditorUtil.Fbm(wx * 0.012f + 70f, wz * 0.012f + 20f, 5);
                float cover = LFEditorUtil.SmoothStep01(0.78f, 1.0f, edge + (cloudN - 0.5f) * 0.5f);
                float dv = Vector2.Distance(new Vector2(wx, wz), IslandLayout.Volcano + new Vector2(25f, -10f));
                cover = Mathf.Max(cover, LFEditorUtil.SmoothStep01(45f, 15f, dv + (cloudN - 0.5f) * 50f) * 0.75f);
                if (cover <= 0f) continue;
                int i = y * size + x;
                Color cloud = Color.Lerp(new Color(0.82f, 0.85f, 0.88f), Color.white, cloudN);
                px[i] = Color.Lerp(px[i], cloud, cover * 0.92f);
                px[i].a = 1f;
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.Apply();
            return LFEditorUtil.SavePng(tex, $"{LFEditorUtil.GeneratedIcons}/Map_TierraVerde.png", mipmaps: true, maxSize: 1024,
                wrap: TextureWrapMode.Clamp);
        }

        private static void StampDisc(Color[] px, int size, float cx, float cy, float r, Color color, float alpha)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + r + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + r + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r - d) * alpha;
                if (a <= 0f) continue;
                int i = y * size + x;
                Color c = Color.Lerp(px[i], color, a);
                c.a = 1f;
                px[i] = c;
            }
        }
    }
}
