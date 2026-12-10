using System.Collections;
using LastFrontier.Core;
using LastFrontier.Inventory;
using LastFrontier.Player;
using UnityEngine;

namespace LastFrontier.World
{
    /// <summary>
    /// Recurso recolectable del mundo (madera, piedra, fibra, frutos, agua...).
    /// Emite GameEvents.ItemGathered: el inventario de la Fase 2 solo tendrá que suscribirse.
    /// Se agota tras varias recolecciones y reaparece con el tiempo.
    /// </summary>
    public class ResourceNode : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private string actionVerb = "Recoger";
        [Min(1)] [SerializeField] private int minYield = 1;
        [Min(1)] [SerializeField] private int maxYield = 3;
        [Tooltip("0 = inagotable (p. ej. una fuente de agua).")]
        [Min(0)] [SerializeField] private int harvestsBeforeDepleted = 3;
        [Tooltip("Segundos para reaparecer. 0 = no reaparece.")]
        [Min(0f)] [SerializeField] private float respawnSeconds = 240f;
        [Tooltip("Objeto visual que se oculta al agotarse. Si está vacío se usa este mismo objeto.")]
        [SerializeField] private GameObject visualRoot;

        private int harvestsLeft;
        private bool depleted;
        private float respawnAt;
        private Vector3 baseScale;
        private Coroutine punch;

        public ItemDefinition Item => item;
        public bool IsDepleted => depleted;
        public string InteractionPrompt => item != null ? $"{actionVerb} {item.DisplayName}" : actionVerb;
        public Transform InteractionPoint => transform;

        private void Awake()
        {
            harvestsLeft = harvestsBeforeDepleted;
            baseScale = (visualRoot != null ? visualRoot.transform : transform).localScale;
        }

        public bool CanInteract(PlayerInteraction interactor) => !depleted && item != null;

        public void Interact(PlayerInteraction interactor)
        {
            if (!CanInteract(interactor)) return;

            int amount = Random.Range(minYield, Mathf.Max(minYield, maxYield) + 1);
            GameEvents.RaiseItemGathered(item, amount);

            if (harvestsBeforeDepleted > 0)
            {
                harvestsLeft--;
                if (harvestsLeft <= 0)
                {
                    Deplete();
                    return;
                }
            }

            if (punch != null) StopCoroutine(punch);
            punch = StartCoroutine(Punch());
        }

        private void Deplete()
        {
            depleted = true;
            SetVisible(false);
            if (respawnSeconds > 0f)
            {
                respawnAt = Time.time + respawnSeconds;
            }
        }

        private void Update()
        {
            if (!depleted || respawnSeconds <= 0f || Time.time < respawnAt) return;
            depleted = false;
            harvestsLeft = harvestsBeforeDepleted;
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            GameObject root = visualRoot != null ? visualRoot : gameObject;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = visible;
        }

        private IEnumerator Punch()
        {
            Transform t = visualRoot != null ? visualRoot.transform : transform;
            const float duration = 0.18f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float k = 1f - Mathf.Sin(time / duration * Mathf.PI) * 0.12f;
                t.localScale = baseScale * k;
                yield return null;
            }
            t.localScale = baseScale;
            punch = null;
        }

#if UNITY_EDITOR
        public void EditorSetup(ItemDefinition newItem, string verb, int min, int max, int harvests, float respawn, GameObject visual)
        {
            item = newItem;
            actionVerb = verb;
            minYield = min;
            maxYield = max;
            harvestsBeforeDepleted = harvests;
            respawnSeconds = respawn;
            visualRoot = visual;
        }
#endif
    }
}
