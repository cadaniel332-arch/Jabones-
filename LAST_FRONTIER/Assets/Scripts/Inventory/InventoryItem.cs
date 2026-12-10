using System;
using UnityEngine;

namespace LastFrontier.Inventory
{
    /// <summary>Una pila de objetos dentro del inventario (se usará en la Fase 2).</summary>
    [Serializable]
    public class InventoryItem
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private int quantity;

        public ItemDefinition Item => item;
        public int Quantity => quantity;
        public bool IsFull => item != null && quantity >= item.MaxStack;

        public InventoryItem(ItemDefinition item, int quantity)
        {
            this.item = item;
            this.quantity = Mathf.Max(0, quantity);
        }

        /// <summary>Añade hasta llenar la pila y devuelve lo que sobra.</summary>
        public int Add(int amount)
        {
            if (item == null) return amount;
            int space = item.MaxStack - quantity;
            int added = Mathf.Clamp(amount, 0, space);
            quantity += added;
            return amount - added;
        }

        public int Remove(int amount)
        {
            int removed = Mathf.Clamp(amount, 0, quantity);
            quantity -= removed;
            return removed;
        }
    }
}
