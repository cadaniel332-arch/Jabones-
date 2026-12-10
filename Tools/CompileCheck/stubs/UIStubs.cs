// Stubs mínimos de la API de uGUI / URP / Input System para comprobar la compilación fuera de Unity.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityEngine.EventSystems
{
    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public class BaseEventData { }
    public class PointerEventData : BaseEventData
    {
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public int pointerId { get; set; }
        public Camera pressEventCamera => null;
    }
    public class UIBehaviour : MonoBehaviour { }
    public class EventSystem : UIBehaviour { }
    public abstract class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;
    public abstract class Graphic : UIBehaviour
    {
        public virtual Color color { get; set; }
        public bool raycastTarget { get; set; }
        public RectTransform rectTransform => null;
    }
    public abstract class MaskableGraphic : Graphic { }
    public class Image : MaskableGraphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public Sprite sprite { get; set; }
        public Type type { get; set; }
    }
    public class RawImage : MaskableGraphic { public Texture texture { get; set; } public Rect uvRect { get; set; } }
    public class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public virtual string text { get; set; }
        public int fontSize { get; set; }
        public TextAnchor alignment { get; set; }
        public FontStyle fontStyle { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
    }
    public abstract class BaseMeshEffect : UIBehaviour { }
    public class Shadow : BaseMeshEffect { public Color effectColor { get; set; } public Vector2 effectDistance { get; set; } }
    public class Outline : Shadow { }
    public struct ColorBlock { public Color highlightedColor { get; set; } public Color pressedColor { get; set; } public Color disabledColor { get; set; } }
    public class Selectable : UIBehaviour { public Graphic targetGraphic { get; set; } public ColorBlock colors { get; set; } public bool interactable { get; set; } }
    public class Button : Selectable { public class ButtonClickedEvent : UnityEvent { } public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent(); }
    public class Slider : Selectable
    {
        public class SliderEvent : UnityEvent<float> { }
        public float minValue { get; set; } public float maxValue { get; set; } public bool wholeNumbers { get; set; }
        public SliderEvent onValueChanged { get; set; } = new SliderEvent();
        public RectTransform fillRect { get; set; } public RectTransform handleRect { get; set; }
        public void SetValueWithoutNotify(float v) { }
    }
    public class Toggle : Selectable
    {
        public class ToggleEvent : UnityEvent<bool> { }
        public ToggleEvent onValueChanged { get; set; } = new ToggleEvent();
        public void SetIsOnWithoutNotify(bool v) { }
    }
    public class Dropdown : Selectable
    {
        public class DropdownEvent : UnityEvent<int> { }
        public DropdownEvent onValueChanged { get; set; } = new DropdownEvent();
        public void ClearOptions() { } public void AddOptions(List<string> o) { }
        public void SetValueWithoutNotify(int v) { } public void RefreshShownValue() { }
    }
    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; } public float matchWidthOrHeight { get; set; }
    }
    public class GraphicRaycaster : UIBehaviour { }
    public class RectMask2D : UIBehaviour { }
    public class LayoutElement : UIBehaviour { public float preferredWidth { get; set; } public float preferredHeight { get; set; } }
    public abstract class LayoutGroup : UIBehaviour { public RectOffset padding { get; set; } public TextAnchor childAlignment { get; set; } }
    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; } public bool childControlWidth { get; set; } public bool childControlHeight { get; set; }
        public bool childForceExpandWidth { get; set; } public bool childForceExpandHeight { get; set; }
    }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public static class DefaultControls
    {
        public struct Resources { public Sprite standard, background, inputField, knob, checkmark, dropdown, mask; }
        public static GameObject CreateSlider(Resources r) => null;
        public static GameObject CreateToggle(Resources r) => null;
        public static GameObject CreateDropdown(Resources r) => null;
    }
}

namespace UnityEngine.Rendering.Universal
{
    public class ScriptableRendererData : ScriptableObject { }
    public class UniversalRendererData : ScriptableRendererData { }
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData d = null) => null;
        public float shadowDistance { get; set; } public int shadowCascadeCount { get; set; }
        public int msaaSampleCount { get; set; } public bool supportsHDR { get; set; }
        public override RenderPipeline CreatePipeline() => null;
    }
}
