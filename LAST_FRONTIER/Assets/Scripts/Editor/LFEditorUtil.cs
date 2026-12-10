using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.EditorTools
{
    /// <summary>Utilidades comunes de las herramientas de generación (carpetas, materiales, texturas).</summary>
    public static class LFEditorUtil
    {
        public const string GeneratedArt = "Assets/Art/Generated";
        public const string GeneratedTextures = "Assets/Art/Generated/Textures";
        public const string GeneratedMeshes = "Assets/Art/Generated/Meshes";
        public const string GeneratedIcons = "Assets/UI/Generated";
        public const string GeneratedMaterials = "Assets/Materials/Generated";
        public const string GeneratedPrefabs = "Assets/Prefabs/Generated";
        public const string GeneratedEnvironment = "Assets/Environment/Generated";
        public const string ItemsFolder = "Assets/ScriptableObjects/Items";
        public const string ScenesFolder = "Assets/Scenes";

        public static readonly string[] ProjectFolders =
        {
            "Assets/Art", "Assets/Characters", "Assets/Environment", "Assets/Materials", "Assets/Audio",
            "Assets/Animations", "Assets/Prefabs", "Assets/Scenes", "Assets/ScriptableObjects", "Assets/UI",
            "Assets/Documentation", "Assets/Settings",
            GeneratedArt, GeneratedTextures, GeneratedMeshes, GeneratedIcons, GeneratedMaterials,
            GeneratedPrefabs, GeneratedEnvironment, ItemsFolder
        };

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static void EnsureProjectFolders()
        {
            foreach (var f in ProjectFolders) EnsureFolder(f);
        }

        /// <summary>Borra y recrea las carpetas de contenido generado (no toca el contenido hecho a mano).</summary>
        public static void CleanGeneratedFolders()
        {
            foreach (var f in new[] { GeneratedArt, GeneratedIcons, GeneratedMaterials, GeneratedPrefabs, GeneratedEnvironment })
                if (AssetDatabase.IsValidFolder(f)) AssetDatabase.DeleteAsset(f);
            EnsureProjectFolders();
        }

        public static T SaveAsset<T>(T asset, string path) where T : Object
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---------------------------------------------------------------- Materiales

        public static bool IsURP => GraphicsSettings.defaultRenderPipeline != null &&
                                    GraphicsSettings.defaultRenderPipeline.GetType().Name.Contains("Universal");

        public static Shader LitShader()
        {
            Shader s = IsURP ? Shader.Find("Universal Render Pipeline/Lit") : null;
            return s != null ? s : Shader.Find("Standard");
        }

        public static Material CreateMaterial(string name, Color color, float smoothness = 0.15f, Texture2D texture = null,
            float metallic = 0f)
        {
            var mat = new Material(LitShader()) { name = name, enableInstancing = true };
            SetColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (texture != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            }
            return SaveAsset(mat, $"{GeneratedMaterials}/{name}.mat");
        }

        public static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        /// <summary>Material transparente (agua). Funciona con URP Lit y con Standard.</summary>
        public static Material CreateTransparentMaterial(string name, Color color, float smoothness)
        {
            var mat = new Material(LitShader()) { name = name, enableInstancing = true };
            SetColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetShaderPassEnabled("DepthOnly", false);
                mat.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
            return SaveAsset(mat, $"{GeneratedMaterials}/{name}.mat");
        }

        public static Material CreateParticleMaterial(string name, Texture2D texture, Color color)
        {
            Shader shader = IsURP ? Shader.Find("Universal Render Pipeline/Particles/Unlit") : null;
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            SetColor(mat, color);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
            return SaveAsset(mat, $"{GeneratedMaterials}/{name}.mat");
        }

        // ---------------------------------------------------------------- Texturas

        /// <summary>Guarda una textura como PNG dentro del proyecto y devuelve el asset importado.</summary>
        public static Texture2D SavePng(Texture2D tex, string assetPath, bool sprite = false, bool alpha = false,
            bool mipmaps = true, int maxSize = 2048, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            EnsureFolder(Path.GetDirectoryName(assetPath));
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer != null)
            {
                importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = alpha;
                importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.mipmapEnabled = mipmaps && !sprite;
                importer.maxTextureSize = maxSize;
                importer.wrapMode = wrap;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        public static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

        public static Font DefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        // ---------------------------------------------------------------- Serialización

        /// <summary>Asigna un campo serializado (aunque sea privado) por nombre. Avisa si no existe.</summary>
        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Last Frontier] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefs(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray)
            {
                Debug.LogError($"[Last Frontier] Lista '{field}' no encontrada en {target.GetType().Name}.");
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Last Frontier] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Last Frontier] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Ruido

        public static float Fbm(float x, float y, int octaves, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x + i * 17.31f, y + i * 9.73f) * amp;
                norm += amp;
                amp *= gain;
                x *= lacunarity;
                y *= lacunarity;
            }
            return sum / norm;
        }

        public static float Ridged(float x, float y, int octaves)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x + i * 31.7f, y + i * 11.1f) * 2f - 1f);
                sum += n * n * amp;
                norm += amp;
                amp *= 0.5f;
                x *= 2f;
                y *= 2f;
            }
            return sum / norm;
        }

        public static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
