using System.Collections.Generic;
using LastFrontier.Inventory;
using LastFrontier.World;
using UnityEditor;
using UnityEngine;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Genera el arte provisional del prototipo: texturas del terreno, materiales, árboles y rocas
    /// low-poly, prefabs de recursos, iconos del mapa y los ScriptableObjects de objetos.
    /// Todo es original y se puede sustituir más adelante por modelos definitivos sin tocar el código.
    /// </summary>
    public class ArtFactory
    {
        // ---------------------------------------------------------------- Materiales
        public Material Bark, PineLeaves, OakLeaves, TropicalLeaves, PalmLeaves, MossLeaves, BushLeaves;
        public Material Rock, DarkRock, Adobe, Whitewash, RoofTile, Thatch, Wood, DarkWood, MayaStone, MossStone;
        public Material Metal, PlanePaint, PlaneStripe, Corn, CornDry, Cloth, Lake, Sea, River, Foam, Agave, Fruit;
        public Material PlayerJacket, PlayerPants, PlayerSkin, PlayerPack, Smoke, Soil, Ember;

        // ---------------------------------------------------------------- Texturas / sprites
        public Texture2D GrassTex, DirtTex, RockTex, SnowTex, GrassBladeTex, SoftCircleTex;
        public Sprite Circle, Ring, RoundedRect;
        public readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

        // ---------------------------------------------------------------- Prefabs
        public GameObject Pine, Oak, Tropical, Palm, Bush, CloudTree;
        public readonly List<Mesh> RockMeshes = new List<Mesh>();
        public GameObject WoodNode, StoneNode, FiberNode, FruitNode, WaterNode;

        // ---------------------------------------------------------------- Objetos
        public ItemDefinition ItemWood, ItemStone, ItemFiber, ItemFruit, ItemWater;
        public ItemDatabase Database;

        public void CreateAll()
        {
            CreateTextures();
            CreateMaterials();
            CreateIcons();
            CreateItems();
            CreateVegetation();
            CreateRocks();
            CreateResourcePrefabs();
            AssetDatabase.SaveAssets();
        }

        // =================================================================== Texturas

        private void CreateTextures()
        {
            string dir = LFEditorUtil.GeneratedTextures;
            GrassTex = LFEditorUtil.SavePng(NoiseTexture(512, new Color(0.30f, 0.45f, 0.17f), new Color(0.45f, 0.58f, 0.22f), 0.035f, 3, true), dir + "/T_Grass.png");
            DirtTex = LFEditorUtil.SavePng(NoiseTexture(512, new Color(0.40f, 0.31f, 0.21f), new Color(0.60f, 0.50f, 0.36f), 0.05f, 4, false), dir + "/T_Dirt.png");
            RockTex = LFEditorUtil.SavePng(RockTexture(512), dir + "/T_Rock.png");
            SnowTex = LFEditorUtil.SavePng(NoiseTexture(512, new Color(0.80f, 0.82f, 0.84f), new Color(0.97f, 0.97f, 0.98f), 0.02f, 3, false), dir + "/T_SnowAsh.png");
            GrassBladeTex = LFEditorUtil.SavePng(GrassBlades(128), dir + "/T_GrassBlades.png", alpha: true, wrap: TextureWrapMode.Clamp);
            SoftCircleTex = LFEditorUtil.SavePng(SoftCircle(128, 0.0f, true), dir + "/T_SoftParticle.png", alpha: true, wrap: TextureWrapMode.Clamp);

            Circle = SaveSprite(SoftCircle(256, 0.92f, false), "S_Circle");
            Ring = SaveSprite(RingTexture(256), "S_Ring");
            RoundedRect = SaveSprite(RoundedRectTexture(128, 28), "S_RoundedRect", new Vector4(32, 32, 32, 32));
        }

        private Sprite SaveSprite(Texture2D tex, string name, Vector4 border = default)
        {
            string path = $"{LFEditorUtil.GeneratedIcons}/{name}.png";
            LFEditorUtil.SavePng(tex, path, sprite: true, alpha: true, mipmaps: false, maxSize: 512, wrap: TextureWrapMode.Clamp);
            if (border != default)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return LFEditorUtil.LoadSprite(path);
        }

        private static Texture2D NoiseTexture(int size, Color a, Color b, float scale, int octaves, bool streaks)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Ruido periódico (se repite sin costuras) mezclando 4 muestras.
                float n = Tileable(x, y, size, scale, octaves);
                float fine = Tileable(x * 3, y * 3, size * 3, scale * 2f, 2);
                float t = Mathf.Clamp01(n * 0.75f + fine * 0.45f - 0.1f);
                Color c = Color.Lerp(a, b, t);
                if (streaks)
                {
                    float s = Mathf.Abs(Mathf.Sin((x * 0.9f + Mathf.Sin(y * 0.15f) * 6f) * 0.7f));
                    c *= 0.92f + s * 0.1f;
                }
                c.a = 1f;
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static float Tileable(float x, float y, float size, float scale, int octaves)
        {
            float u = x / size, v = y / size;
            float s = size * scale;
            float n00 = LFEditorUtil.Fbm(x * scale, y * scale, octaves);
            float n10 = LFEditorUtil.Fbm((x - size) * scale + 0f * s, y * scale, octaves);
            float n01 = LFEditorUtil.Fbm(x * scale, (y - size) * scale, octaves);
            float n11 = LFEditorUtil.Fbm((x - size) * scale, (y - size) * scale, octaves);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v);
        }

        private static Texture2D RockTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Tileable(x, y, size, 0.03f, 4);
                float r = 1f - Mathf.Abs(Tileable(x, y * 2, size * 2, 0.02f, 3) * 2f - 1f);
                float crack = Mathf.Pow(r, 12f);
                Color c = Color.Lerp(new Color(0.36f, 0.35f, 0.33f), new Color(0.58f, 0.57f, 0.53f), n);
                c = Color.Lerp(c, new Color(0.2f, 0.2f, 0.19f), crack * 0.8f);
                c.a = 1f;
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GrassBlades(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            var rnd = new System.Random(7);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.35f, 0.5f, 0.2f, 0f);
            for (int blade = 0; blade < 26; blade++)
            {
                float bx = (float)rnd.NextDouble() * size * 0.8f + size * 0.1f;
                float h = (0.55f + (float)rnd.NextDouble() * 0.45f) * size;
                float lean = ((float)rnd.NextDouble() - 0.5f) * size * 0.35f;
                float w = 2f + (float)rnd.NextDouble() * 2.5f;
                Color col = Color.Lerp(new Color(0.28f, 0.42f, 0.16f), new Color(0.55f, 0.66f, 0.28f), (float)rnd.NextDouble());
                for (int y = 0; y < h; y++)
                {
                    float t = y / h;
                    float cx = bx + lean * t * t;
                    float half = w * (1f - t);
                    for (int x = Mathf.FloorToInt(cx - half - 1); x <= Mathf.CeilToInt(cx + half + 1); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        float a = Mathf.Clamp01(half + 0.5f - Mathf.Abs(x - cx));
                        if (a <= 0f) continue;
                        int idx = y * size + x;
                        Color c = Color.Lerp(col * 0.7f, col, t);
                        c.a = Mathf.Max(px[idx].a, a);
                        px[idx] = c;
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D SoftCircle(int size, float hardness, bool soft)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = soft ? Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f) : Mathf.Clamp01((1f - d) * size * 0.5f / Mathf.Max(1f, (1f - hardness) * 20f + 1f));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D RingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float outer = Mathf.Clamp01(r - 1f - d);
                float inner = Mathf.Clamp01(d - (r - 9f));
                float fill = 0.35f * Mathf.Clamp01(r - 9f - d);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(outer * inner, fill));
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D RoundedRectTexture(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d));
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =================================================================== Materiales

        private void CreateMaterials()
        {
            Bark = LFEditorUtil.CreateMaterial("M_Bark", new Color(0.33f, 0.25f, 0.18f), 0.05f);
            PineLeaves = LFEditorUtil.CreateMaterial("M_PineLeaves", new Color(0.16f, 0.29f, 0.17f), 0.1f);
            OakLeaves = LFEditorUtil.CreateMaterial("M_OakLeaves", new Color(0.24f, 0.40f, 0.17f), 0.1f);
            TropicalLeaves = LFEditorUtil.CreateMaterial("M_TropicalLeaves", new Color(0.27f, 0.50f, 0.17f), 0.15f);
            PalmLeaves = LFEditorUtil.CreateMaterial("M_PalmLeaves", new Color(0.40f, 0.58f, 0.22f), 0.15f);
            MossLeaves = LFEditorUtil.CreateMaterial("M_CloudForestLeaves", new Color(0.17f, 0.34f, 0.22f), 0.1f);
            BushLeaves = LFEditorUtil.CreateMaterial("M_Bush", new Color(0.25f, 0.44f, 0.18f), 0.1f);
            Rock = LFEditorUtil.CreateMaterial("M_Rock", new Color(0.62f, 0.61f, 0.58f), 0.12f, RockTex);
            DarkRock = LFEditorUtil.CreateMaterial("M_DarkRock", new Color(0.36f, 0.34f, 0.33f), 0.1f, RockTex);
            Adobe = LFEditorUtil.CreateMaterial("M_Adobe", new Color(0.78f, 0.66f, 0.50f), 0.05f, DirtTex);
            Whitewash = LFEditorUtil.CreateMaterial("M_Whitewash", new Color(0.90f, 0.87f, 0.80f), 0.05f);
            RoofTile = LFEditorUtil.CreateMaterial("M_RoofTile", new Color(0.62f, 0.30f, 0.18f), 0.2f);
            Thatch = LFEditorUtil.CreateMaterial("M_Thatch", new Color(0.66f, 0.56f, 0.32f), 0.02f);
            Wood = LFEditorUtil.CreateMaterial("M_Wood", new Color(0.45f, 0.32f, 0.20f), 0.1f);
            DarkWood = LFEditorUtil.CreateMaterial("M_DarkWood", new Color(0.26f, 0.19f, 0.13f), 0.08f);
            MayaStone = LFEditorUtil.CreateMaterial("M_MayaStone", new Color(0.66f, 0.64f, 0.54f), 0.08f, RockTex);
            MossStone = LFEditorUtil.CreateMaterial("M_MossStone", new Color(0.42f, 0.48f, 0.34f), 0.08f, RockTex);
            Metal = LFEditorUtil.CreateMaterial("M_Metal", new Color(0.55f, 0.57f, 0.6f), 0.5f, null, 0.7f);
            PlanePaint = LFEditorUtil.CreateMaterial("M_PlanePaint", new Color(0.85f, 0.84f, 0.80f), 0.4f);
            PlaneStripe = LFEditorUtil.CreateMaterial("M_PlaneStripe", new Color(0.70f, 0.22f, 0.16f), 0.4f);
            Corn = LFEditorUtil.CreateMaterial("M_Corn", new Color(0.45f, 0.58f, 0.22f), 0.1f);
            CornDry = LFEditorUtil.CreateMaterial("M_CornDry", new Color(0.78f, 0.68f, 0.36f), 0.05f);
            Cloth = LFEditorUtil.CreateMaterial("M_Cloth", new Color(0.55f, 0.18f, 0.22f), 0.05f);
            Agave = LFEditorUtil.CreateMaterial("M_Agave", new Color(0.36f, 0.52f, 0.46f), 0.25f);
            Fruit = LFEditorUtil.CreateMaterial("M_Jocote", new Color(0.86f, 0.35f, 0.12f), 0.45f);
            Soil = LFEditorUtil.CreateMaterial("M_Soil", new Color(0.36f, 0.26f, 0.17f), 0.02f, DirtTex);
            Ember = LFEditorUtil.CreateMaterial("M_Ember", new Color(0.15f, 0.12f, 0.1f), 0.02f);
            PlayerJacket = LFEditorUtil.CreateMaterial("M_PlayerJacket", new Color(0.78f, 0.46f, 0.16f), 0.2f);
            PlayerPants = LFEditorUtil.CreateMaterial("M_PlayerPants", new Color(0.22f, 0.25f, 0.30f), 0.1f);
            PlayerSkin = LFEditorUtil.CreateMaterial("M_PlayerSkin", new Color(0.72f, 0.55f, 0.42f), 0.3f);
            PlayerPack = LFEditorUtil.CreateMaterial("M_PlayerPack", new Color(0.24f, 0.32f, 0.20f), 0.1f);

            Lake = LFEditorUtil.CreateTransparentMaterial("M_LakeWater", new Color(0.17f, 0.55f, 0.62f, 0.82f), 0.92f);
            Sea = LFEditorUtil.CreateTransparentMaterial("M_SeaWater", new Color(0.10f, 0.36f, 0.50f, 0.9f), 0.9f);
            River = LFEditorUtil.CreateTransparentMaterial("M_RiverWater", new Color(0.22f, 0.58f, 0.66f, 0.78f), 0.9f);
            Foam = LFEditorUtil.CreateTransparentMaterial("M_Foam", new Color(0.88f, 0.95f, 0.97f, 0.88f), 0.6f);
            Smoke = LFEditorUtil.CreateParticleMaterial("M_Smoke", SoftCircleTex, new Color(0.85f, 0.85f, 0.85f, 0.5f));
        }

        // =================================================================== Iconos del mapa

        private void CreateIcons()
        {
            Icons["player"] = SaveSprite(Icon(128, IconShape.Arrow, new Color(1f, 0.66f, 0.1f)), "I_Player");
            Icons["volcano"] = SaveSprite(Icon(128, IconShape.Mountain, Color.white), "I_Volcano");
            Icons["lake"] = SaveSprite(Icon(128, IconShape.Waves, Color.white), "I_Lake");
            Icons["river"] = SaveSprite(Icon(128, IconShape.Waves, new Color(0.75f, 0.92f, 1f)), "I_River");
            Icons["forest"] = SaveSprite(Icon(128, IconShape.Trees, Color.white), "I_Forest");
            Icons["settlement"] = SaveSprite(Icon(128, IconShape.House, Color.white), "I_House");
            Icons["ruins"] = SaveSprite(Icon(128, IconShape.Pyramid, Color.white), "I_Ruins");
            Icons["cave"] = SaveSprite(Icon(128, IconShape.Cave, Color.white), "I_Cave");
            Icons["waterfall"] = SaveSprite(Icon(128, IconShape.Waterfall, Color.white), "I_Waterfall");
            Icons["camp"] = SaveSprite(Icon(128, IconShape.Tent, new Color(1f, 0.75f, 0.35f)), "I_Camp");
            Icons["poi"] = SaveSprite(Icon(128, IconShape.Diamond, new Color(0.95f, 0.75f, 0.35f)), "I_POI");
            Icons["resources"] = SaveSprite(Icon(128, IconShape.Chest, new Color(0.95f, 0.65f, 0.25f)), "I_Resources");
            Icons["fauna"] = SaveSprite(Icon(128, IconShape.Paw, Color.white), "I_Fauna");
            Icons["compass"] = SaveSprite(Icon(256, IconShape.Compass, Color.white), "I_Compass");
        }

        public Sprite IconFor(POIType type)
        {
            switch (type)
            {
                case POIType.Volcano: return Icons["volcano"];
                case POIType.Lake: return Icons["lake"];
                case POIType.River: return Icons["river"];
                case POIType.Forest: return Icons["forest"];
                case POIType.Settlement: return Icons["settlement"];
                case POIType.Ruins: return Icons["ruins"];
                case POIType.Cave: return Icons["cave"];
                case POIType.Waterfall: return Icons["waterfall"];
                case POIType.Camp: return Icons["camp"];
                default: return Icons["poi"];
            }
        }

        private enum IconShape { Arrow, Mountain, Waves, Trees, House, Pyramid, Cave, Waterfall, Tent, Diamond, Chest, Paw, Compass }

        /// <summary>Rasteriza iconos vectoriales simples con contorno oscuro (estilo del mapa de referencia).</summary>
        private static Texture2D Icon(int size, IconShape shape, Color color)
        {
            var mask = new float[size, size];
            var detail = new float[size, size]; // zonas que se pintan oscuras dentro del icono
            System.Func<float, float, bool> inside = (x, y) => false;
            System.Func<float, float, bool> dark = (x, y) => false;

            switch (shape)
            {
                case IconShape.Arrow:
                    inside = (x, y) => InPoly(x, y, new[] { V(0.5f, 0.95f), V(0.85f, 0.12f), V(0.5f, 0.3f), V(0.15f, 0.12f) });
                    break;
                case IconShape.Mountain:
                    inside = (x, y) => InPoly(x, y, new[] { V(0.05f, 0.15f), V(0.5f, 0.85f), V(0.95f, 0.15f) });
                    dark = (x, y) => y < 0.55f && InPoly(x, y, new[] { V(0.05f, 0.15f), V(0.35f, 0.62f), V(0.5f, 0.5f), V(0.65f, 0.62f), V(0.95f, 0.15f) }) && y < 0.5f && y > 0.15f && ((x * 10f) % 2f) < 0.6f;
                    break;
                case IconShape.Waves:
                    inside = (x, y) =>
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float cy = 0.3f + i * 0.2f;
                            float wy = cy + Mathf.Sin(x * Mathf.PI * 4f) * 0.05f;
                            if (Mathf.Abs(y - wy) < 0.045f && x > 0.08f && x < 0.92f) return true;
                        }
                        return false;
                    };
                    break;
                case IconShape.Trees:
                    inside = (x, y) =>
                        InPoly(x, y, new[] { V(0.08f, 0.3f), V(0.32f, 0.88f), V(0.56f, 0.3f) }) ||
                        InPoly(x, y, new[] { V(0.42f, 0.25f), V(0.68f, 0.8f), V(0.94f, 0.25f) }) ||
                        (Mathf.Abs(x - 0.32f) < 0.04f && y > 0.1f && y < 0.32f) ||
                        (Mathf.Abs(x - 0.68f) < 0.04f && y > 0.08f && y < 0.27f);
                    break;
                case IconShape.House:
                    inside = (x, y) => InPoly(x, y, new[] { V(0.08f, 0.5f), V(0.5f, 0.9f), V(0.92f, 0.5f) }) ||
                                       (x > 0.2f && x < 0.8f && y > 0.1f && y < 0.52f);
                    dark = (x, y) => x > 0.42f && x < 0.58f && y > 0.1f && y < 0.34f;
                    break;
                case IconShape.Pyramid:
                    inside = (x, y) =>
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float y0 = 0.1f + i * 0.17f, half = 0.44f - i * 0.1f;
                            if (y >= y0 && y < y0 + 0.17f && Mathf.Abs(x - 0.5f) < half) return true;
                        }
                        return y >= 0.78f && y < 0.92f && Mathf.Abs(x - 0.5f) < 0.1f;
                    };
                    dark = (x, y) => Mathf.Abs(x - 0.5f) < 0.06f && y < 0.78f && ((y * 30f) % 2f) < 0.8f;
                    break;
                case IconShape.Cave:
                    inside = (x, y) =>
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.2f));
                        return y >= 0.12f && d < 0.45f;
                    };
                    dark = (x, y) => y >= 0.12f && Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.2f)) < 0.22f;
                    break;
                case IconShape.Waterfall:
                    inside = (x, y) => (y > 0.78f && y < 0.9f && x > 0.1f && x < 0.9f) ||
                                       (x > 0.3f && x < 0.7f && y > 0.15f && y <= 0.8f) ||
                                       (y > 0.08f && y < 0.18f && x > 0.12f && x < 0.88f);
                    dark = (x, y) => x > 0.3f && x < 0.7f && y > 0.18f && y < 0.78f && ((x * 20f) % 2f) < 0.5f;
                    break;
                case IconShape.Tent:
                    inside = (x, y) => InPoly(x, y, new[] { V(0.05f, 0.12f), V(0.5f, 0.88f), V(0.95f, 0.12f) });
                    dark = (x, y) => InPoly(x, y, new[] { V(0.36f, 0.12f), V(0.5f, 0.5f), V(0.64f, 0.12f) });
                    break;
                case IconShape.Diamond:
                    inside = (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) < 0.42f;
                    dark = (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) < 0.2f;
                    break;
                case IconShape.Chest:
                    inside = (x, y) => x > 0.12f && x < 0.88f && y > 0.15f && y < 0.75f;
                    dark = (x, y) => (Mathf.Abs(y - 0.52f) < 0.03f && x > 0.12f && x < 0.88f) || (Mathf.Abs(x - 0.5f) < 0.06f && Mathf.Abs(y - 0.45f) < 0.08f);
                    break;
                case IconShape.Paw:
                    inside = (x, y) =>
                        Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.32f)) < 0.2f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(0.24f, 0.6f)) < 0.09f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(0.4f, 0.75f)) < 0.09f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(0.6f, 0.75f)) < 0.09f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(0.76f, 0.6f)) < 0.09f;
                    break;
                case IconShape.Compass:
                    inside = (x, y) =>
                        InPoly(x, y, new[] { V(0.5f, 0.98f), V(0.58f, 0.58f), V(0.98f, 0.5f), V(0.58f, 0.42f), V(0.5f, 0.02f), V(0.42f, 0.42f), V(0.02f, 0.5f), V(0.42f, 0.58f) }) ||
                        Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)) - 0.3f) < 0.015f;
                    dark = (x, y) => (x > 0.5f && y > 0.5f && InPoly(x, y, new[] { V(0.5f, 0.98f), V(0.58f, 0.58f), V(0.5f, 0.5f) })) ||
                                     (x > 0.5f && y < 0.5f && InPoly(x, y, new[] { V(0.98f, 0.5f), V(0.58f, 0.42f), V(0.5f, 0.5f) })) ||
                                     (x < 0.5f && y < 0.5f && InPoly(x, y, new[] { V(0.5f, 0.02f), V(0.42f, 0.42f), V(0.5f, 0.5f) })) ||
                                     (x < 0.5f && y > 0.5f && InPoly(x, y, new[] { V(0.02f, 0.5f), V(0.42f, 0.58f), V(0.5f, 0.5f) }));
                    break;
            }

            // Supermuestreo 3x3 para bordes suaves.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float m = 0f, d = 0f;
                for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                {
                    float u = (x + (sx + 0.5f) / 3f) / size, v = (y + (sy + 0.5f) / 3f) / size;
                    // margen para el contorno
                    u = (u - 0.5f) / 0.84f + 0.5f;
                    v = (v - 0.5f) / 0.84f + 0.5f;
                    if (inside(u, v)) { m += 1f; if (dark(u, v)) d += 1f; }
                }
                mask[x, y] = m / 9f;
                detail[x, y] = d / 9f;
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int outline = Mathf.Max(2, size / 28);
            Color outlineColor = new Color(0.08f, 0.08f, 0.07f, 0.9f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float o = 0f;
                for (int dy = -outline; dy <= outline; dy++)
                for (int dx = -outline; dx <= outline; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (xx < 0 || yy < 0 || xx >= size || yy >= size) continue;
                    if (dx * dx + dy * dy > outline * outline) continue;
                    o = Mathf.Max(o, mask[xx, yy]);
                }
                Color inner = Color.Lerp(color, color * 0.35f, detail[x, y]);
                inner.a = 1f;
                Color c = Color.Lerp(outlineColor * new Color(1, 1, 1, o), inner, mask[x, y]);
                c.a = Mathf.Max(o * outlineColor.a, mask[x, y]);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static bool InPoly(float x, float y, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > y) != (poly[j].y > y)) &&
                    (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    c = !c;
            }
            return c;
        }

        // =================================================================== Objetos (ScriptableObjects)

        private void CreateItems()
        {
            ItemWood = Item("Item_Madera", "wood", "Madera", "Ramas y troncos secos. Base de herramientas, fogatas y refugios.", ItemCategory.NaturalResource, new Color(0.6f, 0.42f, 0.25f), 30, 1f, 0, 0);
            ItemStone = Item("Item_Piedra", "stone", "Piedra", "Piedras de río y volcánicas para herramientas y cimientos.", ItemCategory.NaturalResource, new Color(0.6f, 0.6f, 0.6f), 30, 1.5f, 0, 0);
            ItemFiber = Item("Item_FibraMaguey", "maguey_fiber", "Fibra de maguey", "Fibra resistente de las hojas del maguey. Sirve para cuerdas y amarres.", ItemCategory.Material, new Color(0.5f, 0.7f, 0.62f), 40, 0.2f, 0, 0);
            ItemFruit = Item("Item_Jocotes", "jocote", "Jocotes", "Fruta silvestre ácida y dulce. Calma un poco el hambre y la sed.", ItemCategory.Food, new Color(0.9f, 0.45f, 0.15f), 20, 0.1f, 8, 3);
            ItemWater = Item("Item_AguaDulce", "fresh_water", "Agua dulce", "Agua de manantial. Conviene hervirla antes de beber (Fase 2).", ItemCategory.Food, new Color(0.35f, 0.7f, 0.9f), 10, 0.5f, 0, 25);

            string dbPath = "Assets/ScriptableObjects/ItemDatabase.asset";
            Database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(dbPath);
            if (Database == null)
            {
                Database = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(Database, dbPath);
            }
            Database.EditorSetItems(new List<ItemDefinition> { ItemWood, ItemStone, ItemFiber, ItemFruit, ItemWater });
            EditorUtility.SetDirty(Database);
        }

        /// <summary>Crea el objeto solo si no existe, para conservar los ajustes de diseño hechos a mano.</summary>
        private static ItemDefinition Item(string file, string id, string name, string desc, ItemCategory cat, Color color,
            int stack, float weight, float hunger, float thirst)
        {
            string path = $"{LFEditorUtil.ItemsFolder}/{file}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item != null) return item;
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.EditorSetup(id, name, desc, cat, color, stack, weight, hunger, thirst);
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        // =================================================================== Vegetación

        private void CreateVegetation()
        {
            LFEditorUtil.EnsureFolder($"{LFEditorUtil.GeneratedPrefabs}/Vegetation");
            Mesh cone = SaveMesh(MeshKit.Cone(9, 0f, "PineCone"), "PineCone");
            Mesh trunkCone = SaveMesh(MeshKit.Cone(7, 0.45f, "TrunkTaper"), "TrunkTaper");
            var blobs = new List<Mesh>();
            for (int i = 0; i < 4; i++) blobs.Add(SaveMesh(MeshKit.Blob(100 + i, 0.35f, 1, "Canopy" + i), "Canopy" + i));

            // Pino (tierras altas y ladera del volcán).
            var k = new MeshKit(2);
            k.Add(trunkCone, 0, Vector3.zero, Quaternion.identity, new Vector3(0.55f, 10f, 0.55f));
            for (int i = 0; i < 5; i++)
            {
                float y = 3f + i * 1.7f, s = 4.4f - i * 0.75f;
                k.Add(cone, 1, new Vector3(0f, y, 0f), Quaternion.Euler(0f, i * 23f, 0f), new Vector3(s, 2.9f, s));
            }
            Pine = TreePrefab("Tree_Pine", SaveMesh(k.Build("Tree_Pine"), "Tree_Pine"), new[] { Bark, PineLeaves }, 0.3f, 6f);

            // Encino (bosque mixto de montaña).
            k = new MeshKit(2);
            k.Add(trunkCone, 0, Vector3.zero, Quaternion.identity, new Vector3(0.8f, 5f, 0.8f));
            k.Add(MeshKit.Cylinder, 0, new Vector3(0.7f, 4f, 0f), Quaternion.Euler(0, 0, -40), new Vector3(0.3f, 1.2f, 0.3f));
            k.Add(MeshKit.Cylinder, 0, new Vector3(-0.6f, 4.3f, 0.3f), Quaternion.Euler(20, 0, 45), new Vector3(0.25f, 1.1f, 0.25f));
            k.Add(blobs[0], 1, new Vector3(0f, 6.4f, 0f), Quaternion.identity, new Vector3(5.5f, 4f, 5.5f));
            k.Add(blobs[1], 1, new Vector3(1.8f, 5.6f, 0.6f), Quaternion.Euler(0, 40, 0), new Vector3(3.6f, 3f, 3.6f));
            k.Add(blobs[2], 1, new Vector3(-1.7f, 5.8f, -0.4f), Quaternion.Euler(0, 80, 0), new Vector3(3.8f, 3f, 3.8f));
            k.Add(blobs[3], 1, new Vector3(0.2f, 7.8f, -0.8f), Quaternion.identity, new Vector3(3.2f, 2.6f, 3.2f));
            Mesh oakMesh = SaveMesh(k.Build("Tree_Oak"), "Tree_Oak");
            Oak = TreePrefab("Tree_Oak", oakMesh, new[] { Bark, OakLeaves }, 0.4f, 5f);
            CloudTree = TreePrefab("Tree_CloudForest", oakMesh, new[] { DarkWood, MossLeaves }, 0.4f, 5f);

            // Árbol tropical tipo ceiba (tierras bajas).
            k = new MeshKit(2);
            k.Add(trunkCone, 0, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 11f, 1.1f));
            for (int i = 0; i < 4; i++)
                k.Add(MeshKit.Cube, 0, Quaternion.Euler(0, i * 90f + 20f, 0) * new Vector3(0.6f, 0.7f, 0f),
                    Quaternion.Euler(0, i * 90f + 20f, 0), new Vector3(1.2f, 1.4f, 0.18f));
            k.Add(blobs[1], 1, new Vector3(0f, 11.5f, 0f), Quaternion.identity, new Vector3(9f, 3.2f, 9f));
            k.Add(blobs[2], 1, new Vector3(2.8f, 10.8f, 1f), Quaternion.identity, new Vector3(5f, 2.4f, 5f));
            k.Add(blobs[3], 1, new Vector3(-2.6f, 10.9f, -1.2f), Quaternion.identity, new Vector3(5.5f, 2.6f, 5.5f));
            Tropical = TreePrefab("Tree_Tropical", SaveMesh(k.Build("Tree_Tropical"), "Tree_Tropical"), new[] { Bark, TropicalLeaves }, 0.5f, 6f);

            // Palmera (costa).
            k = new MeshKit(2);
            Vector3 p = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                Vector3 next = p + new Vector3(0.18f * i * 0.35f, 1.45f, 0f);
                Vector3 dir = next - p;
                k.Add(MeshKit.Cylinder, 0, (p + next) * 0.5f, Quaternion.FromToRotation(Vector3.up, dir),
                    new Vector3(0.38f - i * 0.03f, dir.magnitude * 0.5f, 0.38f - i * 0.03f));
                p = next;
            }
            for (int i = 0; i < 9; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, i * 40f, 0f) * Quaternion.Euler(25f + (i % 2) * 15f, 0f, 0f);
                k.Add(MeshKit.Cube, 1, p + rot * new Vector3(0f, 0f, 1.4f), rot, new Vector3(0.7f, 0.05f, 3f));
            }
            for (int i = 0; i < 3; i++)
                k.Add(MeshKit.Sphere, 0, p + Quaternion.Euler(0, i * 120f, 0) * new Vector3(0.3f, -0.3f, 0f), Quaternion.identity, Vector3.one * 0.3f);
            Palm = TreePrefab("Tree_Palm", SaveMesh(k.Build("Tree_Palm"), "Tree_Palm"), new[] { Bark, PalmLeaves }, 0.25f, 4f);

            // Arbusto (sin colisión).
            k = new MeshKit(1);
            k.Add(blobs[0], 0, new Vector3(0f, 0.6f, 0f), Quaternion.identity, new Vector3(1.8f, 1.3f, 1.8f));
            k.Add(blobs[2], 0, new Vector3(0.7f, 0.45f, 0.3f), Quaternion.Euler(0, 60, 0), new Vector3(1.3f, 1f, 1.3f));
            k.Add(blobs[3], 0, new Vector3(-0.6f, 0.5f, -0.4f), Quaternion.identity, new Vector3(1.2f, 1f, 1.2f));
            Bush = TreePrefab("Bush", SaveMesh(k.Build("Bush"), "Bush"), new[] { BushLeaves }, 0f, 0f);
        }

        private static Mesh SaveMesh(Mesh mesh, string name) =>
            LFEditorUtil.SaveAsset(mesh, $"{LFEditorUtil.GeneratedMeshes}/{name}.asset");

        private static GameObject TreePrefab(string name, Mesh mesh, Material[] materials, float trunkRadius, float colliderHeight)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            if (trunkRadius > 0f)
            {
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = trunkRadius;
                col.height = colliderHeight;
                col.center = new Vector3(0f, colliderHeight * 0.5f, 0f);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{LFEditorUtil.GeneratedPrefabs}/Vegetation/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private void CreateRocks()
        {
            for (int i = 0; i < 4; i++)
                RockMeshes.Add(SaveMesh(MeshKit.Blob(500 + i, 0.8f, 1, "Rock" + i), "Rock" + i));
            LFEditorUtil.EnsureFolder($"{LFEditorUtil.GeneratedPrefabs}/Vegetation");
        }

        // =================================================================== Recursos

        private void CreateResourcePrefabs()
        {
            string dir = $"{LFEditorUtil.GeneratedPrefabs}/Resources";
            LFEditorUtil.EnsureFolder(dir);

            // Madera: troncos y ramas apilados.
            var k = new MeshKit(1);
            for (int i = 0; i < 4; i++)
                k.Add(MeshKit.Cylinder, 0, new Vector3((i - 1.5f) * 0.28f, 0.16f + (i % 2) * 0.24f, 0f),
                    Quaternion.Euler(0f, 8f * i, 90f), new Vector3(0.26f, 0.8f, 0.26f));
            k.Add(MeshKit.Cylinder, 0, new Vector3(0f, 0.12f, 0.45f), Quaternion.Euler(10f, 60f, 90f), new Vector3(0.1f, 0.7f, 0.1f));
            WoodNode = ResourcePrefab(dir, "Resource_Madera", SaveMesh(k.Build("Res_Wood"), "Res_Wood"), new[] { Bark }, ItemWood,
                "Recoger", 2, 4, 3, 240f, new Vector3(1.4f, 0.6f, 1.2f));

            // Piedra: grupo de rocas.
            k = new MeshKit(1);
            k.Add(RockMeshes[0], 0, new Vector3(0f, 0.25f, 0f), Quaternion.identity, new Vector3(0.9f, 0.6f, 0.8f));
            k.Add(RockMeshes[1], 0, new Vector3(0.5f, 0.15f, 0.3f), Quaternion.Euler(0, 50, 0), new Vector3(0.5f, 0.35f, 0.5f));
            k.Add(RockMeshes[2], 0, new Vector3(-0.45f, 0.12f, -0.25f), Quaternion.identity, new Vector3(0.45f, 0.3f, 0.4f));
            StoneNode = ResourcePrefab(dir, "Resource_Piedra", SaveMesh(k.Build("Res_Stone"), "Res_Stone"), new[] { Rock }, ItemStone,
                "Recoger", 1, 3, 4, 300f, new Vector3(1.4f, 0.6f, 1.2f));

            // Maguey (agave): roseta de hojas.
            k = new MeshKit(1);
            for (int i = 0; i < 14; i++)
            {
                float yaw = i * 137.5f;
                float tilt = 25f + (i % 3) * 18f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                k.Add(MeshKit.Cube, 0, rot * new Vector3(0f, 0.55f, 0f), rot, new Vector3(0.16f, 1.1f - (i % 4) * 0.12f, 0.05f));
            }
            FiberNode = ResourcePrefab(dir, "Resource_Maguey", SaveMesh(k.Build("Res_Agave"), "Res_Agave"), new[] { Agave }, ItemFiber,
                "Cortar", 1, 3, 3, 360f, new Vector3(1.6f, 1.1f, 1.6f));

            // Arbusto de jocotes.
            k = new MeshKit(2);
            k.Add(MeshKit.Cylinder, 0, new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(0.12f, 0.5f, 0.12f));
            Mesh blob = AssetDatabase.LoadAssetAtPath<Mesh>($"{LFEditorUtil.GeneratedMeshes}/Canopy0.asset");
            k.Add(blob, 1, new Vector3(0f, 1.3f, 0f), Quaternion.identity, new Vector3(1.8f, 1.4f, 1.8f));
            var fruitKit = new MeshKit(1);
            var rnd = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                Vector3 d = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.6f - 0.1f, (float)rnd.NextDouble() - 0.5f).normalized;
                fruitKit.Add(MeshKit.Sphere, 0, new Vector3(0f, 1.3f, 0f) + Vector3.Scale(d, new Vector3(0.9f, 0.68f, 0.9f)), Quaternion.identity, Vector3.one * 0.14f);
            }
            var fruitMesh = SaveMesh(fruitKit.Build("Res_JocoteFruits"), "Res_JocoteFruits");
            var bushMesh = SaveMesh(k.Build("Res_JocoteBush"), "Res_JocoteBush");
            FruitNode = FruitPrefab(dir, bushMesh, fruitMesh);

            // Manantial de agua dulce (inagotable).
            k = new MeshKit(2);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                k.Add(RockMeshes[i % 4], 0, new Vector3(Mathf.Cos(a) * 0.75f, 0.1f, Mathf.Sin(a) * 0.75f),
                    Quaternion.Euler(0, i * 47f, 0), new Vector3(0.45f, 0.3f, 0.4f));
            }
            Mesh disc = SaveMesh(MeshKit.Disc(0.7f, 0.7f, 16, "SpringDisc"), "SpringDisc");
            k.Add(disc, 1, new Vector3(0f, 0.08f, 0f), Quaternion.identity, Vector3.one);
            WaterNode = ResourcePrefab(dir, "Resource_Manantial", SaveMesh(k.Build("Res_Spring"), "Res_Spring"), new[] { Rock, Lake }, ItemWater,
                "Llenar", 1, 1, 0, 0f, new Vector3(1.8f, 0.25f, 1.8f));
        }

        private static GameObject ResourcePrefab(string dir, string name, Mesh mesh, Material[] mats, ItemDefinition item,
            string verb, int min, int max, int harvests, float respawn, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = mats;
            var col = visual.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
            go.AddComponent<ResourceNode>().EditorSetup(item, verb, min, max, harvests, respawn, visual);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private GameObject FruitPrefab(string dir, Mesh bush, Mesh fruits)
        {
            var go = new GameObject("Resource_Jocotes");
            var plant = new GameObject("Plant");
            plant.transform.SetParent(go.transform, false);
            plant.AddComponent<MeshFilter>().sharedMesh = bush;
            plant.AddComponent<MeshRenderer>().sharedMaterials = new[] { Bark, BushLeaves };
            var col = plant.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 2f, 1.6f);
            col.center = new Vector3(0f, 1f, 0f);

            // Solo los frutos desaparecen al agotarse; el arbusto se queda.
            var fruit = new GameObject("Fruits");
            fruit.transform.SetParent(go.transform, false);
            fruit.AddComponent<MeshFilter>().sharedMesh = fruits;
            fruit.AddComponent<MeshRenderer>().sharedMaterial = Fruit;
            var fcol = fruit.AddComponent<SphereCollider>();
            fcol.center = new Vector3(0f, 1.3f, 0f);
            fcol.radius = 1.05f;

            go.AddComponent<ResourceNode>().EditorSetup(ItemFruit, "Recolectar", 2, 4, 2, 300f, fruit);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/Resource_Jocotes.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
