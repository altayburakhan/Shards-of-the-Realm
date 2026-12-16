using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bir malzemenin nereden geldiği (SHA-253, demircide malzemeye dokununca gösterilir). Hepsi MaterialDrops ve
    /// ItemStash kurallarından hesaplanır; kurallar değişince burası kendiliğinden doğru kalır.
    /// </summary>
    public static class MaterialSources
    {
        /// <summary>Malzemeyi kendi türünden düşüren sıradan düşmanlar (bestiyer sırasıyla).</summary>
        public static List<EnemyDefinition> FamilyEnemies(CraftMaterial material)
        {
            var result = new List<EnemyDefinition>();
            var index = BestiaryIndex.Current;
            if (index == null)
                return result;
            foreach (var enemy in index.enemies)
                if (enemy != null && MaterialDrops.FamilyOf(enemy).Contains(material))
                    result.Add(enemy);
            return result;
        }

        /// <summary>Malzemeyi yalnız elitken düşüren düşmanlar (elit goblin: Kan Damlası; SHA-259).</summary>
        public static List<EnemyDefinition> EliteOnlyEnemies(CraftMaterial material)
        {
            var result = new List<EnemyDefinition>();
            var index = BestiaryIndex.Current;
            if (index == null)
                return result;
            foreach (var enemy in index.enemies)
                if (enemy != null && MaterialDrops.EliteOnlyOf(enemy).Contains(material))
                    result.Add(enemy);
            return result;
        }

        /// <summary>Sıradan bir düşmanın bu malzemeyi düşürme olasılığı (0..1).</summary>
        public static float NormalChance(EnemyDefinition enemy, CraftMaterial material, string classId)
        {
            var family = MaterialDrops.FamilyOf(enemy);
            var total = family.Count * MaterialDrops.FamilyWeight + MaterialDrops.SoulWeight + MaterialDrops.SealWeight;
            float weight;
            if (family.Contains(material))
                weight = MaterialDrops.FamilyWeight;
            else if (material == CraftMaterial.SoulEssence)
                weight = MaterialDrops.SoulWeight;
            else if (material == MaterialDrops.SealOf(classId))
                weight = MaterialDrops.SealWeight;
            else
                return 0f;
            return MaterialDrops.NormalChance * weight / total;
        }

        /// <summary>Bestiyerdeki sıradan düşmanlar arasında en düşük ve en yüksek olasılık (hiçbiri düşürmüyorsa 0).</summary>
        public static (float min, float max) NormalChanceRange(CraftMaterial material, string classId)
        {
            var min = float.MaxValue;
            var max = 0f;
            var index = BestiaryIndex.Current;
            if (index != null)
            {
                foreach (var enemy in index.enemies)
                {
                    var chance = enemy != null ? NormalChance(enemy, material, classId) : 0f;
                    if (chance <= 0f)
                        continue;
                    min = System.Math.Min(min, chance);
                    max = System.Math.Max(max, chance);
                }
            }
            return max > 0f ? (min, max) : (0f, 0f);
        }

        /// <summary>Bu malzemeyi düşüren elit elementi (yoksa None).</summary>
        public static EliteElement EliteElementOf(CraftMaterial material)
        {
            foreach (EliteElement element in System.Enum.GetValues(typeof(EliteElement)))
                if (element != EliteElement.None && MaterialDrops.ElementMaterial(element) == material)
                    return element;
            return EliteElement.None;
        }

        /// <summary>Malzemenin sınıfı (mühür) ya da alt sınıfı (nişan); yoksa null.</summary>
        public static string ClassOf(CraftMaterial material) => material switch
        {
            CraftMaterial.WarriorSeal => PlayerClasses.Warrior,
            CraftMaterial.MageSeal => PlayerClasses.Mage,
            _ => null,
        };

        public static string SubclassOf(CraftMaterial material) => material switch
        {
            CraftMaterial.FighterInsignia => "Fighter",
            CraftMaterial.SentinelInsignia => "Sentinel",
            CraftMaterial.ElementalistInsignia => "Elementalist",
            CraftMaterial.RunesmithInsignia => "Runesmith",
            _ => null,
        };

        /// <summary>Elitin bu malzemeyi düşürme olasılığı (en yüksek kural; 0: düşürmez).</summary>
        public static float EliteChance(CraftMaterial material)
        {
            var chance = 0f;
            if (EliteElementOf(material) != EliteElement.None)
                chance = System.Math.Max(chance, MaterialDrops.EliteElementChance);
            if (FamilyEnemies(material).Count > 0)
                chance = System.Math.Max(chance, MaterialDrops.EliteFamilyChance);
            if (ClassOf(material) != null)
                chance = System.Math.Max(chance, MaterialDrops.EliteSealChance);
            if (SubclassOf(material) != null)
                chance = System.Math.Max(chance, MaterialDrops.EliteInsigniaChance);
            if (material == CraftMaterial.CrystalShard)
                chance = System.Math.Max(chance, MaterialDrops.EliteCrystalChance);
            if (EliteOnlyEnemies(material).Count > 0)
                chance = System.Math.Max(chance, MaterialDrops.EliteOnlyChance);
            return chance;
        }

        /// <summary>Boss kesin düşürür mü (Kristal Kırığı, sınıf mührü, alt sınıf nişanı).</summary>
        public static bool FromBoss(CraftMaterial material) =>
            material == CraftMaterial.CrystalShard || ClassOf(material) != null || SubclassOf(material) != null;

        /// <summary>Eritince bu malzemeyi veren eşyalar (başlangıç ve üretilmiş eşyalar hariç).</summary>
        public static List<EquipmentDefinition> MeltItems(CraftMaterial material)
        {
            var result = new List<EquipmentDefinition>();
            foreach (var item in EquipmentIndex.All)
            {
                if (item == null || item.IsStarter || CraftedGear.IsCrafted(item))
                    continue;
                foreach (var drop in ItemStash.MeltYield(item, EquipmentTier.White, 1))
                {
                    if (drop.Material != material)
                        continue;
                    result.Add(item);
                    break;
                }
            }
            return result;
        }
    }
}
