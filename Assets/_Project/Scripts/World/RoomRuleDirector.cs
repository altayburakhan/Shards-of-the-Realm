using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Parşömenlerin bölüm kurallarını (RoomRule) uygular. DungeonRun her bölümün başında Prepare (yerleşimden önce:
    /// düşman türü, elit, hasar, altın), sonra Begin (yerleşimden sonra: ışık, süre) çağırır; düşman sayısı değişince
    /// OnEnemiesRemaining. Bölüm temizlenince kuralların ödülü oyuncunun yanına düşer (Dev Avı / Kemik Ordusu: garanti
    /// parça, Kan Ayı: özellik küresi, Altın Ateşi: süre bitmeden temizlenirse altın ve parça). Kayıp Yadigârlar: harita
    /// açılır, yadigârlar konur; her biri run boyunca güç verir, hepsi bulununca çıkışın yanında kasa açılır. Boss
    /// odasında kural yok.
    /// </summary>
    public class RoomRuleDirector : MonoBehaviour
    {
        /// <summary>Karanlık: genel ışık neredeyse sıfır (zifiri), meşaleler DarknessTorchScale kadar daralır.</summary>
        public const float DarknessAmbient = 0.02f;
        public const float DarknessTorchScale = 0.42f;
        public const float DarknessGold = RuleValues.DarknessGold;
        public const float BloodMoonDamage = RuleValues.BloodMoonDamage;
        public const float BloodMoonSpeed = RuleValues.BloodMoonSpeed;
        public const float BloodMoonHealth = RuleValues.BloodMoonHealth;
        public static readonly Color BloodMoonColor = new Color(1f, 0.38f, 0.36f);
        public const float BloodMoonAmbient = 1.25f;
        /// <summary>Kuralların ödül derecesi (EquipmentTierOdds.RewardLuck; birden çok kural varsa en iyisi).</summary>
        public const RewardGrade GiantHuntReward = RewardGrade.Guaranteed;
        public const RewardGrade BoneLegionReward = RewardGrade.Small;
        public const RewardGrade GoldRushReward = RewardGrade.Guaranteed;
        // SHA-257: süre daraldı, altın azaldı; süre dolunca kalanlar öfkelenir.
        public const int GoldRushGold = 20;
        public const float GoldRushBaseSeconds = 28f;
        public const float GoldRushSecondsPerEnemy = 2.5f;
        /// <summary>Savaş parşömeni temizlenince küçük ödül parça (SHA-257: risk tek başına kalmasın).</summary>
        public const RewardGrade WarReward = RewardGrade.Small;
        public static readonly ulong RewardStream = SeedHash.FromString("room-rule-reward");

        [SerializeField] private SpawnDirector spawnDirector;
        [SerializeField] private Light2D ambient;
        [SerializeField] private Transform player;

        private float baseIntensity = -1f;
        private Color baseColor = Color.white;
        private readonly List<RoomRule> active = new List<RoomRule>();
        private bool rewardPending;

        /// <summary>Savaş parşömeni bu bölümde (DungeonRun Prepare'den sonra ayarlar): temizlenince küçük ödül parça.</summary>
        public bool War { get; set; }
        private ulong roomSeed;

        /// <summary>Bölüm kuralları başladı (boş liste: kural yok).</summary>
        public event Action<IReadOnlyList<RoomRule>> RulesStarted;
        /// <summary>Kural ödülü düştü ya da süre doldu: ekranda kısa yazı.</summary>
        public event Action<string> Announced;

        public IReadOnlyList<RoomRule> Active => active;
        public bool Has(RoomRule rule) => active.Contains(rule);
        /// <summary>Altın Ateşi'nin kalan süresi (sn); süre yoksa ya da bittiyse 0.</summary>
        public float TimeLeft { get; private set; }
        public bool IsTimerRunning { get; private set; }

        /// <summary>Kayıp Yadigârlar: bu bölümde bulunan / konan yadigâr sayısı (kural yoksa 0 / 0).</summary>
        public int RelicsFound { get; private set; }
        public int RelicsTotal { get; private set; }
        public bool IsRelicHuntActive => RelicsTotal > 0 && RelicsFound < RelicsTotal;
        /// <summary>Yadigâr bulundu ya da kasa açıldı (sayaç değişti).</summary>
        public event Action RelicsChanged;

        /// <summary>Bu run'da toplanan yadigârların güçleri (run boyunca oyuncuda).</summary>
        public IReadOnlyList<RelicBonus> RunRelics => runRelics;
        private readonly List<RelicBonus> runRelics = new List<RelicBonus>();
        public const string RelicGroup = "relics";
        /// <summary>Kehanet Taşı'nın getirebileceği kurallar (bölüm kurulduktan sonra da uygulanabilenler).</summary>
        public static readonly RoomRule[] OracleRules = { RoomRule.Darkness, RoomRule.BloodMoon, RoomRule.GiantHunt, RoomRule.GoldRush };
        /// <summary>Kehanetle gelen kuralın ödülü bu kat (Karanlık'ta altın çarpanı).</summary>
        public const int OracleRewardMultiplier = RuleValues.OracleRewardMultiplier;
        private int rewardMultiplier = 1;
        /// <summary>Bu bölümde kehanetle gelen kural (yoksa None).</summary>
        public RoomRule OracleRule { get; private set; }

        /// <summary>
        /// Bölümde çukur var mı (DungeonRun her bölümde ayarlar). Varsa Kehanet Karanlık getirmez: karanlıkta görülmeyen
        /// çukura düşülmesin (SHA-14; Karanlık parşömeniyle kurulan bölümde zaten çukur oyulmaz).
        /// </summary>
        public bool LevelHasPits { get; set; }

        /// <summary>Saklı Zenginlik (Hazine + Keşif): yadigârlar harita parçasıdır; DungeonRun her bölümde ayarlar.</summary>
        public bool MapFragments { get; set; }
        public const int FragmentGold = RuleValues.FragmentGold;
        public static string TreasureMapMessage => Core.Localization.Loc.Get("rules.treasure_map");

        public static string VaultMessage => Core.Localization.Loc.Get("rules.vault");

        public void Configure(SpawnDirector director, Light2D ambientLight, Transform playerTransform)
        {
            spawnDirector = director;
            ambient = ambientLight;
            player = playerTransform;
        }

        public static float GoldRushSeconds(int enemyCount) => GoldRushBaseSeconds + GoldRushSecondsPerEnemy * Mathf.Max(0, enemyCount);

        /// <summary>Yerleşimden önce: SpawnDirector'ın düşman ayarları kurallara göre.</summary>
        public void Prepare(IReadOnlyList<RoomRule> rules)
        {
            active.Clear();
            War = false;
            rewardPending = false;
            IsTimerRunning = false;
            RelicsFound = 0;
            RelicsTotal = 0;
            rewardMultiplier = 1;
            OracleRule = RoomRule.None;
            if (rules != null)
                active.AddRange(rules);
            if (spawnDirector == null)
                return;
            spawnDirector.EnemyGoldMultiplier = Has(RoomRule.Darkness) ? DarknessGold : 1f;
            spawnDirector.MinEliteChance = Has(RoomRule.GiantHunt) ? 1f : 0f;
            spawnDirector.RequiredEnemyTags = Has(RoomRule.BoneLegion) ? EnemyTags.Undead : EnemyTags.None;
            var bloodMoon = Has(RoomRule.BloodMoon);
            spawnDirector.EnemyDamageMultiplier = bloodMoon ? BloodMoonDamage : 1f;
            spawnDirector.EnemySpeedMultiplier = bloodMoon ? BloodMoonSpeed : 1f;
            spawnDirector.EnemyHealthMultiplier = bloodMoon ? BloodMoonHealth : 1f;
        }

        /// <summary>Yerleşimden sonra: ışık, Altın Ateşi süresi; ödül bölüm temizlenince.</summary>
        public void Begin(int enemyCount, ulong seed)
        {
            roomSeed = seed;
            ApplyLighting();
            rewardPending = enemyCount > 0 && HasReward();
            IsTimerRunning = Has(RoomRule.GoldRush) && enemyCount > 0;
            TimeLeft = IsTimerRunning ? GoldRushSeconds(enemyCount) : 0f;
            if (Has(RoomRule.Relics))
                BeginRelicHunt();
            if (Has(RoomRule.Mystery))
                BeginMystery();
            RulesStarted?.Invoke(active);
        }

        private void BeginMystery()
        {
            if (spawnDirector == null)
                return;
            spawnDirector.MysteryRevealed -= Announce;
            spawnDirector.MysteryRevealed += Announce;
            spawnDirector.MakeMysteryChests();
            var oracle = spawnDirector.SpawnOracle();
            if (oracle == null)
                return;
            oracle.Cast = CastOracle;
            oracle.HasEnemies = () => spawnDirector.Enemies.Remaining > 0;
        }

        /// <summary>Ekranın üstünde kısa bir duyuru (ör. meydan okumada "1. Dalga").</summary>
        public void Announce(string message) => Announced?.Invoke(message);

        /// <summary>
        /// Kehanet: bölümde olmayan bir kural (OracleRules) seçilir ve hemen uygulanır (Karanlık: ışık ve altın; Kan Ayı:
        /// yaşayan düşmanlar güçlenir; Dev Avı: yaşayanlar elit olur; Altın Ateşi: kalan düşmanlara göre süre); bölüm
        /// temizlenince ödülü iki kat. Taşın altında kalacak yazıyı döner.
        /// </summary>
        public string CastOracle()
        {
            var choices = new List<RoomRule>();
            foreach (var rule in OracleRules)
            {
                if (!Has(rule) && !(rule == RoomRule.Darkness && LevelHasPits))
                    choices.Add(rule);
            }
            if (choices.Count == 0)
                return Core.Localization.Loc.Get("world.oracle.silent");
            var chosen = new SeededRandom(SeedHash.Combine(roomSeed, OracleStone.OracleStream)).Pick(choices);
            OracleRule = chosen;
            active.Add(chosen);
            rewardMultiplier = OracleRewardMultiplier;
            var remaining = spawnDirector != null ? spawnDirector.Enemies.Remaining : 0;
            switch (chosen)
            {
                case RoomRule.Darkness:
                    if (spawnDirector != null)
                        spawnDirector.EnemyGoldMultiplier = DarknessGold * OracleRewardMultiplier;
                    break;
                case RoomRule.BloodMoon:
                    if (spawnDirector != null)
                    {
                        spawnDirector.EnemyDamageMultiplier = BloodMoonDamage;
                        spawnDirector.EnemySpeedMultiplier = BloodMoonSpeed;
                        spawnDirector.EmpowerAlive(BloodMoonDamage, BloodMoonSpeed);
                    }
                    break;
                case RoomRule.GiantHunt:
                    if (spawnDirector != null)
                        spawnDirector.MakeAllElite();
                    break;
                case RoomRule.GoldRush:
                    IsTimerRunning = remaining > 0;
                    TimeLeft = IsTimerRunning ? GoldRushSeconds(remaining) : 0f;
                    break;
            }
            ApplyLighting();
            rewardPending = remaining > 0 && HasReward();
            RulesStarted?.Invoke(active);
            var name = RoomRules.NameOf(chosen);
            Announced?.Invoke(Core.Localization.Loc.Format("rules.oracle_announce", name));
            return Core.Localization.Loc.Format("rules.oracle_result", name);
        }

        private void BeginRelicHunt()
        {
            var map = FindFirstObjectByType<MapExploration>();
            if (map != null)
                map.RevealAll();
            if (spawnDirector == null)
                return;
            var relics = spawnDirector.SpawnRelics();
            RelicsTotal = relics.Count;
            foreach (var relic in relics)
            {
                if (MapFragments)
                    relic.MakeFragment();
                relic.Collected += OnRelicCollected;
            }
        }

        /// <summary>Yadigâr alındı: gücü run boyunca eklenir; sonuncusuysa kasa açılır.</summary>
        public void OnRelicCollected(RelicPickup relic)
        {
            if (relic == null || RelicsFound >= RelicsTotal)
                return;
            RelicsFound++;
            string line;
            if (relic.IsFragment)
            {
                if (spawnDirector != null)
                    spawnDirector.DropGold(FragmentGold, relic.transform.position,
                        SeedHash.Combine(roomSeed, RelicHunt.RelicStream, (ulong)RelicsFound), GoldSource.Chest);
                line = Core.Localization.Loc.Format("rules.map_fragment", FragmentGold, RelicsFound, RelicsTotal);
            }
            else
            {
                runRelics.Add(relic.Bonus);
                ApplyRelics();
                line = Core.Localization.Loc.Format("rules.relic_found", RelicHunt.NameOf(relic.Bonus), RelicHunt.EffectOf(relic.Bonus), RelicsFound,
                    RelicsTotal);
            }
            if (RelicsFound >= RelicsTotal)
            {
                if (spawnDirector != null)
                    spawnDirector.SpawnVault();
                SfxPlayer.Play(SfxId.Victory, relic.transform.position);
                line += "\n" + VaultMessage;
                if (relic.IsFragment)
                {
                    foreach (var hidden in FindObjectsByType<HiddenChest>(FindObjectsInactive.Include))
                        hidden.Mark();
                    line += "\n" + TreasureMapMessage;
                }
            }
            Announced?.Invoke(line);
            RelicsChanged?.Invoke();
        }

        /// <summary>Yeni run: yadigâr güçleri silinir.</summary>
        public void ResetRun()
        {
            runRelics.Clear();
            ApplyRelics();
        }

        private bool relicsApplied;

        private void ApplyRelics()
        {
            // Hiç yadigâr eklenmemişse silinecek bir şey de yok (yeni run başında oyuncuya dokunmaz).
            if (runRelics.Count == 0 && !relicsApplied)
                return;
            var upgrades = player != null ? player.GetComponent<PlayerUpgrades>() : null;
            if (upgrades == null)
                return;
            relicsApplied = runRelics.Count > 0;
            var modifiers = new List<StatModifier>(runRelics.Count);
            foreach (var bonus in runRelics)
                modifiers.Add(RelicHunt.ModifierOf(bonus));
            upgrades.SetTemporaryModifiers(RelicGroup, modifiers);
        }

        /// <summary>Kuralsız bölüm (boss odası): her şey varsayılana döner.</summary>
        public void ClearRules()
        {
            Prepare(null);
            Begin(0, 0UL);
        }

        public void OnEnemiesRemaining(int remaining)
        {
            if (remaining > 0 || !rewardPending)
                return;
            rewardPending = false;
            var timerWon = IsTimerRunning && TimeLeft > 0f;
            IsTimerRunning = false;
            GrantRewards(timerWon);
        }

        /// <summary>Altın Ateşi'nin sayacı (testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            if (!IsTimerRunning)
                return;
            TimeLeft = Mathf.Max(0f, TimeLeft - deltaTime);
            if (TimeLeft > 0f)
                return;
            IsTimerRunning = false;
            if (spawnDirector != null)
                spawnDirector.EmpowerAlive(RuleValues.GoldRushRageDamage, RuleValues.GoldRushRageSpeed);
            Announced?.Invoke(Core.Localization.Loc.Get("rules.gold_rush_failed"));
        }

        private void Update() => Tick(Time.deltaTime);

        private bool HasReward() =>
            War || Has(RoomRule.GiantHunt) || Has(RoomRule.BoneLegion) || Has(RoomRule.BloodMoon) || Has(RoomRule.GoldRush);

        private void GrantRewards(bool goldRushWon)
        {
            var at = player != null ? player.position : transform.position;
            var grade = RewardGrade.Small;
            if (Has(RoomRule.GiantHunt) && GiantHuntReward > grade)
                grade = GiantHuntReward;
            if (Has(RoomRule.BoneLegion) && BoneLegionReward > grade)
                grade = BoneLegionReward;
            if (War && WarReward > grade)
                grade = WarReward;
            if (Has(RoomRule.GoldRush) && goldRushWon && GoldRushReward > grade)
                grade = GoldRushReward;
            var gear = War || Has(RoomRule.GiantHunt) || Has(RoomRule.BoneLegion) || (Has(RoomRule.GoldRush) && goldRushWon);
            var seed = SeedHash.Combine(roomSeed, RewardStream);
            var lines = new List<string>();

            var times = Mathf.Max(1, rewardMultiplier);
            if (spawnDirector != null)
            {
                for (var i = 0; i < times; i++)
                {
                    var each = i == 0 ? seed : SeedHash.Combine(seed, 100UL + (ulong)i);
                    if (gear)
                        spawnDirector.DropRuleReward(at, each, grade);
                    if (Has(RoomRule.BloodMoon))
                        spawnDirector.DropUpgradeOrb(at, SeedHash.Combine(each, 1UL));
                    if (Has(RoomRule.GoldRush) && goldRushWon)
                        spawnDirector.DropGold(GoldRushGold, at, SeedHash.Combine(each, 2UL), GoldSource.Chest);
                }
            }
            if (gear)
                lines.Add(times > 1 ? Core.Localization.Loc.Format("rules.reward.gear_many", times) : Core.Localization.Loc.Get("rules.reward.gear"));
            if (Has(RoomRule.BloodMoon))
                lines.Add(times > 1 ? Core.Localization.Loc.Format("rules.reward.orb_many", times) : Core.Localization.Loc.Get("rules.reward.orb"));
            if (Has(RoomRule.GoldRush) && goldRushWon)
                lines.Add(Core.Localization.Loc.Format("common.gold_amount", GoldRushGold * times));
            if (lines.Count == 0)
                return;
            SfxPlayer.Play(SfxId.Victory, at);
            Announced?.Invoke(Core.Localization.Loc.Format("rules.reward", string.Join(", ", lines)));
        }

        private void OnDestroy() => LightFlicker.RadiusScale = 1f;

        private void ApplyLighting()
        {
            if (ambient == null)
            {
                LightFlicker.RadiusScale = Has(RoomRule.Darkness) ? DarknessTorchScale : 1f;
                return;
            }
            if (baseIntensity < 0f)
            {
                baseIntensity = ambient.intensity;
                baseColor = ambient.color;
            }
            var intensity = baseIntensity;
            var color = baseColor;
            if (Has(RoomRule.BloodMoon))
            {
                color = BloodMoonColor;
                intensity *= BloodMoonAmbient;
            }
            if (Has(RoomRule.Darkness))
                intensity *= DarknessAmbient;
            LightFlicker.RadiusScale = Has(RoomRule.Darkness) ? DarknessTorchScale : 1f;
            ambient.intensity = intensity;
            ambient.color = color;
        }
    }
}
