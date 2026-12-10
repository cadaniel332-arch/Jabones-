using System.Collections.Generic;
using System.Linq;
using LastFrontier.CameraSystem;
using LastFrontier.Controls;
using LastFrontier.Core;
using LastFrontier.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Menú "Last Frontier" del editor. Genera el contenido del prototipo y las tres escenas
    /// (Boot, MainMenu, SurvivalPrototype) con toda la jerarquía y referencias ya conectadas.
    /// </summary>
    public static class SceneBuilder
    {
        public const string BootPath = LFEditorUtil.ScenesFolder + "/Boot.unity";
        public const string MenuPath = LFEditorUtil.ScenesFolder + "/MainMenu.unity";
        public const string SurvivalPath = LFEditorUtil.ScenesFolder + "/SurvivalPrototype.unity";

        [MenuItem("Last Frontier/2. Generar mundo y escenas", priority = 2)]
        public static void BuildAllMenu()
        {
            if (!EditorUtility.DisplayDialog("Last Frontier",
                    "Se generará la isla \"Tierra Verde\" y se sobrescribirán las escenas Boot, MainMenu y SurvivalPrototype, " +
                    "además del contenido de las carpetas 'Generated'.\n\nLos objetos (ScriptableObjects) existentes se conservan.\n\n¿Continuar?",
                    "Generar", "Cancelar"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }

        [MenuItem("Last Frontier/3. Abrir Boot y jugar", priority = 3)]
        public static void PlayFromBoot()
        {
            if (!System.IO.File.Exists(BootPath))
            {
                EditorUtility.DisplayDialog("Last Frontier", "Primero ejecuta 'Last Frontier > 2. Generar mundo y escenas'.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(BootPath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Last Frontier/Abrir SurvivalPrototype", priority = 20)]
        public static void OpenSurvival()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() && System.IO.File.Exists(SurvivalPath))
                EditorSceneManager.OpenScene(SurvivalPath);
        }

        [MenuItem("Last Frontier/Borrar progreso guardado (PlayerPrefs)", priority = 40)]
        public static void ClearPrefs()
        {
            if (!EditorUtility.DisplayDialog("Last Frontier", "¿Borrar configuración y lugares descubiertos guardados?", "Borrar", "Cancelar")) return;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[Last Frontier] PlayerPrefs borrados.");
        }

        public static void BuildAll()
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                AssetDatabase.StartAssetEditing();
                LFEditorUtil.CleanGeneratedFolders();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            try
            {
                EditorUtility.DisplayProgressBar("Last Frontier", "Generando arte provisional...", 0f);
                var art = new ArtFactory();
                art.CreateAll();

                Texture2D map = BuildSurvivalScene(art);
                BuildMenuScene(art, map);
                BuildBootScene();
                RegisterScenes();

                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(SurvivalPath);
                Debug.Log($"[Last Frontier] Mundo y escenas generados en {timer.Elapsed.TotalSeconds:0.0} s. " +
                          "Pulsa 'Last Frontier > 3. Abrir Boot y jugar' o Play en SurvivalPrototype.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // =================================================================== SurvivalPrototype

        private static Texture2D BuildSurvivalScene(ArtFactory art)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "SurvivalPrototype";

            // ----- Environment
            var environment = new GameObject("Environment").transform;
            var lighting = new GameObject("Lighting").transform;
            lighting.SetParent(environment, false);
            SetupLighting(lighting);

            var island = new IslandBuilder(art);
            island.Build(environment);

            new GameObject("Trees").transform.SetParent(environment, false);  // árboles: instancias del Terrain
            new GameObject("Grass").transform.SetParent(environment, false);  // hierba: detalles del Terrain
            var structures = new GameObject("Structures").transform;
            structures.SetParent(environment, false);
            new StructureBuilder(art, island, structures).BuildAll();

            var resources = new GameObject("Resources").transform;
            resources.SetParent(environment, false);
            var pois = new GameObject("PointsOfInterest").transform;
            pois.SetParent(environment, false);
            island.Populate(environment, resources, pois);
            // Los "Rocks" se crean dentro de Populate.

            // ----- Player
            Vector3 spawn = island.Ground(IslandLayout.Spawn) + Vector3.up * 0.1f;
            Vector2 toLake = IslandLayout.Lake - IslandLayout.Spawn;
            float spawnYaw = Mathf.Atan2(toLake.x, toLake.y) * Mathf.Rad2Deg;
            var player = BuildPlayer(art, spawn, spawnYaw, out Transform model, out Renderer[] modelRenderers);

            // ----- Camera
            var cameraSystem = new GameObject("CameraSystem").transform;
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(cameraSystem, false);
            camGo.transform.position = spawn + new Vector3(0f, 2f, -4f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 900f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<CameraRig>();
            var modeManager = camGo.AddComponent<CameraModeManager>();

            // ----- GameSystems
            var systems = new GameObject("GameSystems").transform;
            var input = new GameObject("MobileInput");
            input.transform.SetParent(systems, false);
            input.AddComponent<MobileInput>();

            // ----- Referencias del jugador y la cámara
            var motor = player.GetComponent<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var anim = player.GetComponent<PlayerAnimation>();
            LFEditorUtil.SetRef(motor, "cameraRig", rig);
            LFEditorUtil.SetRef(rig, "target", player.transform);
            LFEditorUtil.SetRef(rig, "motor", motor);
            LFEditorUtil.SetRef(interaction, "cameraRig", rig);
            LFEditorUtil.SetRef(interaction, "viewCamera", cam);
            LFEditorUtil.SetRef(anim, "motor", motor);
            LFEditorUtil.SetRef(anim, "proceduralModel", model);
            LFEditorUtil.SetRef(modeManager, "cameraRig", rig);
            LFEditorUtil.SetRefs(modeManager, "hideInFirstPerson", modelRenderers.Cast<Object>().ToArray());

            // ----- UI
            var ui = UIFactory.BuildGameplayUI(art, interaction, player.transform, rig);
            LFEditorUtil.SetRef(modeManager, "firstPersonCrosshair", ui.Crosshair.gameObject);
            UIFactory.CreateEventSystem();

            EditorSceneManager.SaveScene(scene, SurvivalPath);
            return island.MapTexture;
        }

        private static void SetupLighting(Transform parent)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader) { name = "M_Sky" };
                sky.SetFloat("_SunSize", 0.04f);
                sky.SetFloat("_AtmosphereThickness", 1.05f);
                sky.SetColor("_SkyTint", new Color(0.45f, 0.58f, 0.72f));
                sky.SetColor("_GroundColor", new Color(0.35f, 0.42f, 0.42f));
                sky.SetFloat("_Exposure", 1.2f);
                RenderSettings.skybox = LFEditorUtil.SaveAsset(sky, $"{LFEditorUtil.GeneratedMaterials}/M_Sky.mat");
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.55f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.27f, 0.25f, 0.2f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0028f;
            RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.8f);
        }

        private static GameObject BuildPlayer(ArtFactory art, Vector3 position, float yaw, out Transform model, out Renderer[] renderers)
        {
            var player = new GameObject("Player") { tag = "Player" };
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.05f;
            cc.minMoveDistance = 0f;

            // Modelo provisional: excursionista con chaqueta naranja y mochila.
            var modelGo = new GameObject("CharacterModel");
            modelGo.transform.SetParent(player.transform, false);
            model = modelGo.transform;
            var parts = new List<Renderer>
            {
                Part(PrimitiveType.Capsule, "Torso", model, new Vector3(0f, 1.15f, 0f), new Vector3(0.62f, 0.42f, 0.42f), art.PlayerJacket),
                Part(PrimitiveType.Capsule, "LegL", model, new Vector3(-0.13f, 0.45f, 0f), new Vector3(0.22f, 0.45f, 0.22f), art.PlayerPants),
                Part(PrimitiveType.Capsule, "LegR", model, new Vector3(0.13f, 0.45f, 0f), new Vector3(0.22f, 0.45f, 0.22f), art.PlayerPants),
                Part(PrimitiveType.Capsule, "ArmL", model, new Vector3(-0.38f, 1.12f, 0f), new Vector3(0.17f, 0.36f, 0.17f), art.PlayerJacket),
                Part(PrimitiveType.Capsule, "ArmR", model, new Vector3(0.38f, 1.12f, 0f), new Vector3(0.17f, 0.36f, 0.17f), art.PlayerJacket),
                Part(PrimitiveType.Sphere, "Head", model, new Vector3(0f, 1.62f, 0f), new Vector3(0.3f, 0.33f, 0.3f), art.PlayerSkin),
                Part(PrimitiveType.Cube, "Backpack", model, new Vector3(0f, 1.18f, -0.3f), new Vector3(0.45f, 0.55f, 0.22f), art.PlayerPack),
                Part(PrimitiveType.Cube, "Cap", model, new Vector3(0f, 1.78f, 0.05f), new Vector3(0.32f, 0.08f, 0.38f), art.PlayerPack)
            };
            renderers = parts.ToArray();

            player.AddComponent<PlayerMotor>();
            player.AddComponent<PlayerInteraction>();
            player.AddComponent<PlayerAnimation>();
            return player;
        }

        private static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        // =================================================================== MainMenu y Boot

        private static void BuildMenuScene(ArtFactory art, Texture2D map)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.08f, 0.1f);
            camGo.AddComponent<AudioListener>();
            UIFactory.BuildMainMenu(art, map, IslandLayout.Pois.Select(p => p.Id).ToArray());
            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        private static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("BootCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            new GameObject("Bootstrap").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, BootPath);
        }

        private static void RegisterScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(SurvivalPath, true)
            };
        }
    }
}
