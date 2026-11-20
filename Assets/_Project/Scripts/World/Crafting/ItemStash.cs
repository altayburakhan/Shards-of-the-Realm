using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bütün eşyaların listesi (Resources/EquipmentIndex; kampta kayıttaki kimlikten eşyayı bulmak için). Editörde
    /// CraftingBuilder.RefreshEquipmentIndex doldurur.
    /// </summary>
    public class EquipmentIndex : ScriptableObject
    {
        public const string ResourcePath = "EquipmentIndex";
        public List<EquipmentDefinition> items = new List<EquipmentDefinition>();

        private static EquipmentIndex loaded;
        private static Dictionary<string, EquipmentDefinition> byId;

        public static EquipmentDefinition Find(string id)
        {
            if (byId == null)
            {
                loaded = Resources.Load<EquipmentIndex>(ResourcePath);
                byId = new Dictionary<string, EquipmentDefinition>();
                if (loaded != null)
                    foreach (var item in loaded.items)
                        if (item != null)
                            byId[item.id] = item;
            }
            return id != null && byId.TryGetValue(id, out var found) ? found : null;
        }
    }

    /// <summary>
    /// Ortak envanterin eşya tarafı (crafting 3. adım, SHA-97): koşu bitince (ölünce de) çantadaki ve takılı eşyalar
    /// saklanır (başlangıç takımı hariç); kampta eritilince malzeme verir. Eritme: eşyanın grubunun malzemesi (ör. Magma,
    /// Kor, Anka, Kül → Ateş Tozu; Kemik → Kemik Tozu; keten / deri / kapitone → Deri ve Kumaş; büyücü eşyası → Gizem
    /// Kristali) ve kumaş değilse Metal Hurdası; tier eşyanın tieri. Eşya seviyesi yüksekse grup malzemesi bir fazla.
    /// Efsane eşya grubunun malzemesini turuncu ve üç tane verir.
    /// </summary>
    public static class ItemStash
    {
        public const int LegendaryCount = 3;
        /// <summary>Bu seviyeden itibaren grup malzemesi bir fazla.</summary>
        public const int BonusLevel = 9;

        private static readonly Dictionary<string, CraftMaterial> Groups = new Dictionary<string, CraftMaterial>
        {
            ["magma"] = CraftMaterial.FireDust, ["ember"] = CraftMaterial.FireDust, ["phoenix"] = CraftMaterial.FireDust,
            ["ash"] = CraftMaterial.FireDust,
            ["sea"] = CraftMaterial.IceCrystal, ["frost"] = CraftMaterial.IceCrystal,
            ["storm"] = CraftMaterial.StormEssence,
            ["meteorite"] = CraftMaterial.Obsidian, ["dwarven"] = CraftMaterial.Obsidian,
            ["blood"] = CraftMaterial.BloodDrop, ["thorn"] = CraftMaterial.BloodDrop, ["cursed"] = CraftMaterial.BloodDrop,
            ["shadow"] = CraftMaterial.MysteryCrystal, ["void"] = CraftMaterial.MysteryCrystal,
            ["amethyst"] = CraftMaterial.MysteryCrystal, ["arcane"] = CraftMaterial.MysteryCrystal,
            ["star"] = CraftMaterial.MysteryCrystal,
            ["bone"] = CraftMaterial.BoneDust,
            ["ghost"] = CraftMaterial.SoulEssence,
            ["swamp"] = CraftMaterial.SwampEssence, ["vine"] = CraftMaterial.SwampEssence,
            ["crystal"] = CraftMaterial.CrystalShard,
            ["linen"] = CraftMaterial.LeatherCloth, ["leather"] = CraftMaterial.LeatherCloth,
            ["gambeson"] = CraftMaterial.LeatherCloth, ["studded"] = CraftMaterial.LeatherCloth,
        };

        /// <summary>Eşyanın grubunun malzemesi (kimliğin ilk parçasından; büyücü eşyası Gizem Kristali; yoksa null).</summary>
        public static CraftMaterial? GroupOf(EquipmentDefinition item)
        {
            if (item == null)
                return null;
            var prefix = item.id.Split('_')[0];
            if (Groups.TryGetValue(prefix, out var material))
                return material;
            return item.classId == Core.PlayerClasses.Mage ? CraftMaterial.MysteryCrystal : (CraftMaterial?)null;
        }

        /// <summary>Metal eşya mı (eritince Metal Hurdası da verir): kumaş grubu ve büyücü eşyası değil.</summary>
        public static bool IsMetal(EquipmentDefinition item) =>
            item != null && GroupOf(item) != CraftMaterial.LeatherCloth && item.classId != Core.PlayerClasses.Mage;

        /// <summary>Eritince çıkanlar.</summary>
        public static List<MaterialDrop> MeltYield(EquipmentDefinition item, EquipmentTier tier, int level)
        {
            var drops = new List<MaterialDrop>();
            if (item == null)
                return drops;
            var legendary = !item.hasTiers;
            var outTier = legendary ? EquipmentTier.Orange : item.TierFor(tier);
            var group = GroupOf(item);
            if (group.HasValue)
                drops.Add(new MaterialDrop(group.Value, outTier,
                    legendary ? LegendaryCount : level >= BonusLevel ? 2 : 1));
            if (IsMetal(item))
                drops.Add(new MaterialDrop(CraftMaterial.MetalScrap, outTier));
            return drops;
        }

        /// <summary>Koşu bitti: oyuncunun çantasındaki ve takılı eşyalarını (başlangıç takımı hariç) kayda ekler. Eklenen sayı.</summary>
        public static int StoreRunItems(GameObject player, ProgressData data)
        {
            if (player == null || data == null)
                return 0;
            data.storedItems ??= new List<StoredItem>();
            var stored = 0;
            void Store(EquipmentDefinition item, EquipmentTier tier, int level)
            {
                // Başlangıç takımı ve üretilmiş ekipman saklanmaz (kalıcılar; eritilip malzeme kasılamasın).
                if (item == null || item.IsStarter || CraftedGear.IsCrafted(item))
                    return;
                data.storedItems.Add(new StoredItem { id = item.id, tier = (int)tier, level = level });
                stored++;
            }
            if (player.TryGetComponent(out PlayerEquipment equipment))
            {
                foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
                    Store(equipment.ItemIn(slot), equipment.TierOf(slot), equipment.LevelOf(slot));
            }
            if (player.TryGetComponent(out EquipmentBag bag))
            {
                for (var i = 0; i < EquipmentBag.Size; i++)
                {
                    var entry = bag[i];
                    if (!entry.IsEmpty)
                        Store(entry.item, entry.tier, entry.level);
                }
            }
            return stored;
        }

        /// <summary>Saklanan eşyayı eritir: kayıttan çıkar, malzemeleri ekler (kaydetmez). Çıkanlar.</summary>
        public static List<MaterialDrop> Melt(ProgressData data, int index)
        {
            var drops = new List<MaterialDrop>();
            if (data?.storedItems == null || index < 0 || index >= data.storedItems.Count)
                return drops;
            var stored = data.storedItems[index];
            data.storedItems.RemoveAt(index);
            drops = MeltYield(EquipmentIndex.Find(stored.id), (EquipmentTier)stored.tier, stored.level);
            foreach (var drop in drops)
                data.AddMaterial(CraftMaterials.Key(drop.Material), (int)drop.Tier, drop.Count);
            return drops;
        }
    }
}
