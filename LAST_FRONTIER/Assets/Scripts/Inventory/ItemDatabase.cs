using System.Collections.Generic;
using UnityEngine;

namespace LastFrontier.Inventory
{
    /// <summary>Catálogo de todos los objetos del juego. Permite buscarlos por id (guardado/carga).</summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Last Frontier/Item Database", order = 1)]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        private Dictionary<string, ItemDefinition> lookup;

        public IReadOnlyList<ItemDefinition> Items => items;

        public ItemDefinition GetById(string id)
        {
            if (lookup == null || lookup.Count != items.Count)
            {
                lookup = new Dictionary<string, ItemDefinition>();
                foreach (var item in items)
                    if (item != null && !lookup.ContainsKey(item.Id)) lookup.Add(item.Id, item);
            }
            return id != null && lookup.TryGetValue(id, out var result) ? result : null;
        }

#if UNITY_EDITOR
        public void EditorSetItems(List<ItemDefinition> newItems)
        {
            items = newItems;
            lookup = null;
        }
#endif
    }
}
