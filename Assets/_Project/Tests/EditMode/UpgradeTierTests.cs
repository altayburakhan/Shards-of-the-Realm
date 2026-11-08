using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Tier'lı savaşçı yükseltmeleri: yeni tier öncekinin yerini alır.</summary>
    public class UpgradeTierTests
    {
        private GameObject player;
        private PlayerUpgrades upgrades;
        private PlayerCombat combat;

        private static UpgradeDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(WarriorUpgradesBuilder.PathOf(id));

        [SetUp]
        public void SetUp()
        {
            WarriorUpgradesBuilder.Apply();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab);
            upgrades = player.GetComponent<PlayerUpgrades>();
            combat = player.GetComponent<PlayerCombat>();
            // EditMode'da Awake çalışmaz: yükseltme bileşeni değerleri kurmak için elle uyandırılır.
            typeof(PlayerUpgrades).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(upgrades, null);
            typeof(PlayerCombat).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(combat, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        [Test]
        public void WarriorUpgrades_AreTiered_WithSubclasses()
        {
            foreach (var (id, subclass) in new[] { ("heavy_blow", "Fighter"), ("wide_range", "Fighter"),
                         ("sturdy_shield", "Sentinel"), ("face_to_face", "Sentinel"),
                         ("counter_attack", "Sentinel"), ("turtle", "Sentinel"),
                         ("sword_master", "Fighter"), ("blood_passion", "Fighter"),
                         ("battle_rhythm", "Fighter"), ("perfect_block", "Sentinel") })
            {
                var upgrade = Load(id);
                Assert.IsNotNull(upgrade, id);
                Assert.IsTrue(upgrade.IsTiered, id);
                Assert.AreEqual(3, upgrade.MaxLevel, $"{id}: 3 tier");
                Assert.AreEqual(subclass, upgrade.subclass, id);
                Assert.AreEqual(PlayerUpgrades.WarriorClassId, upgrade.classId, id);
            }
            Assert.IsNull(Load("kill_shield"), "Kill Shield artık Yüzyüze");
        }

        [Test]
        public void NextTier_ReplacesPrevious()
        {
            // Temel değerler Unity'den (Player.prefab) ayarlanır: beklenenler onlara göre hesaplanır.
            var baseKnockback = combat.Knockback;
            var baseCooldown = combat.AttackCooldownSeconds;
            var heavy = Load("heavy_blow");
            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(13f, combat.AttackDamage, 0.001f, "Tier 1: 10 × 1.3");
            Assert.AreEqual(baseKnockback + 2f, combat.Knockback, 0.001f, "İtme +2");
            Assert.AreEqual(baseCooldown / 0.8f, combat.AttackCooldownSeconds, 0.001f, "Saldırı hızı -%20");

            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(16f, combat.AttackDamage, 0.001f, "Tier 2: 10 × 1.6 (Tier 1'in ×1.3'ü gider)");
            Assert.AreEqual(baseKnockback + 4f, combat.Knockback, 0.001f, "İtme +4 (Tier 1'in +2'si gider)");
            Assert.AreEqual(baseCooldown / 0.6f, combat.AttackCooldownSeconds, 0.001f, "Saldırı hızı -%40");

            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(20f, combat.AttackDamage, 0.001f, "Tier 3: ×2");
            Assert.AreEqual(baseKnockback + 6f, combat.Knockback, 0.001f, "İtme +6");
            Assert.AreEqual(baseCooldown / 0.4f, combat.AttackCooldownSeconds, 0.001f, "Saldırı hızı -%60");
            Assert.IsFalse(upgrades.CanTake(heavy), "3 tier bitti");
        }

        [Test]
        public void Tiers_KeepGeneralUpgrades()
        {
            upgrades.Apply(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DungeonSceneBuilder.UpgradeFolder}/strength.asset"));
            upgrades.Apply(Load("heavy_blow"));
            upgrades.Apply(Load("heavy_blow"));
            Assert.AreEqual(10f * (1f + 0.6f + 0.15f * PlayerStats.StackFalloff), combat.AttackDamage, 0.001f,
                "Güç kalır, yalnızca Ağır Darbe tier'ı değişir; yüzdeler toplanır, ikinci bonus azalarak (SHA-5)");
        }

        [Test]
        public void WideRange_AndSturdyShield_ChangeReachAndBlock()
        {
            var baseArc = combat.SwingArc;
            var baseRange = combat.AttackRange;
            upgrades.Apply(Load("wide_range"));
            upgrades.Apply(Load("wide_range"));
            Assert.AreEqual(baseArc + 30f, combat.SwingArc, 0.001f, "Açı +30");
            Assert.AreEqual(baseRange + 1f, combat.AttackRange, 0.001f, "Menzil +1");
            upgrades.Apply(Load("wide_range"));
            Assert.AreEqual(baseRange + 2f, combat.AttackRange, 0.001f, "Tier 3: menzil +2");
            Assert.AreEqual(baseArc + 80f, combat.SwingArc, 0.001f, "Tier 3: açı +80");

            upgrades.Apply(Load("sturdy_shield"));
            Assert.AreEqual(0.95f, combat.BlockReduction, 0.001f);
            Assert.AreEqual(0.5f, combat.BlockMoveMultiplier, 0.001f, "Tier 1'de blokta hâlâ yavaş");
            upgrades.Apply(Load("sturdy_shield"));
            Assert.AreEqual(1f, combat.BlockReduction, 0.001f, "Tier 2: hasarın tamamı");
            Assert.AreEqual(1f, combat.BlockMoveMultiplier, 0.001f, "Tier 2: blokta yavaşlama yok");
        }

        [Test]
        public void FaceToFace_TierSetsDurationAndReduction()
        {
            upgrades.Apply(Load("face_to_face"));
            var shield = player.GetComponent<KillShield>();
            Assert.IsNotNull(shield);
            Assert.AreEqual(1f, shield.Seconds, 0.001f);
            Assert.AreEqual(0.4f, shield.Reduction, 0.001f);
            upgrades.Apply(Load("face_to_face"));
            upgrades.Apply(Load("face_to_face"));
            Assert.AreEqual(2f, shield.Seconds, 0.001f);
            Assert.AreEqual(0.7f, shield.Reduction, 0.001f, "Tier 3");
        }

        private Health Enemy(int hp, Vector3 position)
        {
            var go = new GameObject("Enemy", typeof(Rigidbody2D));
            go.transform.position = position;
            var health = go.AddComponent<Health>();
            health.Configure(hp, Faction.Enemy, 0f);
            go.AddComponent<Stagger>();
            enemies.Add(go);
            return health;
        }

        private readonly System.Collections.Generic.List<GameObject> enemies = new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void DestroyEnemies()
        {
            foreach (var go in enemies)
                Object.DestroyImmediate(go);
            enemies.Clear();
        }

        /// <summary>Sağdaki düşmandan oyuncuya gelen vuruş; oyuncu sağa bakıp blokluyor.</summary>
        private DamageInfo BlockedHitFrom(Health attacker)
        {
            combat.SetAim(Vector2.right);
            combat.SetBlocking(true);
            var hit = new DamageInfo(10, player.transform.position - attacker.transform.position, 1f, attacker.gameObject);
            return combat.Filter(hit);
        }

        [Test]
        public void Turtle_WidensShield_AndHurtsAttacker()
        {
            var turtle = Load("turtle");
            Assert.AreEqual("Sentinel", turtle.subclass);
            upgrades.Apply(turtle);
            Assert.AreEqual(180f, combat.BlockArc, 0.001f, "150 + 30");
            var attacker = Enemy(50, player.transform.position + Vector3.right);
            BlockedHitFrom(attacker);
            Assert.AreEqual(50, attacker.Current, "Tier 1'de yansıma yok");

            upgrades.Apply(turtle);
            Assert.AreEqual(270f, combat.BlockArc, 0.001f);
            BlockedHitFrom(attacker);
            Assert.AreEqual(45, attacker.Current, "Tier 2: saldırgan 5 hasar alır");

            upgrades.Apply(turtle);
            Assert.AreEqual(360f, combat.BlockArc, 0.001f, "Tier 3: her yön");
            var behind = Enemy(50, player.transform.position + Vector3.left);
            var kept = BlockedHitFrom(behind);
            Assert.Less(kept.Amount, 10, "Arkadan gelen vuruş da bloklanır (360°)");
            Assert.AreEqual(40, behind.Current, "Tier 3: azami canın (100) %10'u = 10 hasar");
        }

        private static void Wake(Component component) =>
            component.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(component, null);

        [Test]
        public void BattleRhythm_StacksPerSwing_ResetsOnHit_Tier3CritsAtFull()
        {
            var rhythmUpgrade = Load("battle_rhythm");
            var baseDamage = combat.AttackDamage;
            var baseCooldown = combat.AttackCooldownSeconds;
            upgrades.Apply(rhythmUpgrade);
            var rhythm = player.GetComponent<BattleRhythm>();
            Assert.IsNotNull(rhythm);
            Wake(rhythm);

            rhythm.OnHitLanded(null, Vector2.right, 0f, 5);
            rhythm.OnHitLanded(null, Vector2.right, 0f, 5);
            Assert.AreEqual(1, rhythm.Stacks, "Aynı savurmanın ikinci isabeti yük vermez");
            for (var i = 0; i < 10; i++)
                rhythm.AddStack();
            Assert.AreEqual(5, rhythm.Stacks, "Tier 1: en fazla 5 yük");
            Assert.AreEqual(baseDamage * 1.1f, combat.AttackDamage, 0.01f, "5 yük × %2");
            Assert.IsFalse(rhythm.CritArmed, "Kritik yalnızca Tier 3'te");

            rhythm.OnDamaged(new DamageInfo(5, Vector2.left, 0f, null), 5);
            Assert.AreEqual(0, rhythm.Stacks, "Vuruş hasarı yükleri boşaltır");
            Assert.AreEqual(baseDamage, combat.AttackDamage, 0.01f);
            rhythm.AddStack();
            rhythm.OnDamaged(new DamageInfo(0, Vector2.left, 0f, null), 0);
            rhythm.OnDamaged(new DamageInfo(3, Vector2.zero, 0f, null, false, DamageKind.Poison), 3);
            Assert.AreEqual(1, rhythm.Stacks, "Bloklanan vuruş ve süreli hasar yükleri bozmaz");

            upgrades.Apply(rhythmUpgrade);
            upgrades.Apply(rhythmUpgrade);
            for (var i = 0; i < 12; i++)
                rhythm.AddStack();
            Assert.AreEqual(10, rhythm.Stacks, "Tier 3: en fazla 10 yük");
            Assert.AreEqual(baseDamage * 1.3f, combat.AttackDamage, 0.01f, "10 yük × %3");
            Assert.AreEqual(baseCooldown / 1.2f, combat.AttackCooldownSeconds, 0.001f, "10 yük × %2 saldırı hızı");
            Assert.IsTrue(combat.ForceNextCrit, "Yükler dolunca sıradaki savurma kritik");

            combat.ForceNextCrit = false; // savurma kritiği harcadı
            rhythm.OnAttacked(1);
            Assert.AreEqual(0, rhythm.Stacks, "Kritik savurmadan sonra yükler boşalır");
            Assert.IsFalse(rhythm.CritArmed);
        }

        [Test]
        public void AttackSpeedChange_KeepsRemainingCooldown()
        {
            var previous = new ShardsOfTheRealm.Core.Cooldown(1f);
            previous.TryUse(10f);
            var faster = new ShardsOfTheRealm.Core.Cooldown(0.5f);
            faster.CarryRemaining(previous, 10.2f);
            Assert.AreEqual(0.5f, faster.Remaining(10.2f), 0.001f, "Kalan süre yeni süreyi aşamaz");
            var slower = new ShardsOfTheRealm.Core.Cooldown(2f);
            slower.CarryRemaining(previous, 10.2f);
            Assert.AreEqual(0.8f, slower.Remaining(10.2f), 0.001f, "Kalan süre taşınır, sıfırlanmaz");
        }

        [Test]
        public void PerfectBlock_OnlyRightAfterRaisingShield_TiersAddStunDamageAndDodge()
        {
            Assert.IsTrue(PerfectBlock.IsPerfect(0.1f));
            Assert.IsFalse(PerfectBlock.IsPerfect(0.5f), "Kalkan uzun süredir kalkıksa kusursuz değil");

            var blockUpgrade = Load("perfect_block");
            upgrades.Apply(blockUpgrade);
            var perfect = player.GetComponent<PerfectBlock>();
            Assert.IsNotNull(perfect);
            Wake(perfect);
            var attacker = Enemy(50, player.transform.position + Vector3.right);
            attacker.gameObject.AddComponent<CircleCollider2D>().radius = 0.3f;
            Physics2D.SyncTransforms();
            var stagger = attacker.GetComponent<Stagger>();

            BlockedHitFrom(attacker);
            typeof(PlayerCombat).GetProperty("BlockStartedAt").SetValue(combat, Time.time - 1f);
            perfect.OnBlocked(default);
            Assert.IsFalse(stagger.IsStaggered, "Geç blok dalga çıkarmaz");

            typeof(PlayerCombat).GetProperty("BlockStartedAt").SetValue(combat, Time.time);
            perfect.OnBlocked(default);
            Assert.IsTrue(stagger.IsStaggered, "Tier 1: yakındaki düşman itilir");
            Assert.IsTrue(stagger.IsStunned, "Tier 1: 2 sn sersemletir");
            Assert.AreEqual(50, attacker.Current, "Tier 1'de hasar yok");

            upgrades.Apply(blockUpgrade);
            perfect.Shockwave();
            Assert.IsTrue(stagger.IsStunned, "Tier 2: sersemletir");
            Assert.AreEqual(50, attacker.Current, "Tier 2'de hasar yok");

            upgrades.Apply(blockUpgrade);
            var dodge = player.GetComponent<PlayerDodge>();
            var refills = (System.Collections.Generic.List<float>)typeof(PlayerDodge)
                .GetField("refills", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(dodge);
            refills.Add(Time.time + 5f);
            Assert.AreEqual(0, dodge.Charges);
            Assert.AreEqual(1, perfect.Shockwave(), "Bir düşman etkilendi");
            Assert.AreEqual(50 - Mathf.RoundToInt(combat.AttackDamage), attacker.Current, "Tier 3: kılıç hasarının %100'ü");
            Assert.AreEqual(dodge.MaxCharges, dodge.Charges, "Tier 3: yuvarlanma hakları dolar");
        }

        [Test]
        public void SturdyShieldTier3_StunsBlockedAttacker()
        {
            var attacker = Enemy(50, player.transform.position + Vector3.right);
            upgrades.Apply(Load("sturdy_shield"));
            upgrades.Apply(Load("sturdy_shield"));
            BlockedHitFrom(attacker);
            Assert.IsFalse(attacker.GetComponent<Stagger>().IsStunned, "Tier 2'de sersemletme yok");
            upgrades.Apply(Load("sturdy_shield"));
            var kept = BlockedHitFrom(attacker);
            Assert.AreEqual(0, kept.Amount, "Hasarın tamamı kesilir");
            Assert.IsTrue(attacker.GetComponent<Stagger>().IsStunned, "Tier 3: bloklanan saldırgan sersemler");
        }

        [Test]
        public void CounterAttack_TiersRaiseMultiplier_AndTier3Executes()
        {
            var counterUpgrade = Load("counter_attack");
            Assert.AreEqual(3, counterUpgrade.MaxLevel);
            upgrades.Apply(counterUpgrade);
            var counter = player.GetComponent<CounterAttack>();
            typeof(CounterAttack).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(counter, null);
            var attacker = Enemy(500, player.transform.position + Vector3.right);

            counter.OnBlocked(default);
            Assert.AreEqual(1.5f, combat.PendingAttackMultiplier, 0.001f, "Tier 1: 1.5×");
            Assert.IsFalse(combat.PendingExecute);

            combat.PendingAttackMultiplier = 1f;
            upgrades.Apply(counterUpgrade);
            counter.OnBlocked(default);
            Assert.AreEqual(2f, combat.PendingAttackMultiplier, 0.001f, "Tier 2: 2×");

            combat.PendingAttackMultiplier = 1f;
            upgrades.Apply(counterUpgrade);
            counter.OnBlocked(default);
            Assert.AreEqual(3f, combat.PendingAttackMultiplier, 0.001f, "Tier 3: 3×");
            Assert.IsTrue(combat.PendingExecute, "Tier 3: boss ve elit olmayanı doğrudan öldürür");
        }

        [Test]
        public void CounterAttackKill_GrantsInvulnerabilityAndTemporarySpeed()
        {
            var baseCooldown = combat.AttackCooldownSeconds;
            var counterUpgrade = Load("counter_attack");
            for (var i = 0; i < 3; i++)
                upgrades.Apply(counterUpgrade);
            var counter = player.GetComponent<CounterAttack>();
            typeof(CounterAttack).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(counter, null);
            var movement = player.GetComponent<PlayerMovement>();
            var baseSpeed = movement.MoveSpeed;

            counter.OnBlocked(default);
            typeof(PlayerCombat).GetProperty("SwingIsCounter").SetValue(combat, true);
            counter.OnKilled(null);
            Assert.IsTrue(player.GetComponent<Health>().IsInvulnerable, "2 sn hasar almaz");
            Assert.IsTrue(counter.IsBuffActive);
            Assert.AreEqual(baseSpeed + 2f, movement.MoveSpeed, 0.001f, "Hareket hızı +2");
            Assert.AreEqual(baseCooldown / 1.6f, combat.AttackCooldownSeconds, 0.001f, "Saldırı hızı +%60");
        }

        [Test]
        public void SwordMaster_ReducesThenRemovesCleaveFalloff_Tier3Dashes()
        {
            var master = Load("sword_master");
            Assert.AreEqual("Fighter", master.subclass);
            var baseFalloff = combat.CleaveFalloff;
            Assert.Greater(baseFalloff, 0f, "Temel: her sonraki düşman biraz az hasar alır");
            upgrades.Apply(master);
            Assert.AreEqual(baseFalloff * 0.5f, combat.CleaveFalloff, 0.001f, "Tier 1: azalma yarıya");
            upgrades.Apply(master);
            Assert.AreEqual(0f, combat.CleaveFalloff, 0.001f, "Tier 2: herkes aynı hasar");
            Assert.IsNull(player.GetComponent<FighterEffects>(), "Tier 2'de atılma yok");

            upgrades.Apply(master);
            var effects = player.GetComponent<FighterEffects>();
            Assert.IsNotNull(effects);
            Assert.AreEqual(2f, effects.ComboDashDistance, 0.001f);
            typeof(FighterEffects).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(effects, null);
            var movement = player.GetComponent<PlayerMovement>();
            combat.SetAim(Vector2.right);
            effects.OnAttacked(2);
            Assert.IsFalse(movement.IsDashing, "Kombo değil: atılma yok");
            effects.OnAttacked(3);
            Assert.IsTrue(movement.IsDashing, "Kombo (3. saldırı): atılır");
        }

        [Test]
        public void ComboDash_FollowsMovementDirection()
        {
            Assert.AreEqual(Vector2.up, FighterEffects.DashDirection(new Vector2(0f, 0.5f), Vector2.right), "Yürürken hareket yönüne");
            Assert.AreEqual(Vector2.right, FighterEffects.DashDirection(Vector2.zero, new Vector2(3f, 0f)), "Dururken nişan yönüne");
        }

        [Test]
        public void ComboStreak_ThirdConsecutiveAttack()
        {
            Assert.IsTrue(PlayerCombat.ContinuesStreak(0.5f, 0.5f), "Bekleme biter bitmez saldırı seriyi sürdürür");
            Assert.IsTrue(PlayerCombat.ContinuesStreak(0.5f + PlayerCombat.ComboWindow - 0.01f, 0.5f));
            Assert.IsFalse(PlayerCombat.ContinuesStreak(0.5f + PlayerCombat.ComboWindow + 0.01f, 0.5f), "Ara verince seri bozulur");
            Assert.IsFalse(PlayerCombat.IsCombo(1));
            Assert.IsFalse(PlayerCombat.IsCombo(2));
            Assert.IsTrue(PlayerCombat.IsCombo(3));
            Assert.IsTrue(PlayerCombat.IsCombo(6), "Seri sürerse her 3. saldırı Kombo");
        }

        [Test]
        public void Bleeding_TicksStacksAndExpires()
        {
            var target = Enemy(100, Vector3.right * 5f);
            var bleeding = target.gameObject.AddComponent<Bleeding>();
            bleeding.Apply(3f, 1, player);
            bleeding.Apply(3f, 1, player);
            Assert.AreEqual(1, bleeding.Stacks, "Tier 1: kat birikmez");
            bleeding.Tick(1f);
            Assert.AreEqual(95, target.Current, "Saniyede 5 hasar");

            bleeding.Apply(3f, 3, player);
            bleeding.Apply(3f, 3, player);
            bleeding.Apply(3f, 3, player);
            Assert.AreEqual(3, bleeding.Stacks, "En fazla 3 kat");
            bleeding.Tick(1f);
            Assert.AreEqual(80, target.Current, "3 kat: saniyede 15");
            bleeding.Tick(5f);
            Assert.AreEqual(50, target.Current, "Kalan 2 sn daha kanar, sonra durur");
            Assert.IsFalse(bleeding.IsBleeding);
            Assert.AreEqual(0, bleeding.Stacks);
        }

        [Test]
        public void BloodPassion_BleedsTargets_Tier3HealsFromBleed()
        {
            var passion = Load("blood_passion");
            upgrades.Apply(passion);
            Assert.AreEqual(11f, combat.AttackDamage, 0.001f, "Tier 1: +%10");
            var effects = player.GetComponent<FighterEffects>();
            Assert.AreEqual(3f, effects.BleedSeconds, 0.001f);
            Assert.AreEqual(1, effects.BleedMaxStacks);

            upgrades.Apply(passion);
            upgrades.Apply(passion);
            Assert.AreEqual(13f, combat.AttackDamage, 0.001f, "Tier 3: +%30");
            Assert.AreEqual(3, effects.BleedMaxStacks);
            Assert.AreEqual(0.1f, effects.Lifesteal, 0.001f);

            typeof(FighterEffects).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(effects, null);
            var target = Enemy(100, Vector3.right * 5f);
            effects.OnHitLanded(target, Vector2.right, 0f, 10);
            Assert.IsTrue(target.GetComponent<Bleeding>().IsBleeding, "Vurulan düşman kanar");

            var playerHealth = player.GetComponent<Health>();
            playerHealth.TakeDamageOverTime(50, null);
            effects.OnBled(5);
            effects.OnBled(5);
            Assert.AreEqual(51, playerHealth.Current, "10 kanama hasarının %10'u = 1 can");
        }

        [Test]
        public void HeavyBlow_WallSlam_OnlyWhenPushedIntoAWall()
        {
            // Sahnedeki duvarlardan uzakta.
            var target = Enemy(100, new Vector3(5000f, 5000f, 0f));
            var collider = target.gameObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.3f;
            var wall = new GameObject("Wall", typeof(Rigidbody2D));
            enemies.Add(wall);
            wall.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            wall.transform.position = target.transform.position + Vector3.right * 1.2f;   // duvarın yüzü 0.7 ötede
            Physics2D.SyncTransforms();

            Assert.IsTrue(FighterEffects.HitsWall(target, Vector2.right, 10f), "10 itme: 0.75 + yarıçap duvara yeter");
            Assert.IsFalse(FighterEffects.HitsWall(target, Vector2.left, 10f), "Öbür yönde duvar yok");
            Assert.IsFalse(FighterEffects.HitsWall(target, Vector2.right, 2f), "Zayıf itme duvara ulaşmaz");

            var heavy = Load("heavy_blow");
            upgrades.Apply(heavy);
            Assert.IsNull(player.GetComponent<FighterEffects>(), "Tier 1'de yapıya çarpma yok");
            upgrades.Apply(heavy);
            var effects = player.GetComponent<FighterEffects>();
            Assert.AreEqual(30f, effects.WallSlamDamage, 0.001f);
            effects.OnHitLanded(target, Vector2.right, 10f, 0);
            Assert.AreEqual(70, target.Current, "Yapıya çarpan düşman 30 ek hasar alır");
            upgrades.Apply(heavy);
            Assert.AreEqual(50f, effects.WallSlamDamage, 0.001f, "Tier 3: 50");
        }

        [Test]
        public void Card_ShowsNextTierAndSubclass()
        {
            var text = UpgradeChoiceScreen.CardText(Load("heavy_blow"), 1);
            StringAssert.Contains("Ağır Darbe [Fighter]", text);
            StringAssert.Contains("Tier 2/3", text);
            StringAssert.Contains("+%60", text, "Alınacak tier'ın açıklaması");
        }
    }
}
