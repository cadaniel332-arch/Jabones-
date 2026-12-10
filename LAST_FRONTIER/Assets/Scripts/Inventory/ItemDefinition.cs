using UnityEngine;

namespace LastFrontier.Inventory
{
    public enum ItemCategory
    {
        NaturalResource = 0,
        Tool = 1,
        Food = 2,
        Material = 3,
        Special = 4
    }

    /// <summary>
    /// Datos configurables de un objeto (ScriptableObject). Crear con:
    /// Assets > Create > Last Frontier > Item.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Last Frontier/Item", order = 0)]
    public class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string id = "item_id";
        [SerializeField] private string displayName = "Objeto";
        [TextArea] [SerializeField] private string description = "";
        [SerializeField] private ItemCategory category = ItemCategory.NaturalResource;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color uiColor = Color.white;
        [Min(1)] [SerializeField] private int maxStack = 20;
        [Min(0f)] [SerializeField] private float weight = 0.5f;

        [Header("Valores de supervivencia (Fase 2)")]
        [SerializeField] private float hungerRestore;
        [SerializeField] private float thirstRestore;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public ItemCategory Category => category;
        public Sprite Icon => icon;
        public Color UiColor => uiColor;
        public int MaxStack => maxStack;
        public float Weight => weight;
        public float HungerRestore => hungerRestore;
        public float ThirstRestore => thirstRestore;

#if UNITY_EDITOR
        /// <summary>Usado por las herramientas de generación del editor.</summary>
        public void EditorSetup(string newId, string newName, string newDescription, ItemCategory newCategory,
            Color color, int stack, float newWeight, float hunger, float thirst)
        {
            id = newId;
            displayName = newName;
            description = newDescription;
            category = newCategory;
            uiColor = color;
            maxStack = stack;
            weight = newWeight;
            hungerRestore = hunger;
            thirstRestore = thirst;
        }
#endif
    }
}
