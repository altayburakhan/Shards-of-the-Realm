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

        private static Dictionary<string, string> turkish;

        /// <summary>
        /// Asset'teki yedek açıklama: tr.txt'deki metnin kendisi ({0}, {1}... ile). Oyunda dil dosyası kullanılır; metin
        /// tek yerde (dil dosyasında) yazılır, burada kopyası yoktur.
        /// </summary>
        private static string T(string key)
        {
            if (turkish == null)
            {
                var path = Core.Localization.Loc.FilePath(Core.Localization.Loc.DefaultLanguage);
                turkish = System.IO.File.Exists(path)
                    ? Core.Localization.Loc.Parse(System.IO.File.ReadAllText(path))
                    : new Dictionary<string, string>();
            }
            return turkish.TryGetValue("upgrade." + key, out var text) ? text : key;
        }

        private static bool overwrite;

        /// <summary>
        /// Eksik asset'leri kurar; eski kill_shield (artık Yüzyüze) silinir. resetValues: var olanların tier değerleri
        /// de koddakilerle değiştirilir (Unity'deki ayarlar gider).
        /// </summary>
        public static void Apply(bool resetValues = false)
        {
            overwrite = resetValues;
            turkish = null;
            // Açıklamalardaki {0}, {1}... kademenin değerleridir, burada yazıldıkları sırayla (UpgradeDefinition.DescriptionArgs).
            Upgrade("heavy_blow", "Ağır Darbe", Fighter, UpgradeEffect.None,
                Tier(T("heavy_blow.tier1"),
                    Mul(PlayerStat.AttackDamage, 1.3f), Mul(PlayerStat.AttackSpeed, 0.8f), Add(PlayerStat.Knockback, 2f)),
                Tier(T("heavy_blow.tier2"),
                    Mul(PlayerStat.AttackDamage, 1.6f), Mul(PlayerStat.AttackSpeed, 0.6f), Add(PlayerStat.Knockback, 4f),
                    Add(PlayerStat.WallSlamDamage, 30f)),
                Tier(T("heavy_blow.tier3"),
                    Mul(PlayerStat.AttackDamage, 2f), Mul(PlayerStat.AttackSpeed, 0.4f), Add(PlayerStat.Knockback, 6f),
                    Add(PlayerStat.WallSlamDamage, 50f)));

            // Kılıç savurmada her sonraki düşman temelde biraz az hasar alır (PlayerCombat.cleaveFalloff, Unity'den
            // ayarlanır). Çarpanla: temel değer ne olursa olsun Tier 1 yarıya indirir, Tier 2-3 tamamen kaldırır.
            Upgrade("sword_master", "Usta Savaşçı", Fighter, UpgradeEffect.None,
                Tier(T("sword_master.tier1"),
                    Mul(PlayerStat.CleaveFalloff, 0.5f)),
                Tier(T("sword_master.tier2"),
                    Mul(PlayerStat.CleaveFalloff, 0f)),
                Tier(T("sword_master.tier3"),
                    Mul(PlayerStat.CleaveFalloff, 0f), Add(PlayerStat.ComboDash, 2f)));

            Upgrade("blood_passion", "Kan Tutkusu", Fighter, UpgradeEffect.None,
                Tier(T("blood_passion.tier1"),
                    Mul(PlayerStat.AttackDamage, 1.1f), Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 1f),
                    Add(PlayerStat.BleedDamage, 5f)),
                Tier(T("blood_passion.tier2"),
                    Mul(PlayerStat.AttackDamage, 1.1f), Mul(PlayerStat.AttackSpeed, 1.1f),
                    Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 3f), Add(PlayerStat.BleedDamage, 5f)),
                Tier(T("blood_passion.tier3"),
                    Mul(PlayerStat.AttackDamage, 1.3f), Mul(PlayerStat.AttackSpeed, 1.25f),
                    Add(PlayerStat.BleedSeconds, 3f), Add(PlayerStat.BleedMaxStacks, 3f), Add(PlayerStat.BleedLifesteal, 0.1f),
                    Add(PlayerStat.BleedDamage, 5f)));

            Upgrade("wide_range", "Geniş Yelpaze", Fighter, UpgradeEffect.None,
                Tier(T("wide_range.tier1"),
                    Add(PlayerStat.AttackArc, 10f), Add(PlayerStat.AttackRange, 0.5f)),
                Tier(T("wide_range.tier2"),
                    Add(PlayerStat.AttackArc, 30f), Add(PlayerStat.AttackRange, 1f)),
                Tier(T("wide_range.tier3"),
                    Add(PlayerStat.AttackArc, 80f), Add(PlayerStat.AttackRange, 2f)));

            Upgrade("sturdy_shield", "Sağlam Kalkan", Sentinel, UpgradeEffect.None,
                Tier(T("sturdy_shield.tier1"),
                    Add(PlayerStat.BlockReduction, 0.2f), Add(PlayerStat.GritGainBonus, 0.2f)),
                Tier(T("sturdy_shield.tier2"),
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f),
                    Add(PlayerStat.GritGainBonus, 0.3f)),
                Tier(T("sturdy_shield.tier3"),
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f),
                    Add(PlayerStat.BlockStunSeconds, 1f), Add(PlayerStat.GritCapBonus, 0.25f),
                    Add(PlayerStat.GritGainBonus, 0.4f)));

            Upgrade("face_to_face", "Yüzyüze", Sentinel, UpgradeEffect.KillShield,
                Tier(T("face_to_face.tier1"),
                    Add(PlayerStat.KillShieldSeconds, 1f), Add(PlayerStat.KillShieldReduction, 0.4f)),
                Tier(T("face_to_face.tier2"),
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.5f)),
                Tier(T("face_to_face.tier3"),
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.7f)));

            Upgrade("counter_attack", "Karşı Saldırı", Sentinel, UpgradeEffect.CounterAttack,
                Tier(T("counter_attack.tier1"),
                    Add(PlayerStat.CounterMultiplier, 1.5f)),
                Tier(T("counter_attack.tier2"),
                    Add(PlayerStat.CounterMultiplier, 2f), Add(PlayerStat.CounterKillSeconds, 2f)),
                Tier(T("counter_attack.tier3"),
                    Add(PlayerStat.CounterMultiplier, 3f), Add(PlayerStat.CounterExecute, 1f),
                    Add(PlayerStat.CounterKillSeconds, 2f), Add(PlayerStat.CounterKillMoveSpeed, 2f),
                    Add(PlayerStat.CounterKillAttackSpeed, 0.6f)));

            Upgrade("turtle", "Kaplumbağa Kalkanı", Sentinel, UpgradeEffect.None,
                Tier(T("turtle.tier1"),
                    Add(PlayerStat.BlockArc, 30f)),
                Tier(T("turtle.tier2"),
                    Add(PlayerStat.BlockArc, 120f), Add(PlayerStat.BlockReflectDamage, 5f)),
                Tier(T("turtle.tier3"),
                    Add(PlayerStat.BlockArc, 210f), Add(PlayerStat.BlockReflectMaxHealth, 0.1f)));

            // İsabet eden her savurma bir yük ekler; vuruş hasarı alınca ya da bir süre vurulmayınca yükler boşalır.
            Upgrade("battle_rhythm", "Savaş Ritmi", Fighter, UpgradeEffect.BattleRhythm,
                Tier(T("battle_rhythm.tier1"),
                    Add(PlayerStat.RhythmMaxStacks, 5f), Add(PlayerStat.RhythmDamagePerStack, 0.02f)),
                Tier(T("battle_rhythm.tier2"),
                    Add(PlayerStat.RhythmMaxStacks, 10f), Add(PlayerStat.RhythmDamagePerStack, 0.02f),
                    Add(PlayerStat.RhythmAttackSpeedPerStack, 0.02f)),
                Tier(T("battle_rhythm.tier3"),
                    Add(PlayerStat.RhythmMaxStacks, 10f), Add(PlayerStat.RhythmDamagePerStack, 0.03f),
                    Add(PlayerStat.RhythmAttackSpeedPerStack, 0.02f), Add(PlayerStat.RhythmMaxCrit, 1f)));

            // Kalkan vuruştan hemen önce (PerfectBlock.WindowSeconds) kaldırılırsa çevreye şok dalgası.
            Upgrade("perfect_block", "Kusursuz Blok", Sentinel, UpgradeEffect.PerfectBlock,
                Tier(T("perfect_block.tier1"),
                    Add(PlayerStat.PerfectBlockKnockback, 6f), Add(PlayerStat.PerfectBlockStunSeconds, 2f)),
                Tier(T("perfect_block.tier2"),
                    Add(PlayerStat.PerfectBlockKnockback, 6f), Add(PlayerStat.PerfectBlockStunSeconds, 4f)),
                Tier(T("perfect_block.tier3"),
                    Add(PlayerStat.PerfectBlockKnockback, 8f), Add(PlayerStat.PerfectBlockStunSeconds, 8f),
                    Add(PlayerStat.PerfectBlockDamage, 1f), Add(PlayerStat.PerfectBlockDodgeReset, 1f)));

            // SHA-158: görünür kartlar (tek cümle, ekranda hemen görünür, yeni tuş yok).
            Upgrade("whirlwind", "Kasırga", Fighter, UpgradeEffect.Whirlwind,
                Tier(T("whirlwind.tier1"), Add(PlayerStat.WhirlEvery, 4f)),
                Tier(T("whirlwind.tier2"), Add(PlayerStat.WhirlEvery, 3f)),
                Tier(T("whirlwind.tier3"), Add(PlayerStat.WhirlEvery, 3f), Add(PlayerStat.WhirlDamage, 0.5f)));

            Upgrade("reflect_shield", "Yansıtan Kalkan", Sentinel, UpgradeEffect.ReflectShield,
                Tier(T("reflect_shield.tier1"), Add(PlayerStat.ReflectDamage, 1f)),
                Tier(T("reflect_shield.tier2"), Add(PlayerStat.ReflectDamage, 2f)),
                Tier(T("reflect_shield.tier3"), Add(PlayerStat.ReflectDamage, 3f), Add(PlayerStat.ReflectPierce, 1f)));

            Upgrade("shield_throw", "Kalkan Fırlatma", Sentinel, UpgradeEffect.ShieldThrow,
                Tier(T("shield_throw.tier1"), Add(PlayerStat.ShieldThrowDamage, 0.8f), Add(PlayerStat.ShieldThrowBounces, 1f)),
                Tier(T("shield_throw.tier2"), Add(PlayerStat.ShieldThrowDamage, 1f), Add(PlayerStat.ShieldThrowBounces, 2f)),
                Tier(T("shield_throw.tier3"), Add(PlayerStat.ShieldThrowDamage, 1.2f), Add(PlayerStat.ShieldThrowBounces, 4f)));

            Upgrade("spirit_swords", "Ruh Kılıçları", Fighter, UpgradeEffect.SpiritSwords,
                Tier(T("spirit_swords.tier1"), Add(PlayerStat.SpiritSwordDamage, 0.5f), Add(PlayerStat.SpiritSwordCount, 1f)),
                Tier(T("spirit_swords.tier2"), Add(PlayerStat.SpiritSwordDamage, 0.8f), Add(PlayerStat.SpiritSwordCount, 1f)),
                Tier(T("spirit_swords.tier3"), Add(PlayerStat.SpiritSwordDamage, 0.8f), Add(PlayerStat.SpiritSwordCount, 2f)));

            // Son tier alınınca karakterde görünen efektler.
            Mastery("heavy_blow", MasteryVisual.RedSwingCore);
            Mastery("sword_master", MasteryVisual.HandGlow);
            Mastery("blood_passion", MasteryVisual.BloodAura);
            Mastery("wide_range", MasteryVisual.WindSwirl);
            Mastery("sturdy_shield", MasteryVisual.ShieldGuard);
            Mastery("counter_attack", MasteryVisual.CounterSparks);
            Mastery("face_to_face", MasteryVisual.DeepKillShield);
            Mastery("turtle", MasteryVisual.TurtleAura);
            Mastery("whirlwind", MasteryVisual.WhirlSlashes);
            Mastery("spirit_swords", MasteryVisual.SpiritBlades);
            Mastery("battle_rhythm", MasteryVisual.RhythmAura);
            Mastery("shield_throw", MasteryVisual.ShieldTrail);
            Mastery("perfect_block", MasteryVisual.PerfectBurst);
            Mastery("reflect_shield", MasteryVisual.MirrorShine);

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
