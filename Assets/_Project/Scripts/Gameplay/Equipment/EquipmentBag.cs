using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Oyuncunun çantası (run boyunca): Columns x Rows hücre, her hücrede bir parça ve tieri ya da boşluk. Yerden alınan
    /// parçalar buraya girer (EquipmentPickup); menüde sürükle-bırakla takılır, çıkarılır, yer değiştirir. Kılıç elden
    /// boşa çıkarılamaz, yalnızca başka bir kılıçla yer değiştirir.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class EquipmentBag : MonoBehaviour
    {
        public const int Columns = 6;
        /// <summary>SHA-250: 4 sıra (24) dar geliyordu, sürekli eşya atılıyordu; 16 sıra (96) bir koşuda dolmaz. Menüde
        /// VisibleRows kadarı görünür, gerisi kaydırılır.</summary>
        public const int Rows = 16;
        /// <summary>Menüde aynı anda görünen çanta sırası.</summary>
        public const int VisibleRows = 4;
        public const int Size = Columns * Rows;

        [Serializable]
        public struct Entry
        {
            public EquipmentDefinition item;
            public EquipmentTier tier;
            /// <summary>Eşya seviyesi (ItemLevel).</summary>
            public int level;

            public Entry(EquipmentDefinition item, EquipmentTier tier, int level = ItemLevel.Max)
            {
                this.item = item;
                this.tier = tier;
                this.level = level;
            }

            public bool IsEmpty => item == null;
        }

        [SerializeField] private Entry[] cells = new Entry[Size];

        /// <summary>Çantanın içeriği değişti (ekleme, takma, çıkarma, yer değiştirme).</summary>
        public event Action Changed;

        public Entry this[int index] => Valid(index) ? Cells[index] : default;

        public int Count
        {
            get
            {
                var count = 0;
                foreach (var cell in Cells)
                    if (!cell.IsEmpty)
                        count++;
                return count;
            }
        }

        public bool IsFull => Count >= Size;

        private Entry[] Cells
        {
            get
            {
                if (cells == null || cells.Length != Size)
                    Array.Resize(ref cells, Size);
                return cells;
            }
        }

        private PlayerEquipment Equipment => GetComponent<PlayerEquipment>();

        /// <summary>Kılıç elden boşa çıkarılamaz (oyuncu silahsız kalmasın).</summary>
        public static bool CanUnequip(EquipmentSlot slot) => slot != EquipmentSlot.Weapon;

        public static bool Valid(int index) => index >= 0 && index < Size;

        /// <summary>Parçayı ilk boş hücreye koyar; çanta doluysa false.</summary>
        public bool TryAdd(EquipmentDefinition item, EquipmentTier tier = EquipmentTier.White, int level = ItemLevel.Max)
        {
            if (item == null)
                return false;
            var cells = Cells;
            for (var i = 0; i < cells.Length; i++)
            {
                if (!cells[i].IsEmpty)
                    continue;
                cells[i] = new Entry(item, item.TierFor(tier), level);
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>İki hücrenin yerini değiştirir (biri boş olabilir).</summary>
        public bool Swap(int a, int b)
        {
            if (!Valid(a) || !Valid(b) || a == b)
                return false;
            var cells = Cells;
            (cells[a], cells[b]) = (cells[b], cells[a]);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hücredeki parçayı çıkarıp döner (ör. yere atmak için).</summary>
        public Entry Take(int index)
        {
            if (!Valid(index))
                return default;
            var entry = Cells[index];
            Cells[index] = default;
            if (!entry.IsEmpty)
                Changed?.Invoke();
            return entry;
        }

        /// <summary>Hücredeki parçayı takar; yuvadaki eski parça (varsa) o hücreye geçer.</summary>
        public bool EquipFrom(int index)
        {
            var equipment = Equipment;
            if (!Valid(index) || equipment == null || Cells[index].IsEmpty)
                return false;
            var entry = Cells[index];
            var slot = entry.item.slot;
            var old = equipment.ItemIn(slot);
            var oldTier = equipment.TierOf(slot);
            var oldLevel = equipment.LevelOf(slot);
            equipment.Equip(entry.item, entry.tier, entry.level);
            Cells[index] = old != null ? new Entry(old, oldTier, oldLevel) : default;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Takılı parçayı hücreye koyar: hücre boşsa parça çıkarılır (kılıç hariç); hücrede aynı yuvanın parçası varsa
        /// yer değiştirirler. Olmadıysa false.
        /// </summary>
        public bool UnequipTo(EquipmentSlot slot, int index)
        {
            var equipment = Equipment;
            if (!Valid(index) || equipment == null)
                return false;
            var current = equipment.ItemIn(slot);
            if (current == null)
                return false;
            var target = Cells[index];
            if (!target.IsEmpty)
                return target.item.slot == slot && EquipFrom(index);
            if (!CanUnequip(slot))
                return false;
            Cells[index] = new Entry(current, equipment.TierOf(slot), equipment.LevelOf(slot));
            Unequip(equipment, slot);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Parçanın gücü (SHA-251, "En iyisini giy"): önce tier (tiersiz efsane parçalar turuncu sayılır), eşitse eşya
        /// seviyesi. Başlangıç parçaları her şeyden zayıf.
        /// </summary>
        public static int Score(EquipmentDefinition item, EquipmentTier tier, int level)
        {
            if (item == null)
                return int.MinValue;
            if (item.IsStarter)
                return -1;
            var rank = item.hasTiers ? (int)tier : (int)EquipmentTier.Orange;
            return rank * 1000 + Mathf.Clamp(level, 0, 999);
        }

        /// <summary>
        /// Her yuvaya çantadaki en güçlü parçayı takar (takılıdan güçlüyse; eşitse takılı kalır). Eski parça çantaya
        /// döner. Kaç parça değişti.
        /// </summary>
        public int EquipBest()
        {
            var equipment = Equipment;
            if (equipment == null)
                return 0;
            var changed = 0;
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                var current = equipment.ItemIn(slot);
                var best = current != null ? Score(current, equipment.TierOf(slot), equipment.LevelOf(slot)) : int.MinValue;
                var bestIndex = -1;
                var cells = Cells;
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = cells[i];
                    if (cell.IsEmpty || cell.item.slot != slot)
                        continue;
                    var score = Score(cell.item, cell.tier, cell.level);
                    if (score > best)
                    {
                        best = score;
                        bestIndex = i;
                    }
                }
                if (bestIndex >= 0 && EquipFrom(bestIndex))
                    changed++;
            }
            return changed;
        }

        /// <summary>Takılı parçayı çıkarır (kılıç hariç): kalkan, zırh, ayakkabı ya da eldiven.</summary>
        public static void Unequip(PlayerEquipment equipment, EquipmentSlot slot)
        {
            if (slot == EquipmentSlot.Shield)
                equipment.UnequipShield();
            else if (slot == EquipmentSlot.Armor)
                equipment.UnequipArmor();
            else
                equipment.UnequipWear(slot);
        }
    }
}
