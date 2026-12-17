using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Crafting malzemeleri (SHA-95; tasarım Crafting_Tasarimi.txt, Linear SHA-89). Az tür, çeşitlilik tier renginden gelir
    /// (Beyaz..Turuncu, ekipmanla aynı). Kayıtta ve dil dosyasında anahtarları snake_case (material.bone_dust.name).
    /// Sıra kayıtta saklanmaz (anahtar saklanır), yine de yenileri sona eklenir.
    /// </summary>
    public enum CraftMaterial
    {
        // Genel
        MetalScrap,
        BoneDust,
        SoulEssence,
        SwampEssence,
        CrystalShard,
        LeatherCloth,
        // Element
        FireDust,
        IceCrystal,
        StormEssence,
        Obsidian,
        BloodDrop,
        MysteryCrystal,
        // Sınıf ve alt sınıf
        WarriorSeal,
        MageSeal,
        FighterInsignia,
        SentinelInsignia,
        ElementalistInsignia,
        RunesmithInsignia,
    }

    public static class CraftMaterials
    {
        public const int Count = (int)CraftMaterial.RunesmithInsignia + 1;

        /// <summary>Demircide bir üst tierin bir tanesi için gereken alt tier malzeme (SHA-102).</summary>
        public const int UpgradeCost = 10;

        private static readonly string[] keys = BuildKeys();

        private static string[] BuildKeys()
        {
            var result = new string[Count];
            for (var i = 0; i < Count; i++)
            {
                var name = ((CraftMaterial)i).ToString();
                var snake = new System.Text.StringBuilder();
                for (var c = 0; c < name.Length; c++)
                {
                    if (c > 0 && char.IsUpper(name[c]))
                        snake.Append('_');
                    snake.Append(char.ToLowerInvariant(name[c]));
                }
                result[i] = snake.ToString();
            }
            return result;
        }

        /// <summary>Kayıt ve dil anahtarı: bone_dust ...</summary>
        public static string Key(CraftMaterial material) => keys[(int)material];

        public static bool TryParse(string key, out CraftMaterial material)
        {
            for (var i = 0; i < Count; i++)
            {
                if (keys[i] == key)
                {
                    material = (CraftMaterial)i;
                    return true;
                }
            }
            material = default;
            return false;
        }

        public static string Name(CraftMaterial material) =>
            Core.Localization.Loc.Get("material." + Key(material) + ".name");

        /// <summary>Simgelerin Resources altındaki klasörü (Materials/bone_dust.png ...; 32x32).</summary>
        public const string IconFolder = "Materials";

        private static readonly Sprite[] icons = new Sprite[Count];

        /// <summary>Malzemenin simgesi (yoksa null).</summary>
        public static Sprite Icon(CraftMaterial material)
        {
            var i = (int)material;
            return icons[i] != null ? icons[i] : icons[i] = Resources.Load<Sprite>(IconFolder + "/" + Key(material));
        }

        /// <summary>Tierin renginde ad (zengin metin).</summary>
        public static string ColoredName(CraftMaterial material, EquipmentTier tier) =>
            EquipmentTiers.Colored(Name(material), tier);
    }

    /// <summary>Düşen bir malzeme: ne, hangi tierde, kaç tane.</summary>
    public readonly struct MaterialDrop
    {
        public readonly CraftMaterial Material;
        public readonly EquipmentTier Tier;
        public readonly int Count;

        public MaterialDrop(CraftMaterial material, EquipmentTier tier, int count = 1)
        {
            Material = material;
            Tier = tier;
            Count = count;
        }
    }

    /// <summary>
    /// Düşmanların düşürdüğü malzemeler. Mantıklı olanlar yalnızca mantıklı düşmanlardan düşer: Kemik Tozu ölümsüzlerden ve
    /// Nekromant'tan, Deri ve Kumaş goblinlerden ve hayvanlardan, Metal Hurdası askerlerden ve mimikten, Bataklık Özü
    /// balçıklardan, Gizem Kristali Nekromant'tan; elit kendi elementinin malzemesini düşürür (Ateş Tozu, Buz Kristali,
    /// Fırtına Özü, Obsidyen). Ruh Özü ve sınıf mührü her düşmandan düşük olasılıkla; Kristal Kırığı bosslardan (kesin) ve
    /// elitlerden (düşük); alt sınıf nişanı o alt sınıfla oynanırken elit (olasılıkla) ve bosslardan (kesin). Elit hiçbir şeyi
    /// kesin düşürmez (SHA-99). Kan Damlası şimdilik düşmez
    /// (eritmeyle gelecek). Tier ekipmanınkiyle aynı bölüm tablosundan (EquipmentTierOdds).
    /// </summary>
    public static class MaterialDrops
    {
        /// <summary>Sıradan düşmanın bir malzeme düşürme olasılığı (SHA-99: 0.15 → 0.06; SHA-263: 0.04).</summary>
        public const float NormalChance = 0.04f;
        /// <summary>Elitin kendi elementinin malzemesini düşürme olasılığı.</summary>
        public const float EliteElementChance = 0.35f;
        /// <summary>Elitin ayrıca kendi türünün malzemesini düşürme olasılığı.</summary>
        public const float EliteFamilyChance = 0.15f;
        public const float EliteSealChance = 0.25f;
        /// <summary>Elitin alt sınıf nişanı düşürme olasılığı (alt sınıf seçiliyse).</summary>
        public const float EliteInsigniaChance = 0.35f;
        public const float EliteCrystalChance = 0.05f;
        /// <summary>Yalnız elitken düşen tür malzemesi olasılığı (elit goblin: Kan Damlası; SHA-259).</summary>
        public const float EliteOnlyChance = 0.2f;
        public const int BossCrystalCount = 1;
        /// <summary>Sıradan düşmanın düşürdüğünde ağırlıklar: kendi türünün malzemesi, Ruh Özü, sınıf mührü.</summary>
        public const float FamilyWeight = 3f;
        public const float SoulWeight = 1f;
        public const float SealWeight = 1f;

        /// <summary>Düşmanın türüne özgü malzemeler (boş olabilir: o zaman yalnız genel olanlar).</summary>
        public static List<CraftMaterial> FamilyOf(EnemyDefinition enemy)
        {
            var result = new List<CraftMaterial>();
            if (enemy == null)
                return result;
            void Add(CraftMaterial m)
            {
                if (!result.Contains(m))
                    result.Add(m);
            }
            if (enemy.undead || (enemy.tags & EnemyTags.Undead) != 0)
                Add(CraftMaterial.BoneDust);
            if ((enemy.tags & (EnemyTags.Goblin | EnemyTags.Animal)) != 0)
                Add(CraftMaterial.LeatherCloth);
            switch (enemy.id)
            {
                case "Necromancer":
                    Add(CraftMaterial.BoneDust);
                    Add(CraftMaterial.MysteryCrystal);
                    break;
                case "ShieldSoldier":
                case "Mimic":
                    Add(CraftMaterial.MetalScrap);
                    break;
                case "Slime":
                case "SlimeSmall":
                    Add(CraftMaterial.SwampEssence);
                    break;
            }
            return result;
        }

        /// <summary>Düşman yalnız elitken düşürdüğü malzemeler (elit goblin: Kan Damlası; SHA-259).</summary>
        public static List<CraftMaterial> EliteOnlyOf(EnemyDefinition enemy)
        {
            var result = new List<CraftMaterial>();
            if (enemy != null && (enemy.tags & EnemyTags.Goblin) != 0)
                result.Add(CraftMaterial.BloodDrop);
            return result;
        }

        public static CraftMaterial? ElementMaterial(EliteElement element) => element switch
        {
            EliteElement.Fire => CraftMaterial.FireDust,
            EliteElement.Water => CraftMaterial.IceCrystal,
            EliteElement.Air => CraftMaterial.StormEssence,
            EliteElement.Earth => CraftMaterial.Obsidian,
            _ => (CraftMaterial?)null,
        };

        public static CraftMaterial SealOf(string classId) =>
            classId == PlayerClasses.Mage ? CraftMaterial.MageSeal : CraftMaterial.WarriorSeal;

        /// <summary>Alt sınıfın nişanı (UpgradeDefinition.subclass adıyla; yoksa null).</summary>
        public static CraftMaterial? InsigniaOf(string subclass) => subclass switch
        {
            "Fighter" => CraftMaterial.FighterInsignia,
            "Sentinel" => CraftMaterial.SentinelInsignia,
            "Elementalist" => CraftMaterial.ElementalistInsignia,
            "Runesmith" => CraftMaterial.RunesmithInsignia,
            _ => (CraftMaterial?)null,
        };

        /// <summary>Bir düşmanın ölümünde düşenler (boss: Kristal Kırığı, mühür, nişan).</summary>
        public static List<MaterialDrop> Roll(EnemyDefinition enemy, EliteElement elite, bool boss, string classId,
            string subclass, int room, System.Random rng)
        {
            var drops = new List<MaterialDrop>();
            EquipmentTier Tier() => EquipmentTierOdds.Roll(room, (ulong)rng.Next() << 31 | (uint)rng.Next());
            var insignia = InsigniaOf(subclass);
            if (boss)
            {
                drops.Add(new MaterialDrop(CraftMaterial.CrystalShard, Tier(), BossCrystalCount));
                drops.Add(new MaterialDrop(SealOf(classId), Tier()));
                if (insignia.HasValue)
                    drops.Add(new MaterialDrop(insignia.Value, Tier()));
                return drops;
            }
            var family = FamilyOf(enemy);
            if (elite != EliteElement.None)
            {
                var element = ElementMaterial(elite);
                if (element.HasValue && rng.NextDouble() < EliteElementChance)
                    drops.Add(new MaterialDrop(element.Value, Tier()));
                if (family.Count > 0 && rng.NextDouble() < EliteFamilyChance)
                    drops.Add(new MaterialDrop(family[rng.Next(family.Count)], Tier()));
                if (rng.NextDouble() < EliteSealChance)
                    drops.Add(new MaterialDrop(SealOf(classId), Tier()));
                if (insignia.HasValue && rng.NextDouble() < EliteInsigniaChance)
                    drops.Add(new MaterialDrop(insignia.Value, Tier()));
                if (rng.NextDouble() < EliteCrystalChance)
                    drops.Add(new MaterialDrop(CraftMaterial.CrystalShard, Tier()));
                foreach (var only in EliteOnlyOf(enemy))
                    if (rng.NextDouble() < EliteOnlyChance)
                        drops.Add(new MaterialDrop(only, Tier()));
                return drops;
            }
            if (rng.NextDouble() >= NormalChance)
                return drops;
            var total = family.Count * FamilyWeight + SoulWeight + SealWeight;
            var pick = (float)rng.NextDouble() * total;
            CraftMaterial chosen;
            if (pick < family.Count * FamilyWeight)
                chosen = family[Mathf.Min(family.Count - 1, (int)(pick / FamilyWeight))];
            else if (pick < family.Count * FamilyWeight + SoulWeight)
                chosen = CraftMaterial.SoulEssence;
            else
                chosen = SealOf(classId);
            drops.Add(new MaterialDrop(chosen, Tier()));
            return drops;
        }
    }
}
