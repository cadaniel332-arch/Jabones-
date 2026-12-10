using System;
using System.Collections.Generic;
using LastFrontier.CameraSystem;
using LastFrontier.Controls;
using LastFrontier.Core;
using LastFrontier.World;
using UnityEngine;
using UnityEngine.UI;

namespace LastFrontier.UI
{
    /// <summary>
    /// Mapa de la región "Tierra Verde": textura generada del terreno real, iconos de los puntos de
    /// interés (descubiertos en color, no descubiertos atenuados), posición y orientación del jugador,
    /// brújula, leyenda y escala. Admite arrastrar para desplazar y botones/rueda para el zoom.
    /// </summary>
    public class MapUI : MonoBehaviour
    {
        [Serializable]
        public struct TypeIcon
        {
            public POIType type;
            public Sprite icon;
        }

        [Header("Mundo")]
        [Tooltip("Esquina suroeste (X, Z) del área que cubre la textura del mapa.")]
        [SerializeField] private Vector2 worldMin = new Vector2(-512f, -512f);
        [SerializeField] private float worldSize = 1024f;
        [SerializeField] private Transform player;
        [SerializeField] private CameraRig cameraRig;

        [Header("Interfaz")]
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform mapContent;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform markerContainer;
        [SerializeField] private GameObject markerTemplate;
        [SerializeField] private TypeIcon[] icons = new TypeIcon[0];
        [SerializeField] private Text discoveredText;
        [Tooltip("Etiquetas de la barra de escala (0, mitad, total) y metros que mide la barra con zoom 1.")]
        [SerializeField] private Text[] scaleLabels = new Text[0];
        [SerializeField] private float scaleBarMeters = 400f;

        [Header("Zoom")]
        [SerializeField] private float minZoom = 1f;
        [SerializeField] private float maxZoom = 3f;

        private readonly List<(WorldPOI poi, RectTransform rt, Image icon, Text label)> markers =
            new List<(WorldPOI, RectTransform, Image, Text)>();
        private float zoom = 1f;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            if (root != null) root.SetActive(false);
            if (markerTemplate != null) markerTemplate.SetActive(false);
        }

        private void Update()
        {
            bool toggle = DesktopInput.MapPressed();
            if (MobileInput.Instance != null) toggle |= MobileInput.Instance.Consume(MobileAction.Map);
            if (toggle && !GameState.IsPaused) Toggle();

            if (!IsOpen) return;
            UpdatePlayerMarker();
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) SetZoom(zoom + Mathf.Sign(scroll) * 0.25f);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f) SetZoom(zoom + Mathf.Sign(scroll) * 0.25f);
#endif
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (root == null || IsOpen) return;
            root.SetActive(true);
            GameState.PushModal();
            BuildMarkers();
            SetZoom(1f);
            UpdatePlayerMarker();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            GameState.PopModal();
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        public void ZoomIn() => SetZoom(zoom + 0.5f);
        public void ZoomOut() => SetZoom(zoom - 0.5f);

        /// <summary>Desplaza el mapa (llamado por MapDragArea).</summary>
        public void Pan(Vector2 delta)
        {
            if (mapContent == null) return;
            mapContent.anchoredPosition += delta;
            ClampPan();
        }

        private void SetZoom(float value)
        {
            zoom = Mathf.Clamp(value, minZoom, maxZoom);
            if (mapContent == null) return;
            mapContent.localScale = new Vector3(zoom, zoom, 1f);
            // Los iconos mantienen su tamaño en pantalla.
            foreach (var m in markers) m.rt.localScale = Vector3.one / zoom;
            if (playerMarker != null) playerMarker.localScale = Vector3.one / zoom;
            if (zoom <= minZoom + 0.001f) mapContent.anchoredPosition = Vector2.zero;
            ClampPan();
            UpdateScaleLabels();
        }

        private void UpdateScaleLabels()
        {
            if (scaleLabels == null || scaleLabels.Length < 3) return;
            float total = scaleBarMeters / zoom;
            if (scaleLabels[0] != null) scaleLabels[0].text = "0";
            if (scaleLabels[1] != null) scaleLabels[1].text = Mathf.RoundToInt(total * 0.5f).ToString();
            if (scaleLabels[2] != null) scaleLabels[2].text = Mathf.RoundToInt(total) + " m";
        }

        private void ClampPan()
        {
            Vector2 size = mapContent.rect.size;
            Vector2 limit = size * (zoom - 1f) * 0.5f;
            Vector2 p = mapContent.anchoredPosition;
            mapContent.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -limit.x, limit.x), Mathf.Clamp(p.y, -limit.y, limit.y));
        }

        private Vector2 WorldToMap(Vector3 world)
        {
            Vector2 size = mapContent.rect.size;
            float u = (world.x - worldMin.x) / worldSize;
            float v = (world.z - worldMin.y) / worldSize;
            return new Vector2((u - 0.5f) * size.x, (v - 0.5f) * size.y);
        }

        private void UpdatePlayerMarker()
        {
            if (player == null || playerMarker == null || mapContent == null) return;
            playerMarker.anchoredPosition = WorldToMap(player.position);
            float heading = cameraRig != null && cameraRig.IsFirstPerson ? cameraRig.Yaw : player.eulerAngles.y;
            playerMarker.localRotation = Quaternion.Euler(0f, 0f, -heading);
            playerMarker.SetAsLastSibling();
        }

        private void BuildMarkers()
        {
            if (markerTemplate == null || markerContainer == null) return;
            foreach (var m in markers) if (m.rt != null) Destroy(m.rt.gameObject);
            markers.Clear();

            int discovered = 0, total = 0;
            foreach (var poi in WorldPOI.All)
            {
                total++;
                if (poi.Discovered) discovered++;
                if (!poi.Discovered && !poi.VisibleBeforeDiscovery) continue;

                var go = Instantiate(markerTemplate, markerContainer);
                go.name = "Marker_" + poi.Id;
                go.SetActive(true);
                var rt = (RectTransform)go.transform;
                rt.anchoredPosition = WorldToMap(poi.transform.position);
                var icon = go.GetComponentInChildren<Image>();
                var label = go.GetComponentInChildren<Text>();
                if (icon != null)
                {
                    icon.sprite = IconFor(poi.Type);
                    icon.color = poi.Discovered ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                }
                if (label != null)
                {
                    label.text = poi.Discovered ? poi.DisplayName : "???";
                    label.color = poi.Discovered ? Color.white : new Color(1f, 1f, 1f, 0.6f);
                }
                markers.Add((poi, rt, icon, label));
            }

            if (discoveredText != null) discoveredText.text = $"Lugares descubiertos: {discovered}/{total}";
        }

        private Sprite IconFor(POIType type)
        {
            foreach (var i in icons) if (i.type == type) return i.icon;
            return icons.Length > 0 ? icons[0].icon : null;
        }

#if UNITY_EDITOR
        public void EditorSetWorld(Vector2 min, float size)
        {
            worldMin = min;
            worldSize = size;
        }
#endif
    }
}
