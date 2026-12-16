using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Run başında kalıcı gelişimleri (Kamp) oyuncuya uygular: azami can, kılıç hasarı, yuvarlanma beklemesi oyuncunun
    /// değerlerine (PlayerUpgrades "meta" grubu), altın bonusu kasaya (RunGoldKeeper), hasar azaltma oyuncuya
    /// (DamageReduction), boss sonrası iyileşme ve sandıkta 4. seçenek run'a, başlangıç parşömenleri envantere; kombo
    /// hasarı, takla dokunulmazlığı ve takla hasarı (DodgeTackle) oyuncuya.
    /// Can yeni azami cana doldurulur.
    /// </summary>
    public class MetaProgression : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;
        [SerializeField] private PlayerUpgrades player;
        [SerializeField] private RunGoldKeeper keeper;
        [Tooltip("Sınıfların ağaçları; oyuncunun sınıfınınki uygulanır.")]
        [SerializeField] private MetaUpgradeCatalog[] catalogs = new MetaUpgradeCatalog[0];

        private MetaUpgradeCatalog catalog;

        /// <summary>Oyuncunun sınıfının ağacı.</summary>
        public MetaUpgradeCatalog Catalog => MetaUpgradeCatalog.ForClass(catalogs, player != null ? player.ClassId : null);

        public void Bind(DungeonRun dungeonRun, PlayerUpgrades playerUpgrades, RunGoldKeeper goldKeeper,
            params MetaUpgradeCatalog[] upgrades)
        {
            if (isActiveAndEnabled && run != null)
                run.RoomStarted -= OnRoomStarted;
            run = dungeonRun;
            player = playerUpgrades;
            keeper = goldKeeper;
            catalogs = upgrades ?? new MetaUpgradeCatalog[0];
            if (isActiveAndEnabled && run != null)
                run.RoomStarted += OnRoomStarted;
        }

        /// <summary>Gelişim seviyelerinden oyuncu değerlerine eklenecekler.</summary>
        public static List<StatModifier> Modifiers(MetaUpgradeCatalog upgrades, Func<string, int> levelOf)
        {
            var modifiers = new List<StatModifier>();
            if (upgrades == null)
                return modifiers;
            foreach (var upgrade in upgrades.upgrades)
            {
                if (upgrade == null)
                    continue;
                var value = upgrade.ValueAt(levelOf(upgrade.id));
                if (Mathf.Approximately(value, 0f))
                    continue;
                switch (upgrade.effect)
                {
                    case MetaEffect.MaxHealth:
                        modifiers.Add(new StatModifier(PlayerStat.MaxHealth, StatOperation.Add, value));
                        break;
                    case MetaEffect.AttackDamage:
                        modifiers.Add(new StatModifier(PlayerStat.AttackDamage, StatOperation.Add, value));
                        break;
                    case MetaEffect.MaxHealthPercent:
                        modifiers.Add(new StatModifier(PlayerStat.MaxHealth, StatOperation.Multiply, 1f + value));
                        break;
                    case MetaEffect.AttackDamagePercent:
                        modifiers.Add(new StatModifier(PlayerStat.AttackDamage, StatOperation.Multiply, 1f + value));
                        break;
                    case MetaEffect.DodgeCooldown:
                        modifiers.Add(new StatModifier(PlayerStat.DodgeCooldown, StatOperation.Add, value));
                        break;
                    case MetaEffect.CritChance:
                        modifiers.Add(new StatModifier(PlayerStat.CritChance, StatOperation.Add, value));
                        break;
                    case MetaEffect.AttackSpeed:
                        modifiers.Add(new StatModifier(PlayerStat.AttackSpeed, StatOperation.Add, value));
                        break;
                    case MetaEffect.MoveSpeed:
                        modifiers.Add(new StatModifier(PlayerStat.MoveSpeed, StatOperation.Multiply, 1f + value));
                        break;
                    case MetaEffect.Armor:
                        modifiers.Add(new StatModifier(PlayerStat.Armor, StatOperation.Add, value));
                        break;
                    case MetaEffect.EchoDuration:
                        modifiers.Add(new StatModifier(PlayerStat.MirrorSeconds, StatOperation.Add, value));
                        break;
                }
                // Telefonda Taş Beden otomatik blok şansı da verir (SHA-200).
                var blockChance = MobileBlockCards.MetaChanceAt(upgrade, levelOf(upgrade.id));
                if (blockChance > 0f)
                    modifiers.Add(StatModifier.Add(PlayerStat.AutoBlockChance, blockChance));
            }
            return modifiers;
        }

        /// <summary>Bir etkinin bütün gelişimlerden toplam değeri (ör. altın bonusu 0.2 = %20).</summary>
        public static float Total(MetaUpgradeCatalog upgrades, MetaEffect effect, Func<string, int> levelOf)
        {
            var total = 0f;
            if (upgrades == null)
                return total;
            foreach (var upgrade in upgrades.WithEffect(effect))
                total += upgrade.ValueAt(levelOf(upgrade.id));
            return total;
        }

        /// <summary>Kayıttaki seviyeleri oyuncuya ve kasaya uygular.</summary>
        public void Apply()
        {
            // Yalnızca seviyeler okunur: yarıda kalmış run'ı kasaya geçirmek RunGoldKeeper'ın işi.
            var data = ProgressStore.Load();
            catalog = Catalog;
            if (player != null)
            {
                player.SetMetaModifiers(Modifiers(catalog, data.LevelOf));
                if (player.TryGetComponent(out Health health))
                    health.Heal(health.Max);
            }
            if (keeper != null)
                keeper.GoldBonus = Total(catalog, MetaEffect.GoldBonus, data.LevelOf);

            var reduction = Total(catalog, MetaEffect.DamageReduction, data.LevelOf);
            if (player != null && (reduction > 0f || player.GetComponent<DamageReduction>() != null))
            {
                if (!player.TryGetComponent(out DamageReduction armor))
                    armor = player.gameObject.AddComponent<DamageReduction>();
                armor.Fraction = reduction;
            }

            if (player != null)
            {
                if (player.TryGetComponent(out PlayerCombat combat))
                {
                    combat.ComboBonusDamage = Mathf.RoundToInt(Total(catalog, MetaEffect.ThirdHitDamage, data.LevelOf));
                    combat.AttackThroughWalls = Total(catalog, MetaEffect.AttackThroughWalls, data.LevelOf) > 0f;
                    combat.MetaCritDamage = Total(catalog, MetaEffect.CritDamage, data.LevelOf);
                }
                // Büyücü ağacı (SHA-39): Üçlü Dizilim, Ruh Emici, Tepkime Dalgası, ışınlanma yolu hasarı.
                if (player.TryGetComponent(out MageCasting mage))
                {
                    mage.TripleCastBonus = Total(catalog, MetaEffect.TripleCastDamage, data.LevelOf);
                    mage.ReactionLifesteal = Total(catalog, MetaEffect.ReactionLifesteal, data.LevelOf);
                    mage.ReactionWave = Total(catalog, MetaEffect.ReactionWave, data.LevelOf);
                    mage.BlinkPathDamage = Mathf.RoundToInt(Total(catalog, MetaEffect.BlinkPathDamage, data.LevelOf));
                }
                ApplyWard(data);
                if (player.TryGetComponent(out PlayerDodge dodge))
                    dodge.InvulnerableBonus = Total(catalog, MetaEffect.DodgeInvulnerability, data.LevelOf);
                var tackle = Mathf.RoundToInt(Total(catalog, MetaEffect.DodgeDamage, data.LevelOf));
                if (tackle > 0 || player.GetComponent<DodgeTackle>() != null)
                {
                    if (!player.TryGetComponent(out DodgeTackle tackler))
                        tackler = player.gameObject.AddComponent<DodgeTackle>();
                    tackler.Damage = tackle;
                }
                ApplyPerks(data);
            }

            if (run != null)
            {
                run.BossHealBonus = Total(catalog, MetaEffect.BossHeal, data.LevelOf);
                run.ExtraOfferChance = Total(catalog, MetaEffect.ExtraChestOption, data.LevelOf);
                run.GrantRandomScrolls(Mathf.RoundToInt(Total(catalog, MetaEffect.StartingScroll, data.LevelOf)));
            }
        }

        /// <summary>Büyücü korumaları (SHA-90): Mana Kalkanı (+ Kristal Kalkan), Toprak Zırhı, Su Şifası; kalkan dolu başlar.</summary>
        private void ApplyWard(ProgressData data)
        {
            var capacity = Mathf.RoundToInt(Total(catalog, MetaEffect.ManaWard, data.LevelOf));
            var earth = Total(catalog, MetaEffect.EarthArmor, data.LevelOf);
            var water = Mathf.RoundToInt(Total(catalog, MetaEffect.WaterMend, data.LevelOf));
            var ward = player.GetComponent<MageWard>();
            if (ward == null && (capacity > 0 || earth > 0f || water > 0))
                ward = player.gameObject.AddComponent<MageWard>();
            if (ward == null)
                return;
            ward.Capacity = capacity;
            ward.EarthArmor = earth;
            ward.WaterMend = water;
            ward.Refill();
        }

        /// <summary>Kesişim gelişimleri: oyuncudaki MetaPerks (gerekirse eklenir), Gizli Bilgi ve Kâhin.</summary>
        private void ApplyPerks(ProgressData data)
        {
            var perks = player.GetComponent<MetaPerks>();
            float Of(MetaEffect effect) => Total(catalog, effect, data.LevelOf);
            var any = Of(MetaEffect.LastBreath) > 0f || Of(MetaEffect.EchoEscape) > 0f || Of(MetaEffect.SecondWind) > 0f || Of(MetaEffect.ComboLifesteal) > 0f ||
                      Of(MetaEffect.ComboShockwave) > 0f || Of(MetaEffect.DodgeGold) > 0f || Of(MetaEffect.DodgeCrit) > 0f ||
                      Of(MetaEffect.DodgeBlast) > 0f || Of(MetaEffect.GoldMagnet) > 0f || Of(MetaEffect.Thorns) > 0f ||
                      Of(MetaEffect.ComboBurn) > 0f;
            if (any && perks == null)
                perks = player.gameObject.AddComponent<MetaPerks>();
            if (perks != null)
            {
                perks.LastBreath = Of(MetaEffect.LastBreath) > 0f || Of(MetaEffect.EchoEscape) > 0f;
                perks.EchoEscape = Of(MetaEffect.EchoEscape) > 0f;
                perks.SecondWind = Of(MetaEffect.SecondWind);
                perks.ComboLifesteal = Of(MetaEffect.ComboLifesteal);
                perks.ComboShockwave = Of(MetaEffect.ComboShockwave);
                perks.DodgeGold = Mathf.RoundToInt(Of(MetaEffect.DodgeGold));
                perks.DodgeCritSeconds = Of(MetaEffect.DodgeCrit);
                perks.DodgeBlast = Mathf.RoundToInt(Of(MetaEffect.DodgeBlast));
                perks.GoldMagnetHeal = Of(MetaEffect.GoldMagnet) > 0f ? MetaUpgradeDefinition.GoldMagnetHeal : 0;
                perks.Thorns = Of(MetaEffect.Thorns);
                perks.ComboBurn = Of(MetaEffect.ComboBurn);
                perks.ResetRoom();
            }
            MetaPerks.SecretSenseActive = Of(MetaEffect.SecretSense) > 0f;
            GoldPickup.MagnetBonus = Of(MetaEffect.GoldMagnet);
            if (run != null)
                run.RerollsPerRoom = Mathf.RoundToInt(Of(MetaEffect.OfferReroll));
        }

        private void OnEnable()
        {
            if (run != null)
                run.RoomStarted += OnRoomStarted;
        }

        private void OnDisable()
        {
            if (run != null)
                run.RoomStarted -= OnRoomStarted;
        }

        private void OnRoomStarted(int roomIndex, int totalRooms)
        {
            if (roomIndex == 0)
                Apply();
            else if (player != null && player.TryGetComponent(out MetaPerks perks))
                perks.ResetRoom();
            if (run != null)
                run.ResetRerolls();
        }
    }
}
