using LastFrontier.CameraSystem;
using LastFrontier.Controls;
using LastFrontier.Player;
using LastFrontier.UI;
using LastFrontier.World;
using UnityEditor;
using EventTools = UnityEditor.Events.UnityEventTools;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastFrontier.EditorTools
{
    /// <summary>Construye toda la interfaz (uGUI) de las escenas por código.</summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.07f, 0.86f);
        public static readonly Color Accent = new Color(0.96f, 0.62f, 0.16f);
        public static readonly Color ButtonDark = new Color(0f, 0f, 0f, 0.45f);
        public static readonly Color TextLight = new Color(0.96f, 0.95f, 0.9f);

        private static Font font;
        public static Font Font => font != null ? font : (font = LFEditorUtil.DefaultFont());

        // =================================================================== Básicos

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            return canvas;
        }

        public static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool raycast = true, bool sliced = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text AddText(RectTransform rt, string text, int size, TextAnchor align, Color color,
            FontStyle style = FontStyle.Normal, bool shadow = true)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.75f);
                s.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public static Text Label(Transform parent, string name, string text, int size, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Vector2 rectSize, TextAnchor align, Color color, FontStyle style = FontStyle.Normal)
        {
            return AddText(Rect(name, parent, anchor, pivot, pos, rectSize), text, size, align, color, style);
        }

        public static Button MenuButton(Transform parent, string name, string label, Sprite sprite, UnityAction action, Vector2 size,
            Color? color = null)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var img = AddImage(rt, sprite, color ?? new Color(0.12f, 0.14f, 0.12f, 0.92f), true, true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
            colors.pressedColor = new Color(0.85f, 0.6f, 0.25f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            btn.colors = colors;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;
            var txt = AddText(Stretch("Text", rt), label, Mathf.RoundToInt(size.y * 0.42f), TextAnchor.MiddleCenter, TextLight, FontStyle.Bold);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (action != null) EventTools.AddPersistentListener(btn.onClick, action);
            return btn;
        }

        /// <summary>Botón circular táctil con texto.</summary>
        public static RectTransform RoundButton(Transform parent, string name, string label, Sprite circle, Vector2 anchor, Vector2 pos, float size)
        {
            var rt = Rect(name, parent, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            AddImage(rt, circle, ButtonDark);
            var ring = Stretch("Ring", rt, 3f);
            AddImage(ring, circle, new Color(1f, 1f, 1f, 0.12f), false);
            var t = AddText(Stretch("Label", rt), label, Mathf.RoundToInt(size * 0.2f), TextAnchor.MiddleCenter, TextLight, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return rt;
        }

        public static VerticalLayoutGroup VerticalLayout(GameObject go, float spacing, TextAnchor align, RectOffset padding = null)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = false;
            v.childControlHeight = false;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            if (padding != null) v.padding = padding;
            return v;
        }

        private static DefaultControls.Resources Resources(ArtFactory art) => new DefaultControls.Resources
        {
            standard = art.RoundedRect,
            background = art.RoundedRect,
            inputField = art.RoundedRect,
            knob = art.Circle,
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };

        private static void FixFonts(GameObject root, int size = 30)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(true))
            {
                t.font = Font;
                t.fontSize = size;
                t.color = TextLight;
            }
        }

        // =================================================================== Configuración

        public static SettingsUI BuildSettingsPanel(Transform parent, ArtFactory art)
        {
            var panel = Rect("SettingsPanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 960f));
            AddImage(panel, art.RoundedRect, Panel, true, true);
            var settings = panel.gameObject.AddComponent<SettingsUI>();

            Label(panel, "Title", "CONFIGURACIÓN", 54, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f),
                new Vector2(900f, 70f), TextAnchor.MiddleCenter, Accent, FontStyle.Bold);

            var list = Rect("Rows", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(980f, 720f));
            VerticalLayout(list.gameObject, 14f, TextAnchor.UpperCenter);
            var res = Resources(art);

            (Slider, Text) SliderRow(string label)
            {
                var row = Rect("Row_" + label, list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 70f));
                Label(row, "Label", label, 32, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(380f, 60f), TextAnchor.MiddleLeft, TextLight);
                var sliderGo = DefaultControls.CreateSlider(res);
                sliderGo.transform.SetParent(row, false);
                var srt = (RectTransform)sliderGo.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f);
                srt.pivot = new Vector2(0f, 0.5f);
                srt.anchoredPosition = new Vector2(400f, 0f);
                srt.sizeDelta = new Vector2(420f, 36f);
                var slider = sliderGo.GetComponent<Slider>();
                var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
                if (fill != null) fill.color = Accent;
                var bg = sliderGo.transform.Find("Background");
                if (bg != null) bg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.2f);
                if (slider.handleRect != null) slider.handleRect.sizeDelta = new Vector2(44f, 0f);
                var value = Label(row, "Value", "", 30, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(130f, 60f), TextAnchor.MiddleRight, TextLight);
                return (slider, value);
            }

            Toggle ToggleRow(string label)
            {
                var row = Rect("Row_" + label, list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 60f));
                var go = DefaultControls.CreateToggle(res);
                go.transform.SetParent(row, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(10f, 0f);
                rt.offsetMax = Vector2.zero;
                var bgRt = (RectTransform)go.transform.Find("Background");
                if (bgRt != null)
                {
                    bgRt.anchorMin = bgRt.anchorMax = new Vector2(0f, 0.5f);
                    bgRt.pivot = new Vector2(0f, 0.5f);
                    bgRt.anchoredPosition = Vector2.zero;
                    bgRt.sizeDelta = new Vector2(48f, 48f);
                    var check = (RectTransform)bgRt.Find("Checkmark");
                    if (check != null) { check.anchorMin = Vector2.zero; check.anchorMax = Vector2.one; check.offsetMin = check.offsetMax = Vector2.zero; check.GetComponent<Image>().color = Accent; }
                }
                var lbl = go.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.text = label;
                    var lrt = lbl.rectTransform;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(70f, 0f);
                    lrt.offsetMax = Vector2.zero;
                    lbl.alignment = TextAnchor.MiddleLeft;
                }
                FixFonts(go, 32);
                return go.GetComponent<Toggle>();
            }

            var sens = SliderRow("Sensibilidad de cámara");
            var opacity = SliderRow("Transparencia controles");
            var scale = SliderRow("Tamaño de botones");
            var volume = SliderRow("Volumen");

            var qRow = Rect("Row_Calidad", list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 70f));
            Label(qRow, "Label", "Calidad gráfica", 32, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(380f, 60f), TextAnchor.MiddleLeft, TextLight);
            var ddGo = DefaultControls.CreateDropdown(res);
            ddGo.transform.SetParent(qRow, false);
            var ddRt = (RectTransform)ddGo.transform;
            ddRt.anchorMin = ddRt.anchorMax = new Vector2(0f, 0.5f);
            ddRt.pivot = new Vector2(0f, 0.5f);
            ddRt.anchoredPosition = new Vector2(400f, 0f);
            ddRt.sizeDelta = new Vector2(420f, 60f);
            ddGo.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.2f, 1f);
            var template = ddGo.transform.Find("Template");
            if (template != null)
            {
                ((RectTransform)template).sizeDelta = new Vector2(0f, 320f);
                template.GetComponent<Image>().color = new Color(0.15f, 0.16f, 0.15f, 1f);
                var item = template.Find("Viewport/Content/Item");
                if (item != null) ((RectTransform)item).sizeDelta = new Vector2(0f, 56f);
                var content = template.Find("Viewport/Content");
                if (content != null) ((RectTransform)content).sizeDelta = new Vector2(0f, 60f);
                var itemBg = template.Find("Viewport/Content/Item/Item Background");
                if (itemBg != null) itemBg.GetComponent<Image>().color = new Color(0.25f, 0.27f, 0.25f, 1f);
            }
            FixFonts(ddGo, 30);

            var invert = ToggleRow("Invertir eje vertical");
            var fp = ToggleRow("Empezar en primera persona");
            var fps = ToggleRow("Mostrar FPS");

            var back = MenuButton(panel, "BackButton", "GUARDAR Y VOLVER", art.RoundedRect, settings.Close, new Vector2(520f, 90f), new Color(0.55f, 0.33f, 0.08f, 0.95f));
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 30f);

            LFEditorUtil.SetRef(settings, "sensitivitySlider", sens.Item1);
            LFEditorUtil.SetRef(settings, "sensitivityValue", sens.Item2);
            LFEditorUtil.SetRef(settings, "opacitySlider", opacity.Item1);
            LFEditorUtil.SetRef(settings, "opacityValue", opacity.Item2);
            LFEditorUtil.SetRef(settings, "buttonScaleSlider", scale.Item1);
            LFEditorUtil.SetRef(settings, "buttonScaleValue", scale.Item2);
            LFEditorUtil.SetRef(settings, "volumeSlider", volume.Item1);
            LFEditorUtil.SetRef(settings, "volumeValue", volume.Item2);
            LFEditorUtil.SetRef(settings, "qualityDropdown", ddGo.GetComponent<Dropdown>());
            LFEditorUtil.SetRef(settings, "invertYToggle", invert);
            LFEditorUtil.SetRef(settings, "firstPersonToggle", fp);
            LFEditorUtil.SetRef(settings, "fpsToggle", fps);

            panel.gameObject.SetActive(false);
            return settings;
        }

        // =================================================================== HUD y controles táctiles

        public class GameplayUI
        {
            public RectTransform Crosshair;
            public HUDController Hud;
            public MapUI Map;
            public PauseMenu Pause;
        }

        public static GameplayUI BuildGameplayUI(ArtFactory art, PlayerInteraction interaction, Transform player, CameraRig rig)
        {
            var result = new GameplayUI();
            var canvas = CreateCanvas("Canvas");
            var safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Zona de cámara (detrás de todos los controles).
            var look = Stretch("LookArea", safe);
            AddImage(look, null, new Color(0f, 0f, 0f, 0f));
            look.gameObject.AddComponent<LookDragArea>();

            // ----- Controles
            var controls = Stretch("Controls", safe);
            var group = controls.gameObject.AddComponent<CanvasGroup>();

            var joy = Rect("Joystick", controls, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(250f, 250f), new Vector2(320f, 320f));
            AddImage(joy, art.Ring, new Color(1f, 1f, 1f, 0.55f));
            var handle = Rect("Handle", joy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
            AddImage(handle, art.Circle, new Color(1f, 1f, 1f, 0.65f), false);
            var vj = joy.gameObject.AddComponent<VirtualJoystick>();
            LFEditorUtil.SetRef(vj, "background", joy);
            LFEditorUtil.SetRef(vj, "handle", handle);

            var jump = RoundButton(controls, "JumpButton", "SALTAR", art.Circle, new Vector2(1f, 0f), new Vector2(-190f, 200f), 190f);
            SetAction(jump.gameObject.AddComponent<ActionButton>(), MobileAction.Jump);
            var sprint = RoundButton(controls, "SprintButton", "CORRER", art.Circle, new Vector2(1f, 0f), new Vector2(-420f, 150f), 150f);
            sprint.gameObject.AddComponent<SprintHoldButton>();
            var interact = RoundButton(controls, "InteractButton", "USAR", art.Circle, new Vector2(1f, 0f), new Vector2(-400f, 370f), 160f);
            SetAction(interact.gameObject.AddComponent<ActionButton>(), MobileAction.Interact);
            interact.GetComponent<Image>().color = new Color(0.45f, 0.28f, 0.05f, 0.65f);
            var interactGroup = interact.gameObject.AddComponent<CanvasGroup>();
            var crouch = RoundButton(controls, "CrouchButton", "AGACHAR", art.Circle, new Vector2(1f, 0f), new Vector2(-170f, 430f), 130f);
            SetAction(crouch.gameObject.AddComponent<ActionButton>(), MobileAction.Crouch);

            var pause = RoundButton(controls, "PauseButton", "II", art.Circle, new Vector2(1f, 1f), new Vector2(-80f, -80f), 110f);
            SetAction(pause.gameObject.AddComponent<ActionButton>(), MobileAction.Pause);
            var mapBtn = RoundButton(controls, "MapButton", "MAPA", art.Circle, new Vector2(1f, 1f), new Vector2(-210f, -80f), 110f);
            SetAction(mapBtn.gameObject.AddComponent<ActionButton>(), MobileAction.Map);
            var cam = RoundButton(controls, "CameraSwitchButton", "1P/3P", art.Circle, new Vector2(1f, 1f), new Vector2(-340f, -80f), 110f);
            SetAction(cam.gameObject.AddComponent<ActionButton>(), MobileAction.SwitchCamera);

            var appearance = controls.gameObject.AddComponent<ControlsAppearance>();
            LFEditorUtil.SetRef(appearance, "controlsGroup", group);
            LFEditorUtil.SetRefs(appearance, "scalableControls", new Object[] { joy, jump, sprint, interact, crouch, pause, mapBtn, cam });

            // ----- HUD
            var hudRoot = Stretch("HUD", safe);
            var crosshair = Rect("Crosshair", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
            AddImage(crosshair, art.Circle, new Color(1f, 1f, 1f, 0.85f), false);
            crosshair.gameObject.SetActive(false);
            result.Crosshair = crosshair;

            var prompt = Rect("InteractionPrompt", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(620f, 76f));
            AddImage(prompt, art.RoundedRect, Panel, false, true);
            var promptText = AddText(Stretch("Text", prompt, 8f), "Recoger", 34, TextAnchor.MiddleCenter, TextLight, FontStyle.Bold);
            prompt.gameObject.SetActive(false);

            var toast = Rect("Toast", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 70f));
            var toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;
            var toastText = AddText(toast, "", 40, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.6f), FontStyle.Bold);

            var tally = Label(hudRoot, "ResourceTally", "", 28, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(420f, 300f), TextAnchor.UpperLeft, TextLight);
            var fps = Label(hudRoot, "FPS", "", 26, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(240f, 40f), TextAnchor.UpperCenter, new Color(0.7f, 1f, 0.7f));

            var hint = Label(hudRoot, "DesktopHint", "WASD mover · Shift correr · Espacio saltar · C agachar · E usar · V cámara · M mapa · Esc pausa · Botón derecho: mirar",
                22, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1500f, 34f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            hint.gameObject.AddComponent<DesktopOnly>();

            var hud = hudRoot.gameObject.AddComponent<HUDController>();
            LFEditorUtil.SetRef(hud, "interaction", interaction);
            LFEditorUtil.SetRef(hud, "promptRoot", prompt.gameObject);
            LFEditorUtil.SetRef(hud, "promptText", promptText);
            LFEditorUtil.SetRef(hud, "interactButtonGroup", interactGroup);
            LFEditorUtil.SetRef(hud, "toastGroup", toastGroup);
            LFEditorUtil.SetRef(hud, "toastText", toastText);
            LFEditorUtil.SetRef(hud, "resourceTallyText", tally);
            LFEditorUtil.SetRef(hud, "fpsText", fps);
            result.Hud = hud;

            // ----- Mapa, pausa y configuración
            result.Map = BuildMap(safe, canvas, art, player, rig);

            var pauseRoot = Stretch("PauseLayer", safe);
            var pausePanel = Stretch("PausePanel", pauseRoot);
            AddImage(pausePanel, null, new Color(0f, 0f, 0f, 0.7f));
            var pauseMenu = pauseRoot.gameObject.AddComponent<PauseMenu>();
            Label(pausePanel, "Title", "PAUSA", 80, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(800f, 110f), TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            var buttons = Rect("Buttons", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 150f), new Vector2(560f, 400f));
            VerticalLayout(buttons.gameObject, 22f, TextAnchor.UpperCenter);
            MenuButton(buttons, "Resume", "REANUDAR", art.RoundedRect, pauseMenu.Resume, new Vector2(520f, 96f));
            MenuButton(buttons, "Settings", "CONFIGURACIÓN", art.RoundedRect, pauseMenu.OpenSettings, new Vector2(520f, 96f));
            MenuButton(buttons, "MainMenu", "MENÚ PRINCIPAL", art.RoundedRect, pauseMenu.GoToMainMenu, new Vector2(520f, 96f));
            var settings = BuildSettingsPanel(pauseRoot, art);
            LFEditorUtil.SetRef(pauseMenu, "pausePanel", pausePanel.gameObject);
            LFEditorUtil.SetRef(pauseMenu, "settings", settings);
            LFEditorUtil.SetRef(pauseMenu, "map", result.Map);
            pausePanel.gameObject.SetActive(false);
            result.Pause = pauseMenu;
            return result;
        }

        private static void SetAction(ActionButton button, MobileAction action) =>
            LFEditorUtil.SetEnum(button, "action", (int)action);

        // =================================================================== Mapa

        private static MapUI BuildMap(Transform parent, Canvas canvas, ArtFactory art, Transform player, CameraRig rig)
        {
            var layer = Stretch("MapLayer", parent);
            var map = layer.gameObject.AddComponent<MapUI>();

            var root = Stretch("MapRoot", layer);
            AddImage(root, null, new Color(0.04f, 0.17f, 0.26f, 1f));
            root.gameObject.AddComponent<RectMask2D>();
            var drag = root.gameObject.AddComponent<MapDragArea>();
            LFEditorUtil.SetRef(drag, "map", map);
            LFEditorUtil.SetRef(drag, "canvas", canvas);

            var content = Rect("MapContent", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 1040f));
            var raw = content.gameObject.AddComponent<RawImage>();
            raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{LFEditorUtil.GeneratedIcons}/Map_TierraVerde.png");
            raw.raycastTarget = false;

            var markers = Stretch("Markers", content);
            var template = Rect("MarkerTemplate", markers, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
            var icon = Rect("Icon", template, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            AddImage(icon, art.Icons["poi"], Color.white, false);
            var lbl = Label(template, "Label", "Lugar", 26, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(320f, 40f), TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            var outline = lbl.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var playerMarker = Rect("PlayerMarker", markers, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            AddImage(playerMarker, art.Icons["player"], Color.white, false);

            // Título (como el mapa de referencia).
            Label(root, "TitleLast", "LAST", 64, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -20f), new Vector2(500f, 76f), TextAnchor.UpperLeft, TextLight, FontStyle.Bold);
            Label(root, "TitleFrontier", "FRONTIER", 84, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -86f), new Vector2(560f, 96f), TextAnchor.UpperLeft, Accent, FontStyle.Bold);
            Label(root, "Tagline", "SOBREVIVE · EXPLORA · DESCUBRE", 24, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -186f), new Vector2(560f, 34f), TextAnchor.UpperLeft, TextLight);

            // Brújula.
            var compass = Rect("Compass", root, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-120f, -130f), new Vector2(140f, 140f));
            AddImage(compass, art.Icons["compass"], Color.white, false);
            Label(compass, "N", "N", 36, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(60f, 44f), TextAnchor.LowerCenter, TextLight, FontStyle.Bold);

            // Leyenda.
            var legend = Rect("Legend", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 10f), new Vector2(330f, 470f));
            AddImage(legend, art.RoundedRect, new Color(0.08f, 0.08f, 0.08f, 0.85f), false, true);
            Label(legend, "Title", "LEYENDA", 36, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(300f, 50f), TextAnchor.MiddleCenter, TextLight, FontStyle.Bold);
            (string key, string text)[] entries =
            {
                ("player", "Tu ubicación"), ("settlement", "Refugio / Asentamiento"), ("camp", "Campamento"),
                ("resources", "Recursos"), ("fauna", "Fauna"), ("poi", "Punto de interés")
            };
            for (int i = 0; i < entries.Length; i++)
            {
                float y = -80f - i * 56f;
                var ic = Rect("Icon_" + entries[i].key, legend, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, y), new Vector2(42f, 42f));
                AddImage(ic, art.Icons[entries[i].key], Color.white, false);
                Label(legend, "Text_" + entries[i].key, entries[i].text, 24, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(78f, y), new Vector2(240f, 40f), TextAnchor.MiddleLeft, TextLight);
            }
            var trail = Rect("TrailSample", legend, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, -80f - 6 * 56f), new Vector2(40f, 5f));
            AddImage(trail, null, new Color(0.93f, 0.86f, 0.68f), false);
            Label(legend, "Text_trail", "Sendero", 24, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(78f, -80f - 6 * 56f), new Vector2(240f, 40f), TextAnchor.MiddleLeft, TextLight);

            // Región.
            var region = Rect("Region", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(480f, 190f));
            AddImage(region, art.RoundedRect, new Color(0.08f, 0.08f, 0.08f, 0.85f), false, true);
            Label(region, "Title", "REGIÓN: TIERRA VERDE", 30, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(440f, 40f), TextAnchor.MiddleLeft, Accent, FontStyle.Bold);
            Label(region, "Info", "Tamaño del mapa: Pequeño pero detallado\nClima: Tropical y montañoso\nDificultad: Moderada", 24,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -60f), new Vector2(440f, 110f), TextAnchor.UpperLeft, TextLight);
            var discovered = Label(region, "Discovered", "", 22, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 8f), new Vector2(440f, 30f), TextAnchor.LowerLeft, new Color(1f, 0.85f, 0.55f));

            // Escala (a zoom 1: 1040 px = 1024 m).
            var scale = Rect("ScaleBar", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(406f, 70f));
            var bar = Rect("Bar", scale, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(406f, 6f));
            AddImage(bar, null, Color.white, false);
            string[] marks = { "0", "200", "400 m" };
            var scaleLabels = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var tick = Rect("Tick" + i, scale, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(i * 203f, 10f), new Vector2(4f, 22f));
                AddImage(tick, null, Color.white, false);
                scaleLabels[i] = Label(scale, "Mark" + i, marks[i], 24, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(i * 203f, 34f), new Vector2(120f, 32f), TextAnchor.LowerCenter, TextLight, FontStyle.Bold);
            }

            // Botones del mapa.
            var close = RoundButton(root, "CloseButton", "X", art.Circle, new Vector2(1f, 1f), new Vector2(-300f, -110f), 100f);
            EventTools.AddPersistentListener(close.gameObject.AddComponent<Button>().onClick, map.Close);
            var zoomIn = RoundButton(root, "ZoomIn", "+", art.Circle, new Vector2(1f, 0f), new Vector2(-470f, 160f), 90f);
            EventTools.AddPersistentListener(zoomIn.gameObject.AddComponent<Button>().onClick, map.ZoomIn);
            var zoomOut = RoundButton(root, "ZoomOut", "−", art.Circle, new Vector2(1f, 0f), new Vector2(-370f, 160f), 90f);
            EventTools.AddPersistentListener(zoomOut.gameObject.AddComponent<Button>().onClick, map.ZoomOut);

            // Referencias.
            LFEditorUtil.SetRef(map, "player", player);
            LFEditorUtil.SetRef(map, "cameraRig", rig);
            LFEditorUtil.SetRef(map, "root", root.gameObject);
            LFEditorUtil.SetRef(map, "mapContent", content);
            LFEditorUtil.SetRef(map, "playerMarker", playerMarker);
            LFEditorUtil.SetRef(map, "markerContainer", markers);
            LFEditorUtil.SetRef(map, "markerTemplate", template.gameObject);
            LFEditorUtil.SetRef(map, "discoveredText", discovered);
            LFEditorUtil.SetRefs(map, "scaleLabels", scaleLabels);
            map.EditorSetWorld(IslandLayout.WorldMin, IslandLayout.TerrainSize);

            var so = new SerializedObject(map);
            var icons = so.FindProperty("icons");
            var types = (POIType[])System.Enum.GetValues(typeof(POIType));
            icons.arraySize = types.Length;
            for (int i = 0; i < types.Length; i++)
            {
                var el = icons.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("type").enumValueIndex = (int)types[i];
                el.FindPropertyRelative("icon").objectReferenceValue = art.IconFor(types[i]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return map;
        }

        // =================================================================== Menú principal

        public static void BuildMainMenu(ArtFactory art, Texture2D mapTexture, string[] poiIds)
        {
            var canvas = CreateCanvas("Canvas");
            var safe = Stretch("SafeArea", canvas.transform);

            // Fondo: el mapa de la isla, oscurecido.
            var bg = Stretch("Background", canvas.transform);
            bg.SetAsFirstSibling();
            var raw = bg.gameObject.AddComponent<RawImage>();
            raw.texture = mapTexture;
            raw.color = new Color(0.55f, 0.6f, 0.58f);
            raw.uvRect = new Rect(0.05f, 0.18f, 0.9f, 0.64f);
            var shade = Stretch("Shade", canvas.transform);
            shade.SetSiblingIndex(1);
            AddImage(shade, null, new Color(0.02f, 0.05f, 0.04f, 0.55f), false);

            var menu = safe.gameObject.AddComponent<MainMenu>();

            var main = Stretch("MainPanel", safe);
            Label(main, "TitleLast", "LAST", 110, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -90f), new Vector2(900f, 130f), TextAnchor.UpperLeft, TextLight, FontStyle.Bold);
            Label(main, "TitleFrontier", "FRONTIER", 150, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -200f), new Vector2(1100f, 170f), TextAnchor.UpperLeft, Accent, FontStyle.Bold);
            Label(main, "Tagline", "SOBREVIVE · EXPLORA · DESCUBRE", 36, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(112f, -380f), new Vector2(1000f, 50f), TextAnchor.UpperLeft, TextLight);

            var buttons = Rect("Buttons", main, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 110f), new Vector2(600f, 560f));
            VerticalLayout(buttons.gameObject, 18f, TextAnchor.LowerLeft);
            var cont = MenuButton(buttons, "Continue", "CONTINUAR", art.RoundedRect, menu.ContinueGame, new Vector2(560f, 92f));
            MenuButton(buttons, "NewGame", "NUEVA PARTIDA", art.RoundedRect, menu.NewGame, new Vector2(560f, 92f), new Color(0.55f, 0.33f, 0.08f, 0.95f));
            MenuButton(buttons, "Settings", "CONFIGURACIÓN", art.RoundedRect, menu.OpenSettings, new Vector2(560f, 92f));
            MenuButton(buttons, "Credits", "CRÉDITOS", art.RoundedRect, menu.OpenCredits, new Vector2(560f, 92f));
            MenuButton(buttons, "Quit", "SALIR", art.RoundedRect, menu.Quit, new Vector2(560f, 92f));

            var version = Label(main, "Version", "", 24, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(700f, 40f), TextAnchor.LowerRight, new Color(1f, 1f, 1f, 0.6f));

            var credits = Rect("CreditsPanel", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f));
            AddImage(credits, art.RoundedRect, Panel, true, true);
            Label(credits, "Title", "CRÉDITOS", 56, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 70f), TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Label(credits, "Body",
                "LAST FRONTIER — Prototipo MVP 0.1\n\n" +
                "Dirección, diseño y desarrollo: equipo Last Frontier\n" +
                "Motor: Unity 6 LTS · Universal Render Pipeline\n\n" +
                "Región ficticia \"Tierra Verde\", inspirada en los paisajes de Guatemala.\n" +
                "La geografía es inventada y no representa ubicaciones reales.\n\n" +
                "Todo el arte del prototipo es provisional y se genera por código.",
                32, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(980f, 460f), TextAnchor.UpperCenter, TextLight);
            var back = MenuButton(credits, "Back", "VOLVER", art.RoundedRect, menu.ShowMain, new Vector2(420f, 90f));
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 30f);
            credits.gameObject.SetActive(false);

            var settings = BuildSettingsPanel(safe, art);

            LFEditorUtil.SetRef(menu, "mainPanel", main.gameObject);
            LFEditorUtil.SetRef(menu, "settings", settings);
            LFEditorUtil.SetRef(menu, "creditsPanel", credits.gameObject);
            LFEditorUtil.SetRef(menu, "continueButton", cont);
            LFEditorUtil.SetRef(menu, "versionText", version);
            menu.EditorSetPoiIds(poiIds);
            EditorUtility.SetDirty(menu);

            CreateEventSystem();
        }
    }
}
