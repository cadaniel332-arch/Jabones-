using System;
using System.Collections.Generic;
using LastFrontier.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LastFrontier.UI
{
    /// <summary>
    /// Panel de configuración compartido por el menú principal y el menú de pausa:
    /// sensibilidad, invertir eje Y, transparencia y tamaño de botones, calidad gráfica, volumen,
    /// cámara inicial y contador de FPS. Guarda al cerrar.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValue;
        [SerializeField] private Slider opacitySlider;
        [SerializeField] private Text opacityValue;
        [SerializeField] private Slider buttonScaleSlider;
        [SerializeField] private Text buttonScaleValue;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValue;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Toggle invertYToggle;
        [SerializeField] private Toggle firstPersonToggle;
        [SerializeField] private Toggle fpsToggle;

        public event Action Closed;

        private bool initialized;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;

            Setup(sensitivitySlider, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.SetLookSensitivity);
            Setup(opacitySlider, GameSettings.MinOpacity, GameSettings.MaxOpacity, GameSettings.SetControlsOpacity);
            Setup(buttonScaleSlider, GameSettings.MinButtonScale, GameSettings.MaxButtonScale, GameSettings.SetButtonScale);
            Setup(volumeSlider, 0f, 1f, GameSettings.SetMasterVolume);

            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
                qualityDropdown.onValueChanged.AddListener(GameSettings.SetQualityLevel);
            }
            if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(GameSettings.SetInvertY);
            if (firstPersonToggle != null) firstPersonToggle.onValueChanged.AddListener(GameSettings.SetStartInFirstPerson);
            if (fpsToggle != null) fpsToggle.onValueChanged.AddListener(GameSettings.SetShowFps);
        }

        private void OnEnable()
        {
            Initialize();
            GameSettings.Changed += RefreshLabels;
            Refresh();
        }

        private void OnDisable() => GameSettings.Changed -= RefreshLabels;

        public void Open() => gameObject.SetActive(true);

        public void Close()
        {
            GameSettings.Save();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private static void Setup(Slider slider, float min, float max, UnityEngine.Events.UnityAction<float> onChange)
        {
            if (slider == null) return;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(onChange);
        }

        private void Refresh()
        {
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(GameSettings.LookSensitivity);
            if (opacitySlider != null) opacitySlider.SetValueWithoutNotify(GameSettings.ControlsOpacity);
            if (buttonScaleSlider != null) buttonScaleSlider.SetValueWithoutNotify(GameSettings.ButtonScale);
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (qualityDropdown != null)
            {
                int q = GameSettings.QualityLevel >= 0 ? GameSettings.QualityLevel : QualitySettings.GetQualityLevel();
                qualityDropdown.SetValueWithoutNotify(q);
                qualityDropdown.RefreshShownValue();
            }
            if (invertYToggle != null) invertYToggle.SetIsOnWithoutNotify(GameSettings.InvertY);
            if (firstPersonToggle != null) firstPersonToggle.SetIsOnWithoutNotify(GameSettings.StartInFirstPerson);
            if (fpsToggle != null) fpsToggle.SetIsOnWithoutNotify(GameSettings.ShowFps);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (sensitivityValue != null) sensitivityValue.text = GameSettings.LookSensitivity.ToString("0.0") + "x";
            if (opacityValue != null) opacityValue.text = Mathf.RoundToInt(GameSettings.ControlsOpacity * 100f) + "%";
            if (buttonScaleValue != null) buttonScaleValue.text = Mathf.RoundToInt(GameSettings.ButtonScale * 100f) + "%";
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
        }
    }
}
