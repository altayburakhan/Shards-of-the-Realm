using System.Collections.Generic;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Birleştirme ekranındaki yuvalar: envanterden en fazla 3 parşömen seçilir,
    /// bir türden envanterde olandan fazlası seçilemez. 2-3 seçiliyken gönderilebilir.
    /// </summary>
    public class ScrollSelection
    {
        private readonly ScrollInventory inventory;
        private readonly List<ScrollDefinition> slots = new List<ScrollDefinition>();

        public ScrollSelection(ScrollInventory inventory)
        {
            this.inventory = inventory;
        }

        public IReadOnlyList<ScrollDefinition> Items => slots;
        public int Count => slots.Count;
        public bool IsFull => slots.Count >= ScrollInventory.MaxCombine;
        public bool CanSubmit => ScrollInventory.IsValidSelectionSize(slots.Count);

        public int SelectedCountOf(string id)
        {
            var count = 0;
            foreach (var slot in slots)
            {
                if (slot.id == id)
                    count++;
            }
            return count;
        }

        /// <summary>Envanterde olup henüz seçilmemiş adet.</summary>
        public int RemainingOf(ScrollDefinition scroll) =>
            scroll == null ? 0 : inventory.CountOf(scroll.id) - SelectedCountOf(scroll.id);

        public bool CanAdd(ScrollDefinition scroll) => !IsFull && RemainingOf(scroll) > 0;

        public bool TryAdd(ScrollDefinition scroll)
        {
            if (!CanAdd(scroll))
                return false;
            slots.Add(scroll);
            return true;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= slots.Count)
                return false;
            slots.RemoveAt(index);
            return true;
        }

        public void Clear() => slots.Clear();
    }
}
