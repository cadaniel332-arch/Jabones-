using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Configuración técnica del proyecto (Fase 1, paso 1) y validación.
    /// Menú: Last Frontier > 1. Configurar proyecto (Android) / Validar proyecto.
    /// </summary>
    public static class ProjectSetup
    {
        public const string CompanyName = "Last Frontier Studio";
        public const string ProductName = "Last Frontier";
        public const string BundleId = "com.lastfrontier.game";
        public const string Version = "0.1.0";

        [MenuItem("Last Frontier/1. Configurar proyecto (Android)", priority = 1)]
        public static void Configure()
        {
            LFEditorUtil.EnsureProjectFolders();

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);

            // Orientación horizontal.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Compilación comercial: IL2CPP + ARM64.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Render: espacio lineal, Vulkan con OpenGL ES 3 como respaldo.
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.gpuSkinning = true;

            EnsureUrp();
            TuneUrpForMobile();
            bool inputChanged = SetActiveInputHandlingBoth();

            AssetDatabase.SaveAssets();
            Debug.Log("[Last Frontier] Proyecto configurado: " + BundleId + ", IL2CPP, ARM64, horizontal, URP.");

            if (inputChanged && EditorUtility.DisplayDialog("Last Frontier",
                    "Se cambió 'Active Input Handling' a 'Both' (teclado + táctil). Unity necesita reiniciarse para aplicarlo.\n\n¿Reiniciar ahora?",
                    "Reiniciar", "Más tarde"))
            {
                EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) &&
                EditorUtility.DisplayDialog("Last Frontier", "¿Cambiar la plataforma activa a Android ahora? (puede tardar unos minutos)", "Cambiar", "Después"))
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
        }

        /// <summary>Activa "Both" (Input Manager clásico + Input System). Devuelve true si cambió.</summary>
        private static bool SetActiveInputHandlingBoth()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 2) return false;
            prop.intValue = 2; // 0 = clásico, 1 = Input System, 2 = ambos
            so.ApplyModifiedProperties();
            return true;
        }

        private static void EnsureUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            // Proyecto abierto sin plantilla URP: crea un Pipeline Asset con Universal Renderer.
            var rendererData = ScriptableObject.CreateInstance<UnityEngine.Rendering.Universal.UniversalRendererData>();
            LFEditorUtil.EnsureFolder("Assets/Settings");
            AssetDatabase.CreateAsset(rendererData, "Assets/Settings/LF_UniversalRenderer.asset");
            var asset = UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(asset, "Assets/Settings/LF_URP_Mobile.asset");
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log("[Last Frontier] Se creó y asignó un URP Asset (Assets/Settings/LF_URP_Mobile.asset).");
        }

        /// <summary>Ajustes de rendimiento para Android de gama media en el URP activo.</summary>
        private static void TuneUrpForMobile()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.shadowDistance = 60f;
            urp.shadowCascadeCount = 1;
            urp.msaaSampleCount = 2;
            urp.supportsHDR = false;
            EditorUtility.SetDirty(urp);
        }

        // =================================================================== Validación

        [MenuItem("Last Frontier/Validar proyecto", priority = 30)]
        public static void Validate()
        {
            var ok = new List<string>();
            var warn = new List<string>();

            void Check(bool condition, string good, string bad)
            {
                if (condition) ok.Add(good);
                else warn.Add(bad);
            }

            Check(Application.unityVersion.StartsWith("6000"), "Unity 6 (" + Application.unityVersion + ")",
                "Versión de Unity " + Application.unityVersion + ": se recomienda Unity 6 LTS (6000.x).");
            Check(LFEditorUtil.IsURP, "Universal Render Pipeline activo", "URP no está activo (ejecuta '1. Configurar proyecto').");
            Check(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == BundleId, "Identificador " + BundleId,
                "Identificador Android distinto de " + BundleId);
            Check(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP, "IL2CPP",
                "Scripting Backend Android no es IL2CPP");
            Check((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64", "ARM64 no está activado");
            Check(!PlayerSettings.allowedAutorotateToPortrait, "Orientación horizontal", "La orientación vertical está permitida");

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            var input = assets.Length > 0 ? new SerializedObject(assets[0]).FindProperty("activeInputHandler") : null;
            Check(input != null && input.intValue == 2, "Active Input Handling: Both", "Active Input Handling no es 'Both'");

            Check(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android), "Módulo Android instalado",
                "Falta Android Build Support (Unity Hub > Installs > Add modules)");

            string[] scenes = { SceneBuilder.BootPath, SceneBuilder.MenuPath, SceneBuilder.SurvivalPath };
            foreach (var s in scenes)
                Check(System.IO.File.Exists(s), "Escena " + System.IO.Path.GetFileName(s), "Falta la escena " + s + " (ejecuta '2. Generar mundo y escenas')");
            Check(EditorBuildSettings.scenes.Length >= 3 && EditorBuildSettings.scenes[0].path == SceneBuilder.BootPath,
                "Build Settings: Boot es la primera escena", "Build Settings: Boot debe ser la escena 0");

            var sb = new StringBuilder();
            sb.AppendLine("[Last Frontier] Validación del proyecto");
            foreach (var o in ok) sb.AppendLine("  OK   " + o);
            foreach (var w in warn) sb.AppendLine("  !!   " + w);
            if (warn.Count == 0) Debug.Log(sb.ToString());
            else Debug.LogWarning(sb.ToString());
            EditorUtility.DisplayDialog("Last Frontier",
                warn.Count == 0 ? "Todo correcto (" + ok.Count + " comprobaciones)." : warn.Count + " aviso(s). Revisa la consola.", "OK");
        }
    }
}
