using System.Collections.Generic;
using LastFrontier.World;
using UnityEngine;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Diseño de la región "Tierra Verde" basado en el mapa de referencia
    /// (Assets/Documentation/MapaReferencia.png). Coordenadas en metros: X = este, Z = norte, origen en el centro.
    /// Geografía ficticia inspirada en Guatemala: volcán al norte, bosque nuboso al noroeste, lago central,
    /// cascada al noreste, ruinas al este, cueva al sureste, río al sur, aldea y villa al oeste.
    /// </summary>
    public static class IslandLayout
    {
        // ---------------------------------------------------------------- Dimensiones
        public const float TerrainSize = 1024f;
        public const float TerrainBaseY = -30f;
        public const float TerrainHeight = 240f;
        public const int HeightmapResolution = 513;
        public const float SeaLevel = 0f;
        public const float LakeLevel = 13f;
        public static readonly Vector2 WorldMin = new Vector2(-TerrainSize * 0.5f, -TerrainSize * 0.5f);

        // Forma de la isla (elipse con costa irregular).
        public const float IslandRadiusX = 420f;
        public const float IslandRadiusZ = 330f;

        // ---------------------------------------------------------------- Lugares
        public static readonly Vector2 Volcano = new Vector2(-20f, 225f);
        public const float VolcanoRadius = 230f;
        public const float VolcanoHeight = 160f;
        public static readonly Vector2 CloudForest = new Vector2(-175f, 150f);
        public static readonly Vector2 Villa = new Vector2(-250f, 55f);
        public static readonly Vector2 Village = new Vector2(-265f, -120f);
        public static readonly Vector2 Lake = new Vector2(20f, 10f);
        public const float LakeRadiusX = 105f;
        public const float LakeRadiusZ = 66f;
        public static readonly Vector2[] LakeIslets = { new Vector2(5f, 2f), new Vector2(55f, -18f) };
        public static readonly float[] LakeIsletRadius = { 15f, 9f };
        public static readonly Vector2 WaterfallTop = new Vector2(236f, 186f);
        public static readonly Vector2 WaterfallBottom = new Vector2(246f, 168f);
        public const float MesaRadius = 55f;
        public const float MesaHeight = 24f;
        public static readonly Vector2 Ruins = new Vector2(255f, 20f);
        public static readonly Vector2 CaveHill = new Vector2(275f, -180f);
        public static readonly Vector2 CaveEntrance = new Vector2(212f, -165f);
        public static readonly Vector2 CrashSite = new Vector2(-70f, -75f);
        public static readonly Vector2 Spawn = new Vector2(-62f, -88f);

        public struct PoiInfo
        {
            public string Id, Name;
            public POIType Type;
            public Vector2 Position;
            public float Radius;

            public PoiInfo(string id, string name, POIType type, Vector2 pos, float radius)
            {
                Id = id; Name = name; Type = type; Position = pos; Radius = radius;
            }
        }

        public static readonly PoiInfo[] Pois =
        {
            new PoiInfo("volcan_aurora", "Volcán Aurora", POIType.Volcano, new Vector2(-20f, 215f), 125f),
            new PoiInfo("bosque_nuboso", "Bosque Nuboso", POIType.Forest, CloudForest, 80f),
            new PoiInfo("villa_abandonada", "Villa Abandonada", POIType.Settlement, Villa, 55f),
            new PoiInfo("aldea_rural", "Aldea Rural", POIType.Settlement, Village, 65f),
            new PoiInfo("lago_esperanza", "Lago Esperanza", POIType.Lake, Lake, 120f),
            new PoiInfo("cascada_escondida", "Cascada Escondida", POIType.Waterfall, WaterfallBottom, 45f),
            new PoiInfo("ruinas_mayas", "Ruinas Mayas", POIType.Ruins, Ruins, 55f),
            new PoiInfo("cueva_eco", "Cueva del Eco", POIType.Cave, CaveEntrance, 35f),
            new PoiInfo("rio_claro", "Río Claro", POIType.River, new Vector2(95f, -200f), 45f),
            new PoiInfo("restos_accidente", "Restos del accidente", POIType.Camp, CrashSite, 30f),
        };

        // ---------------------------------------------------------------- Ríos
        public class RiverDef
        {
            public string Name;
            public Vector2[] Points;
            public float HalfWidth;
            public float Depth;
            public bool StartsAtLake;
            public bool EndsAtLake;
            // Calculado por el generador: altura de la superficie en cada punto remuestreado.
            public List<Vector2> Samples = new List<Vector2>();
            public List<float> Surface = new List<float>();
        }

        public static RiverDef[] CreateRivers() => new[]
        {
            new RiverDef
            {
                Name = "RioClaro", HalfWidth = 5f, Depth = 1.3f, StartsAtLake = true,
                Points = new[]
                {
                    new Vector2(5f, -52f), new Vector2(-15f, -95f), new Vector2(-5f, -140f), new Vector2(40f, -175f),
                    new Vector2(95f, -200f), new Vector2(150f, -235f), new Vector2(215f, -252f),
                    new Vector2(275f, -268f), new Vector2(330f, -300f), new Vector2(380f, -340f)
                }
            },
            new RiverDef
            {
                Name = "ArroyoCascada", HalfWidth = 3.5f, Depth = 0.9f, EndsAtLake = true,
                Points = new[]
                {
                    new Vector2(95f, 285f), new Vector2(150f, 255f), new Vector2(200f, 220f), WaterfallTop,
                    WaterfallBottom, new Vector2(238f, 130f), new Vector2(205f, 95f), new Vector2(160f, 55f),
                    new Vector2(118f, 22f)
                }
            }
        };

        // ---------------------------------------------------------------- Senderos
        public static readonly Vector2[][] Trails =
        {
            // Accidente -> Villa
            new[] { CrashSite, new Vector2(-120f, -50f), new Vector2(-185f, 0f), new Vector2(-230f, 40f), Villa },
            // Villa -> Bosque Nuboso -> ladera del volcán
            new[] { Villa, new Vector2(-230f, 100f), CloudForest, new Vector2(-135f, 175f), new Vector2(-110f, 180f) },
            // Villa -> Aldea
            new[] { Villa, new Vector2(-280f, 0f), new Vector2(-285f, -60f), Village },
            // Aldea -> Accidente
            new[] { Village, new Vector2(-200f, -140f), new Vector2(-125f, -115f), CrashSite },
            // Accidente -> Río Claro -> Cueva
            new[] { CrashSite, new Vector2(-20f, -130f), new Vector2(40f, -150f), new Vector2(120f, -165f), new Vector2(175f, -165f), CaveEntrance },
            // Cueva -> Ruinas
            new[] { CaveEntrance, new Vector2(215f, -110f), new Vector2(240f, -50f), Ruins },
            // Ruinas -> norte del lago -> Villa
            new[] { Ruins, new Vector2(195f, 55f), new Vector2(120f, 92f), new Vector2(30f, 100f), new Vector2(-60f, 90f), new Vector2(-140f, 55f), new Vector2(-185f, 0f) },
            // Ruinas -> Cascada
            new[] { Ruins, new Vector2(275f, 90f), new Vector2(262f, 150f), new Vector2(252f, 160f) },
            // Norte del lago -> mirador al pie del Volcán (la cumbre queda para la progresión futura)
            new[] { new Vector2(30f, 100f), new Vector2(26f, 110f), new Vector2(22f, 118f) },
            // Accidente -> orilla del lago
            new[] { CrashSite, new Vector2(-58f, -52f), new Vector2(-64f, -40f) },
        };
        public const float TrailHalfWidth = 1.4f;

        // ---------------------------------------------------------------- Zonas aplanadas
        public struct FlatZone
        {
            public Vector2 Center;
            public float Radius;
            public float Offset;

            public FlatZone(Vector2 c, float r, float offset = 0f)
            {
                Center = c; Radius = r; Offset = offset;
            }
        }

        public static readonly FlatZone[] FlatZones =
        {
            new FlatZone(Villa, 48f),
            new FlatZone(Village, 62f),
            new FlatZone(Ruins, 42f),
            new FlatZone(CrashSite, 26f),
            new FlatZone(CaveEntrance + new Vector2(12f, 0f), 32f),
            new FlatZone(WaterfallBottom + new Vector2(0f, -6f), 12f),
        };

        // ---------------------------------------------------------------- Altura base

        /// <summary>Distancia normalizada a la costa (1 = línea de costa) con ruido.</summary>
        public static float CoastMetric(float x, float z)
        {
            float ex = x / IslandRadiusX, ez = z / IslandRadiusZ;
            float e = Mathf.Sqrt(ex * ex + ez * ez);
            float n = LFEditorUtil.Fbm(x * 0.0045f + 40f, z * 0.0045f + 70f, 4) - 0.5f;
            return e + n * 0.32f;
        }

        /// <summary>Altura del terreno sin lago, ríos ni zonas aplanadas (metros, Y mundial).</summary>
        public static float BaseHeight(float x, float z)
        {
            float e = CoastMetric(x, z);

            // Fondo marino y plataforma costera.
            float sea = Mathf.Lerp(-28f, -3f, Mathf.Clamp01((1.25f - e) / 0.25f));

            // Interior: sube desde la costa con colinas suaves.
            float inland = Mathf.Clamp01((1f - e) / 0.55f);
            float hills = LFEditorUtil.Fbm(x * 0.008f + 11f, z * 0.008f + 23f, 5) - 0.35f;
            float land = 5f + 20f * Mathf.Pow(inland, 0.8f) + hills * 22f * Mathf.Clamp01(inland * 1.6f);

            // Acantilados donde el ruido es alto, playas donde es bajo.
            float cliffNoise = LFEditorUtil.Fbm(x * 0.01f + 90f, z * 0.01f + 5f, 2);
            float coastWidth = Mathf.Lerp(0.12f, 0.025f, LFEditorUtil.SmoothStep01(0.45f, 0.65f, cliffNoise));
            float landMask = LFEditorUtil.SmoothStep01(1f, 1f - coastWidth, e);
            float h = Mathf.Lerp(sea, land, landMask);

            // Volcán Aurora.
            float dv = Vector2.Distance(new Vector2(x, z), Volcano);
            if (dv < VolcanoRadius)
            {
                float k = 1f - dv / VolcanoRadius;
                float ridges = LFEditorUtil.Ridged(x * 0.02f, z * 0.02f, 3);
                float cone = VolcanoHeight * Mathf.Pow(k, 1.8f) + ridges * 10f * k * k;
                if (dv < 20f) cone -= Mathf.Pow(1f - dv / 20f, 2f) * 16f; // cráter
                h += cone * landMask;
            }

            // Meseta del Bosque Nuboso.
            float dc = Vector2.Distance(new Vector2(x, z), CloudForest);
            h += 16f * LFEditorUtil.SmoothStep01(110f, 40f, dc);

            // Meseta de la Cascada Escondida: escarpe curvo, abrupto solo donde cae el agua.
            Vector2 p = new Vector2(x, z);
            Vector2 down = (WaterfallBottom - WaterfallTop).normalized;
            Vector2 mesaCenter = WaterfallTop - down * MesaRadius;
            Vector2 fromCenter = p - mesaCenter;
            float distMesa = fromCenter.magnitude;
            float facing = distMesa > 0.01f ? Vector2.Dot(fromCenter / distMesa, down) : 0f;
            float edge = Mathf.Lerp(30f, 3f, LFEditorUtil.SmoothStep01(0.35f, 0.95f, facing));
            h += MesaHeight * LFEditorUtil.SmoothStep01(MesaRadius + edge, MesaRadius, distMesa) * landMask;

            // Colina rocosa de la Cueva del Eco.
            float dh = Vector2.Distance(p, CaveHill);
            if (dh < 85f)
            {
                float k = 1f - dh / 85f;
                h += (26f * k * k * (3f - 2f * k) + LFEditorUtil.Ridged(x * 0.05f, z * 0.05f, 2) * 8f * k);
            }

            return h;
        }

        /// <summary>Altura final antes de tallar ríos: aplica lago, islotes y zonas aplanadas.</summary>
        public static float ShapedHeight(float x, float z)
        {
            float h = BaseHeight(x, z);

            foreach (var zone in FlatZones)
            {
                float d = Vector2.Distance(new Vector2(x, z), zone.Center);
                if (d >= zone.Radius) continue;
                float target = BaseHeight(zone.Center.x, zone.Center.y) + zone.Offset;
                float w = LFEditorUtil.SmoothStep01(zone.Radius, zone.Radius * 0.55f, d);
                h = Mathf.Lerp(h, target, w);
            }

            // Lago Esperanza: orilla elevada garantizada y fondo hundido.
            float le = LakeMetric(x, z);
            if (le < 1.45f)
            {
                float rim = LakeLevel + 1.0f + (le - 1f) * 6f;
                if (le >= 1f) h = Mathf.Max(h, Mathf.Lerp(rim, h, LFEditorUtil.SmoothStep01(1.2f, 1.45f, le)));
                else
                {
                    float bed = LakeLevel - 0.6f - 5.5f * (1f - le * le);
                    h = Mathf.Lerp(bed, LakeLevel + 1f, LFEditorUtil.SmoothStep01(0.88f, 1f, le));
                }

                for (int i = 0; i < LakeIslets.Length; i++)
                {
                    float di = Vector2.Distance(new Vector2(x, z), LakeIslets[i]);
                    float r = LakeIsletRadius[i];
                    if (di < r * 1.5f)
                        h = Mathf.Max(h, LakeLevel - 1f + 3.5f * LFEditorUtil.SmoothStep01(r * 1.5f, r * 0.5f, di));
                }
            }

            return h;
        }

        /// <summary>Distancia normalizada al centro del lago (1 = orilla).</summary>
        public static float LakeMetric(float x, float z)
        {
            float dx = (x - Lake.x) / LakeRadiusX, dz = (z - Lake.y) / LakeRadiusZ;
            float n = LFEditorUtil.Fbm(x * 0.02f + 300f, z * 0.02f + 300f, 2) - 0.5f;
            return Mathf.Sqrt(dx * dx + dz * dz) + n * 0.18f;
        }

        public static bool IsInLake(float x, float z) => LakeMetric(x, z) < 0.98f;

        // ---------------------------------------------------------------- Geometría de polilíneas

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        public static float DistanceToPolyline(Vector2 p, IList<Vector2> line)
        {
            float best = float.MaxValue;
            for (int i = 0; i < line.Count - 1; i++)
                best = Mathf.Min(best, DistanceToSegment(p, line[i], line[i + 1], out _));
            return best;
        }

        /// <summary>Remuestrea una polilínea suavizada (Catmull-Rom) cada 'step' metros.</summary>
        public static List<Vector2> Resample(IList<Vector2> points, float step)
        {
            var dense = new List<Vector2>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 p0 = points[Mathf.Max(0, i - 1)], p1 = points[i], p2 = points[i + 1],
                    p3 = points[Mathf.Min(points.Count - 1, i + 2)];
                for (int s = 0; s < 16; s++)
                {
                    float t = s / 16f;
                    float t2 = t * t, t3 = t2 * t;
                    dense.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                                      (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            dense.Add(points[points.Count - 1]);

            var result = new List<Vector2> { dense[0] };
            float acc = 0f;
            for (int i = 1; i < dense.Count; i++)
            {
                float d = Vector2.Distance(dense[i - 1], dense[i]);
                acc += d;
                if (acc >= step)
                {
                    result.Add(dense[i]);
                    acc = 0f;
                }
            }
            if (result[result.Count - 1] != dense[dense.Count - 1]) result.Add(dense[dense.Count - 1]);
            return result;
        }
    }
}
