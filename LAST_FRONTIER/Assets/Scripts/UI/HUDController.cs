using System.Collections.Generic;
using System.Text;
using LastFrontier.Core;
using LastFrontier.Inventory;
using LastFrontier.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LastFrontier.UI
{
    /// <summary>
    /// HUD de juego: aviso de interacción, notificaciones ("+2 Madera", lugares descubiertos),
    /// registro de recursos recolectados en la sesión (provisional hasta el inventario) y FPS.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;

        [Header("Interacción")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Text promptText;
        [SerializeField] private CanvasGroup interactButtonGroup;

        [Header("Notificaciones")]
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private Text toastText;
        [SerializeField] private float toastDuration = 2.2f;

        [Header("Registro de recursos (provisional)")]
        [SerializeField] private Text resourceTallyText;

        [Header("Rendimiento")]
        [SerializeField] private Text fpsText;

        private readonly Queue<string> toastQueue = new Queue<string>();
        private readonly Dictionary<ItemDefinition, int> tally = new Dictionary<ItemDefinition, int>();
        private readonly List<ItemDefinition> tallyOrder = new List<ItemDefinition>();
        private float toastTimer;
        private float fpsTimer;
        private int fpsFrames;

        private void OnEnable()
        {
            GameEvents.ItemGathered += OnItemGathered;
            GameEvents.Notification += EnqueueToast;
            GameSettings.Changed += OnSettingsChanged;
            if (interaction != null) interaction.TargetChanged += OnTargetChanged;
            OnTargetChanged(interaction != null ? interaction.CurrentTarget : null);
            OnSettingsChanged();
            RefreshTally();
            if (toastGroup != null) toastGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            GameEvents.ItemGathered -= OnItemGathered;
            GameEvents.Notification -= EnqueueToast;
            GameSettings.Changed -= OnSettingsChanged;
            if (interaction != null) interaction.TargetChanged -= OnTargetChanged;
        }

        private void Update()
        {
            UpdateToast(Time.unscaledDeltaTime);
            UpdateFps(Time.unscaledDeltaTime);
        }

        private void OnTargetChanged(IInteractable target)
        {
            bool has = target != null;
            if (promptRoot != null) promptRoot.SetActive(has);
            if (has && promptText != null) promptText.text = target.InteractionPrompt;
            if (interactButtonGroup != null) interactButtonGroup.alpha = has ? 1f : 0.35f;
        }

        private void OnItemGathered(ItemDefinition item, int amount)
        {
            if (item == null) return;
            if (!tally.ContainsKey(item))
            {
                tally[item] = 0;
                tallyOrder.Add(item);
            }
            tally[item] += amount;
            EnqueueToast($"+{amount} {item.DisplayName}");
            RefreshTally();
        }

        private void RefreshTally()
        {
            if (resourceTallyText == null) return;
            if (tallyOrder.Count == 0)
            {
                resourceTallyText.text = "";
                return;
            }
            var sb = new StringBuilder("Recolectado\n");
            foreach (var item in tallyOrder) sb.Append(item.DisplayName).Append("  ").Append(tally[item]).Append('\n');
            resourceTallyText.text = sb.ToString().TrimEnd();
        }

        private void EnqueueToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (toastQueue.Count > 4) toastQueue.Dequeue();
            toastQueue.Enqueue(message);
        }

        private void UpdateToast(float dt)
        {
            if (toastGroup == null || toastText == null) return;
            if (toastTimer <= 0f)
            {
                if (toastQueue.Count == 0)
                {
                    toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, dt * 4f);
                    return;
                }
                toastText.text = toastQueue.Dequeue();
                toastTimer = toastQueue.Count > 0 ? toastDuration * 0.6f : toastDuration;
            }
            toastTimer -= dt;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 1f, dt * 8f);
        }

        private void OnSettingsChanged()
        {
            if (fpsText != null) fpsText.gameObject.SetActive(GameSettings.ShowFps);
        }

        private void UpdateFps(float dt)
        {
            if (fpsText == null || !fpsText.gameObject.activeSelf) return;
            fpsFrames++;
            fpsTimer += dt;
            if (fpsTimer < 0.5f) return;
            fpsText.text = Mathf.RoundToInt(fpsFrames / fpsTimer) + " FPS";
            fpsFrames = 0;
            fpsTimer = 0f;
        }
    }
}
