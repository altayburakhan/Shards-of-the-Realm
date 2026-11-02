using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Savaşçıya özel tier'lı yükseltmeler (Gelisim_Listesi.txt). Buradaki değerler yalnızca asset ilk kurulurken (ya da
    /// resetValues ile) yazılır; sonra Unity'den (Tools/Shards/Gelişim Ayarları) yapılan ayarlar sahne kurulumunda korunur.
    /// Alt sınıflar: Fighter (vuruş gücü), Sentinel (can ve kalkan).
    /// Her tier öncekinin yerini alır: bir tier'ın değerleri o tier'daki tam durumu anlatır.
    /// </summary>
    public static class WarriorUpgradesBuilder
    {
        public const string Fighter = "Fighter";
        public const string Sentinel = "Sentinel";

        private static UpgradeTier Tier(string description, params StatModifier[] modifiers) =>
            new UpgradeTier { description = description, modifiers = new List<StatModifier>(modifiers) };

        private static StatModifier Mul(PlayerStat stat, float value) => StatModifier.Multiply(stat, value);
        private static StatModifier Add(PlayerStat stat, float value) => StatModifier.Add(stat, value);

        private static bool overwrite;

        /// <summary>
        /// Eksik asset'leri kurar; eski kill_shield (artık Yüzyüze) silinir. resetValues: var olanların tier değerleri
        /// de koddakilerle değiştirilir (Unity'deki ayarlar gider).
        /// </summary>
        public static void Apply(bool resetValues = false)
        {
            overwrite = resetValues;
            Upgrade("heavy_blow", "Ağır Darbe", Fighter, UpgradeEffect.None,
                Tier("Kılıç hasarı +%30\nSaldırı hızı -%20\nİtme +2 birim",
                    Mul(PlayerStat.AttackDamage, 1.3f), Mul(PlayerStat.AttackSpeed, 0.8f), Add(PlayerStat.Knockback, 2f)),
                Tier("Kılıç hasarı +%60\nSaldırı hızı -%40\nİtme +4 birim\nİtilip herhangi bir yapıya (duvarlar dahil) çarpan düşman 30 ek hasar alır",
                    Mul(PlayerStat.AttackDamage, 1.6f), Mul(PlayerStat.AttackSpeed, 0.6f), Add(PlayerStat.Knockback, 4f),
                    Add(PlayerStat.WallSlamDamage, 30f)),
                Tier("Kılıç hasarı +%100\nSaldırı hızı -%60\nİtme +6 birim\nİtilip yapıya çarpan düşman 50 ek hasar alır",
                    Mul(PlayerStat.AttackDamage, 2f), Mul(PlayerStat.AttackSpeed, 0.4f), Add(PlayerStat.Knockback, 6f),
                    Add(PlayerStat.WallSlamDamage, 50f)));

            // Kılıç savurmada her sonraki düşman temelde biraz az hasar alır (PlayerCombat.cleaveFalloff, Unity'den
            // ayarlanır). Çarpanla: temel değer ne olursa olsun Tier 1 yarıya indirir, Tier 2-3 tamamen kaldırır.
            Upgrade("sword_master", "Usta Savaşçı", Fighter, UpgradeEffect.None,
                Tier("Kılıç savurmadaki hasar azalması yarıya iner",
                    Mul(PlayerStat.CleaveFalloff, 0.5f)),
                Tier("Kılıç savurmada her düşman aynı hasarı alır",
                    Mul(PlayerStat.CleaveFalloff, 0f)),
                Tier("Kılıç savurmada her düşman aynı hasarı alır\nKombo (art arda 3. saldırı): hareket yönüne 2 birim atılırsın",
                    Mul(PlayerStat.CleaveFalloff, 0f), Add(PlayerStat.ComboDash, 2f)));

            Upgrade("blood_passion", "Kan Tutkusu", Fighter, UpgradeEffect.None,
                Tier("Kılıç hasarı +%10\nVurduğun düşman 3 sn kanar (saniyede 5 hasar)",
                    Mul(PlayerStat.AttackDamage, 1.1f), Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 1f)),
                Tier("Kılıç hasarı +%10\nSaldırı hızı +%20\nVurduğun düşman 3 sn kanar; her vuruş kanamayı 3 kata kadar artırır",
                    Mul(PlayerStat.AttackDamage, 1.1f), Mul(PlayerStat.AttackSpeed, 1.2f),
                    Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 3f)),
                Tier("Kılıç hasarı +%30\nSaldırı hızı +%40\nVurduğun düşman 3 sn kanar; her vuruş kanamayı 3 kata kadar artırır\n" +
                     "Kanama hasarının %10'u kadar can yenilersin",
                    Mul(PlayerStat.AttackDamage, 1.3f), Mul(PlayerStat.AttackSpeed, 1.4f),
                    Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 3f), Add(PlayerStat.BleedLifesteal, 0.1f)));

            Upgrade("wide_range", "Geniş Yelpaze", Fighter, UpgradeEffect.None,
                Tier("Savurma açısı +10°\nSaldırı menzili +0.5 birim",
                    Add(PlayerStat.AttackArc, 10f), Add(PlayerStat.AttackRange, 0.5f)),
                Tier("Savurma açısı +30°\nSaldırı menzili +1 birim",
                    Add(PlayerStat.AttackArc, 30f), Add(PlayerStat.AttackRange, 1f)),
                Tier("Savurma açısı +80°\nSaldırı menzili +2 birim",
                    Add(PlayerStat.AttackArc, 80f), Add(PlayerStat.AttackRange, 2f)));

            Upgrade("sturdy_shield", "Sağlam Kalkan", Sentinel, UpgradeEffect.None,
                Tier("Blok önden gelen hasarın %90'ını keser",
                    Add(PlayerStat.BlockReduction, 0.15f)),
                Tier("Blok önden gelen hasarın tamamını keser\nBlok yaparken yavaşlamazsın",
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f)),
                Tier("Blok önden gelen hasarın tamamını keser\nBlok yaparken yavaşlamazsın\nBloklanan saldırgan 1 sn sersemler",
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f),
                    Add(PlayerStat.BlockStunSeconds, 1f)));

            Upgrade("face_to_face", "Yüzyüze", Sentinel, UpgradeEffect.KillShield,
                Tier("Düşman öldürünce 1 sn boyunca aldığın hasar %30 azalır",
                    Add(PlayerStat.KillShieldSeconds, 1f), Add(PlayerStat.KillShieldReduction, 0.3f)),
                Tier("Düşman öldürünce 2 sn boyunca aldığın hasar %50 azalır",
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.5f)),
                Tier("Düşman öldürünce 2 sn boyunca aldığın hasar %70 azalır",
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.7f)));

            Upgrade("counter_attack", "Karşı Saldırı", Sentinel, UpgradeEffect.CounterAttack,
                Tier("Önden gelen bir vuruşu bloklayınca sonraki ilk kılıç vuruşun 1.5× hasar verir",
                    Add(PlayerStat.CounterMultiplier, 1.5f)),
                Tier("Önden gelen bir vuruşu bloklayınca sonraki ilk kılıç vuruşun 2× hasar verir\n" +
                     "Karşı vuruş öldürürse 2 sn hasar almazsın",
                    Add(PlayerStat.CounterMultiplier, 2f), Add(PlayerStat.CounterKillSeconds, 2f)),
                Tier("Önden gelen bir vuruşu bloklayınca sonraki ilk kılıç vuruşun 3× hasar verir;\n" +
                     "boss ve elit olmayan düşmanı doğrudan öldürür\n" +
                     "Karşı vuruş öldürürse 2 sn hasar almazsın, hareket hızın +2, saldırı hızın +%60",
                    Add(PlayerStat.CounterMultiplier, 3f), Add(PlayerStat.CounterExecute, 1f),
                    Add(PlayerStat.CounterKillSeconds, 2f), Add(PlayerStat.CounterKillMoveSpeed, 2f),
                    Add(PlayerStat.CounterKillAttackSpeed, 0.6f)));

            Upgrade("turtle", "Kaplumbağa Kalkanı", Sentinel, UpgradeEffect.None,
                Tier("Kalkan açısı +30°",
                    Add(PlayerStat.BlockArc, 30f)),
                Tier("Kalkan açısı +120°\nBloklanan saldırgan 5 hasar alır",
                    Add(PlayerStat.BlockArc, 120f), Add(PlayerStat.BlockReflectDamage, 5f)),
                Tier("Kalkan açısı +210° (her yön)\nBloklanan saldırgan azami canının %10'u kadar hasar alır",
                    Add(PlayerStat.BlockArc, 210f), Add(PlayerStat.BlockReflectMaxHealth, 0.1f)));

            // Son tier alınınca karakterde görünen efektler.
            Mastery("heavy_blow", MasteryVisual.RedSwingCore);
            Mastery("sword_master", MasteryVisual.HandGlow);
            Mastery("blood_passion", MasteryVisual.BloodAura);
            Mastery("wide_range", MasteryVisual.WindSwirl);
            Mastery("sturdy_shield", MasteryVisual.ShieldGuard);
            Mastery("counter_attack", MasteryVisual.CounterSparks);
            Mastery("face_to_face", MasteryVisual.DeepKillShield);
            Mastery("turtle", MasteryVisual.TurtleAura);

            if (AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf("kill_shield")) != null)
                AssetDatabase.DeleteAsset(PathOf("kill_shield"));
            AssetDatabase.SaveAssets();
        }

        public static string PathOf(string id) => $"{DungeonSceneBuilder.UpgradeFolder}/{id}.asset";

        private static void Mastery(string id, MasteryVisual visual)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(id));
            upgrade.masteryVisual = visual;
            EditorUtility.SetDirty(upgrade);
        }

        private static void Upgrade(string id, string displayName, string subclass, UpgradeEffect effect, params UpgradeTier[] tiers)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(id));
            var isNew = upgrade == null;
            if (isNew)
            {
                upgrade = UpgradeDefinition.Create(id, displayName);
                AssetDatabase.CreateAsset(upgrade, PathOf(id));
            }
            upgrade.displayName = displayName;
            upgrade.category = UpgradeCategory.Class;
            upgrade.classId = "warrior";
            upgrade.subclass = subclass;
            upgrade.effect = effect;
            if (isNew || overwrite)
            {
                upgrade.modifiers.Clear();
                upgrade.tiers = new List<UpgradeTier>(tiers);
                upgrade.description = tiers[0].description;
            }
            upgrade.Validate();
            EditorUtility.SetDirty(upgrade);
        }
    }
}
