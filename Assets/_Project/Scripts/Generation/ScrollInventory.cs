using System;
using System.Collections.Generic;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Oyuncunun parşömenleri. Sınırsız birikir; çıkışta 2 veya 3 tanesi birleştirilip harcanır.
    /// Parşömenler id'lerine göre tanınır (aynı id = aynı tür).
    /// </summary>
    public class ScrollInventory
    {
        public const int MinCombine = 2;
        public const int MaxCombine = ScrollCombiner.MaxScrolls;

        private readonly List<ScrollDefinition> items = new List<ScrollDefinition>();

        public event Action Changed;

        public IReadOnlyList<ScrollDefinition> Items => items;
        public int Count => items.Count;

        /// <summary>Çıkışta birleştirme ekranı açılmalı mı?</summary>
        public bool CanCombine => items.Count >= MinCombine;

        public static bool IsValidSelectionSize(int count) => count >= MinCombine && count <= MaxCombine;

        public void Add(ScrollDefinition scroll, int amount = 1)
        {
            if (scroll == null)
                throw new ArgumentNullException(nameof(scroll));
            if (amount <= 0)
                return;

            for (var i = 0; i < amount; i++)
                items.Add(scroll);
            Changed?.Invoke();
        }

        public int CountOf(string id)
        {
            var count = 0;
            foreach (var item in items)
            {
                if (item.id == id)
                    count++;
            }
            return count;
        }

        public int CountOf(ScrollDefinition scroll) => scroll == null ? 0 : CountOf(scroll.id);

        /// <summary>Seçimdeki her parşömen envanterde (tekrarlar dahil) var mı?</summary>
        public bool Contains(IReadOnlyList<ScrollDefinition> selection)
        {
            if (selection == null)
                return false;

            var needed = new Dictionary<string, int>();
            foreach (var scroll in selection)
            {
                if (scroll == null)
                    return false;
                needed.TryGetValue(scroll.id, out var n);
                needed[scroll.id] = n + 1;
            }

            foreach (var pair in needed)
            {
                if (CountOf(pair.Key) < pair.Value)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Geçerli bir seçimi (2-3 parşömen, hepsi envanterde) harcar ve true döner.
        /// Geçersizse hiçbir şeyi değiştirmez ve false döner.
        /// </summary>
        public bool TryConsume(IReadOnlyList<ScrollDefinition> selection)
        {
            if (selection == null || !IsValidSelectionSize(selection.Count) || !Contains(selection))
                return false;

            foreach (var scroll in selection)
            {
                var index = items.FindIndex(item => item.id == scroll.id);
                items.RemoveAt(index);
            }

            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            if (items.Count == 0)
                return;
            items.Clear();
            Changed?.Invoke();
        }

        /// <summary>Türlere göre gruplanmış liste, id'ye göre sıralı (ekranda her zaman aynı sıra).</summary>
        public List<(ScrollDefinition scroll, int count)> Grouped()
        {
            var groups = new List<(ScrollDefinition scroll, int count)>();
            foreach (var item in items)
            {
                var index = groups.FindIndex(g => g.scroll.id == item.id);
                if (index >= 0)
                    groups[index] = (groups[index].scroll, groups[index].count + 1);
                else
                    groups.Add((item, 1));
            }

            groups.Sort((a, b) => string.CompareOrdinal(a.scroll.id, b.scroll.id));
            return groups;
        }
    }
}
