using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Ekipman_Listesi.txt: ilk takımların tier değerleri ve takım bonusları.</summary>
    public class EquipmentSetTests
    {
        private readonly List<Object> created = new List<Object>();

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        [TearDown]
        public void Cleanup()
        {
            foreach (var wall in Object.FindObjectsByType<ShieldWall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(wall.gameObject);
            foreach (var pickup in Object.FindObjectsByType<EquipmentPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(pickup.gameObject);
            foreach (var flipbook in Object.FindObjectsByType<EffectFlipbook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(flipbook.gameObject);
            foreach (var obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
        }

        private GameObject Player()
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            created.Add(player);
            player.transform.position = new Vector3(500f, 500f, 0f);
            return player;
        }

        private static float Total(EquipmentDefinition item, EquipmentTier tier, PlayerStat stat)
        {
            var total = 0f;
            foreach (var modifier in item.ModifiersFor(tier))
                if (modifier.stat == stat)
                    total += modifier.value;
            return total;
        }

        [Test]
        public void IronSword_TierDamageAddsToBase()
        {
            var iron = Load("iron_sword");
            Assert.AreEqual(3f, Total(iron, EquipmentTier.White, PlayerStat.AttackDamage));
            Assert.AreEqual(8f, Total(iron, EquipmentTier.Green, PlayerStat.AttackDamage));
            Assert.AreEqual(15f, Total(iron, EquipmentTier.Blue, PlayerStat.AttackDamage));
            Assert.AreEqual(25f, Total(iron, EquipmentTier.Purple, PlayerStat.AttackDamage));
            Assert.AreEqual(43f, Total(iron, EquipmentTier.Orange, PlayerStat.AttackDamage));
        }

        [Test]
        public void IronShield_TiersRaiseBashAndMaxHealth()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var bash = player.GetComponent<ShieldBash>();
            equipment.Equip(Load("iron_shield"), EquipmentTier.White);
            var baseDamage = bash.Damage;
            var baseStun = bash.StunSeconds;

            equipment.Equip(Load("iron_shield"), EquipmentTier.Purple);
            Assert.AreEqual(baseDamage + 40, bash.Damage);
            Assert.AreEqual(baseStun + 2f, bash.StunSeconds, 0.001f);
            Assert.AreEqual(50f, Total(Load("iron_shield"), EquipmentTier.Purple, PlayerStat.MaxHealth));
            Assert.AreEqual(100f, Total(Load("iron_shield"), EquipmentTier.Orange, PlayerStat.MaxHealth));
        }

        [Test]
        public void IronSet_FlatReduction_OnlyWithBothPieces_TakesHigherTier()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            Assert.IsNotNull(effects);
            var hit = new DamageInfo(20, Vector2.right);

            equipment.Equip(Load("iron_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("wooden_shield"));
            Assert.AreEqual(20, effects.Filter(hit).Amount, "Kalkan başka takımdansa bonus yok");

            equipment.Equip(Load("iron_shield"), EquipmentTier.White);
            Assert.IsTrue(equipment.HasFullSet);
            Assert.AreEqual(10, effects.Filter(hit).Amount, "Turuncu kılıç: -10");

            equipment.Equip(Load("iron_sword"), EquipmentTier.Purple);
            Assert.AreEqual(14, effects.Filter(hit).Amount, "Mor kılıç, beyaz kalkan: -6");

            equipment.Equip(Load("iron_shield"), EquipmentTier.Orange);
            Assert.AreEqual(10, effects.Filter(hit).Amount, "İki parçadan büyüğü (birikmez)");
        }

        [Test]
        public void FlatReduction_LeavesAtLeastOne()
        {
            Assert.AreEqual(1, EquipmentEffects.ReduceFlat(5, 10f));
            Assert.AreEqual(0, EquipmentEffects.ReduceFlat(0, 10f));
            Assert.AreEqual(7, EquipmentEffects.ReduceFlat(7, 0f));
        }

        [Test]
        public void Tooltip_ListsTierEffectsAndSetBonus()
        {
            var text = EquipmentPanel.Describe(Load("iron_shield"), EquipmentTier.Orange);
            StringAssert.Contains("Azami can +100", text);
            StringAssert.Contains("Kalkan vuruşu +60 hasar", text);
            StringAssert.Contains("Takım bonusu: alınan hasar -10", text);
        }

        [Test]
        public void Gold_ChestChanceRoomGoldAndSetScrolls()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            equipment.Equip(Load("gold_sword"), EquipmentTier.Green);
            equipment.Equip(Load("wooden_shield"));
            Assert.AreEqual(0.07f, equipment.ChestChanceBonus, 0.0001f, "Temel %5 + yeşil %2");
            Assert.AreEqual(0f, equipment.Effect(EquipmentEffect.RoomGold));

            equipment.Equip(Load("gold_sword"), EquipmentTier.Orange);
            Assert.AreEqual(0f, equipment.SetEffect(EquipmentEffect.SetScrollsPerRoom), "Altın Kalkan yoksa parşömen yok");
            equipment.Equip(Load("gold_shield"), EquipmentTier.Blue);
            Assert.AreEqual(0.15f + 0.08f, equipment.ChestChanceBonus, 0.0001f);
            Assert.AreEqual(7f, equipment.Effect(EquipmentEffect.RoomGold), "Turuncu 5 + mavi 2 altın");
            Assert.AreEqual(2f, equipment.SetEffect(EquipmentEffect.SetScrollsPerRoom));
        }

        [Test]
        public void GoldTooltip_ShowsTotalChestChanceAndRoomGold()
        {
            var text = EquipmentPanel.Describe(Load("gold_shield"), EquipmentTier.Purple);
            StringAssert.Contains("İkinci sandık şansı +%10", text);
            StringAssert.Contains("Bölüm sonunda +3 altın", text);
            StringAssert.Contains("Takım bonusu: her bölüm sonunda 1 rastgele parşömen", text);
        }

        private Health Dummy(Vector2 position)
        {
            var go = new GameObject("Dummy", typeof(CircleCollider2D));
            created.Add(go);
            go.transform.position = position;
            return go.AddComponent<Health>();
        }

        private Trap TrapAt(Vector2 position)
        {
            var go = new GameObject("Trap", typeof(BoxCollider2D));
            created.Add(go);
            go.transform.position = position;
            return go.AddComponent<Trap>();
        }

        [Test]
        public void MeteoriteSword_BrokenTrapExplodes_FromBlueTier()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var center = new Vector2(500f, 503f);
            var near = Dummy(center + new Vector2(1.5f, 0f));
            var far = Dummy(center + new Vector2(3f, 0f));
            Physics2D.SyncTransforms();

            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Green);
            Assert.AreEqual(0, effects.TrapBlast(center), "Yeşilde patlama yok");

            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Blue);
            Assert.AreEqual(1, effects.TrapBlast(center));
            Assert.AreEqual(near.Max - 2, near.Current, "Mavi: 2 birimde 2 hasar");
            Assert.AreEqual(far.Max, far.Current, "Menzil dışı hasar almaz");
        }

        [Test]
        public void MeteoriteSword_Orange_ChainsToNearbyTraps()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var center = new Vector2(500f, 506f);
            var second = TrapAt(center + new Vector2(4f, 0f));
            var third = TrapAt(center + new Vector2(8f, 0f));
            Physics2D.SyncTransforms();

            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Purple);
            Assert.AreEqual(1, effects.TrapBlast(center), "Morda zincirleme yok");
            Assert.IsFalse(second.IsBroken);

            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Orange);
            Assert.AreEqual(3, effects.TrapBlast(center), "Patlayan tuzak menzilindeki tuzağı da patlatır");
            Assert.IsTrue(second.IsBroken);
            Assert.IsTrue(third.IsBroken);
        }

        [Test]
        public void MeteoriteSet_TrapBreakBoostsDamage_OnlyWithShield()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Purple);
            equipment.Equip(Load("wooden_shield"));
            effects.OnTrapBroken(new Vector2(500f, 520f));
            Assert.IsFalse(effects.IsBoosted(EquipmentEffects.TrapBoostKey));

            equipment.Equip(Load("meteorite_shield"));
            Assert.AreEqual(0.2f, equipment.SetEffect(EquipmentEffect.SetTrapBreakDamageBoost), 0.0001f);
            effects.OnTrapBroken(new Vector2(500f, 520f));
            Assert.IsTrue(effects.IsBoosted(EquipmentEffects.TrapBoostKey));
        }

        [Test]
        public void MeteoriteShield_PurpleAndOrange_PlaceWideWallAcrossTheAim()
        {
            var player = Player();
            player.GetComponent<PlayerCombat>().SetAim(Vector2.right);
            var equipment = player.GetComponent<PlayerEquipment>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            Physics2D.SyncTransforms();

            equipment.Equip(Load("meteorite_shield"), EquipmentTier.Blue);
            Assert.IsTrue(placer.UseSpecial(), "R dikiyor");
            Assert.AreEqual(ShieldWallPlacer.WallSize.x, placer.Wall.Width, 0.001f, "Mavi tek barikat");
            Assert.IsTrue(placer.UseSpecial(), "R geri alıyor");
            Assert.IsNull(placer.Wall);
            Assert.AreEqual("meteorite_shield", equipment.Shield.id);

            equipment.Equip(Load("meteorite_shield"), EquipmentTier.Orange);
            Assert.IsTrue(placer.TryPlace());
            var wall = placer.Wall;
            Assert.AreEqual(4f, wall.Width, 0.001f);
            Assert.IsTrue(wall.Vertical, "Sağa nişanda set dikey");
            Assert.Greater(wall.SegmentCount, 1);
            Assert.AreEqual(new Vector2(ShieldWallPlacer.WallSize.x, 4f), wall.GetComponent<BoxCollider2D>().size);
        }

        [Test]
        public void MeteoriteShield_WallSlowsNearbyEnemies_FromBlue()
        {
            var player = Player();
            player.GetComponent<PlayerCombat>().SetAim(Vector2.up);
            var equipment = player.GetComponent<PlayerEquipment>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            Physics2D.SyncTransforms();

            equipment.Equip(Load("meteorite_shield"), EquipmentTier.Green);
            Assert.IsTrue(placer.TryPlace());
            var near = Dummy((Vector2)placer.Wall.transform.position + new Vector2(0f, 0.9f));
            Physics2D.SyncTransforms();
            Assert.AreEqual(0, placer.Wall.SlowNearby(), "Yeşilde yavaşlatma yok");
            placer.UseSpecial();

            equipment.Equip(Load("meteorite_shield"), EquipmentTier.Blue);
            Assert.IsTrue(placer.TryPlace());
            Physics2D.SyncTransforms();
            Assert.AreEqual(1, placer.Wall.SlowNearby());
            Assert.AreEqual(0.6f, near.GetComponent<Chill>().SpeedFactor, 0.001f, "Mavi %40");
        }

        [Test]
        public void MeteoriteShield_Orange_ExplodesWithSwordBlast_AndReturnsToHand()
        {
            var player = Player();
            player.GetComponent<PlayerCombat>().SetAim(Vector2.up);
            var equipment = player.GetComponent<PlayerEquipment>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            var effects = player.GetComponent<EquipmentEffects>();
            Physics2D.SyncTransforms();

            equipment.Equip(Load("meteorite_sword"), EquipmentTier.Blue);
            equipment.Equip(Load("meteorite_shield"), EquipmentTier.Orange);
            Assert.IsTrue(placer.TryPlace());
            Assert.IsTrue(effects.IsBoosted(EquipmentEffects.WallBoostKey), "Takım: duvar dikince hasar artar");
            Assert.IsNull(equipment.Shield);
            Physics2D.SyncTransforms();

            var blasts = effects.TrapBlast((Vector2)placer.Wall.transform.position + Vector2.up);
            Assert.AreEqual(2, blasts, "Tuzak ve duvar patlar");
            Assert.IsNull(placer.Wall);
            Assert.AreEqual("meteorite_shield", equipment.Shield.id, "Kalkan ele döner");
            Assert.AreEqual(EquipmentTier.Orange, equipment.ShieldTier);
        }

        private Health StaggerDummy(Vector2 position)
        {
            var health = Dummy(position);
            health.gameObject.AddComponent<Rigidbody2D>().gravityScale = 0f;
            health.gameObject.AddComponent<Stagger>();
            return health;
        }

        [Test]
        public void FrostSword_SlowsWhatItHits_MoreFromBlue()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var target = Dummy(new Vector2(500f, 530f));

            equipment.Equip(Load("frost_sword"), EquipmentTier.Green);
            effects.OnSwordHit(target, 5);
            Assert.AreEqual(0.2f, target.GetComponent<Chill>().Slow, 0.001f);

            var other = Dummy(new Vector2(505f, 530f));
            equipment.Equip(Load("frost_sword"), EquipmentTier.Blue);
            effects.OnSwordHit(other, 5);
            Assert.AreEqual(0.35f, other.GetComponent<Chill>().Slow, 0.001f);
            Assert.IsFalse(effects.HasSpecial, "Z yeteneği mordan itibaren");
        }

        [Test]
        public void FrostSword_IceWave_SlowsCone_OrangeFreezesAlreadySlowed()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var origin = new Vector2(500f, 540f);
            var ahead = StaggerDummy(origin + new Vector2(1.5f, 0f));
            var behind = StaggerDummy(origin + new Vector2(-1.5f, 0f));
            Physics2D.SyncTransforms();

            equipment.Equip(Load("frost_sword"), EquipmentTier.Purple);
            Assert.IsTrue(effects.HasSpecial);
            Assert.AreEqual(1, effects.IceWave(origin, Vector2.right), "Yalnız önündeki");
            Assert.AreEqual(0.5f, ahead.GetComponent<Chill>().Slow, 0.001f);
            Assert.IsFalse(ahead.GetComponent<Chill>().IsFrozen, "Morda dondurmaz");
            Assert.IsNull(behind.GetComponent<Chill>());

            equipment.Equip(Load("frost_sword"), EquipmentTier.Orange);
            effects.IceWave(origin, Vector2.right);
            Assert.IsTrue(ahead.GetComponent<Chill>().IsFrozen, "Zaten yavaş olan donar");
            Assert.IsTrue(ahead.GetComponent<Stagger>().IsStunned);
        }

        [Test]
        public void IceWave_PlaysItsAnimationTowardTheAim_ThenEnds()
        {
            var player = Player();
            var effects = player.GetComponent<EquipmentEffects>();
            Assert.Greater(effects.IceWaveFrames.Length, 1, "Oyuncuda buz dalgası kareleri");
            var frame = effects.IceWaveFrames[0];
            Assert.AreEqual(EquipmentEffects.IceWaveRange, frame.rect.width / 2f / frame.pixelsPerUnit, 0.3f,
                "Dalga menzile kadar uzanır (çapa ortada)");

            foreach (var old in Object.FindObjectsByType<EffectFlipbook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(old.gameObject);
            player.GetComponent<PlayerEquipment>().Equip(Load("frost_sword"), EquipmentTier.Purple);
            effects.IceWave(new Vector2(500f, 540f), Vector2.up);
            var flipbook = Object.FindAnyObjectByType<EffectFlipbook>();
            Assert.IsNotNull(flipbook, "Kare efekti oynar");
            try
            {
                Assert.AreEqual(90f, flipbook.transform.eulerAngles.z, 0.01f, "Nişana dönük (yukarı)");
                Assert.AreSame(frame, flipbook.GetComponent<SpriteRenderer>().sprite);
                flipbook.Tick(effects.IceWaveFrames.Length / EquipmentEffects.IceWaveFps + 0.01f);
                Assert.IsTrue(flipbook.IsDone);
            }
            finally
            {
                Object.DestroyImmediate(flipbook.gameObject);
            }
        }

        [Test]
        public void FrostShield_ThreeBlockedHitsFreeze_ThawDamagesFromPurple()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var attacker = StaggerDummy(new Vector2(500f, 550f));
            var blocked = new DamageInfo(10, Vector2.left, 0f, attacker.gameObject);

            equipment.Equip(Load("frost_shield"), EquipmentTier.Purple);
            effects.OnBlocked(blocked);
            var chill = attacker.GetComponent<Chill>();
            Assert.AreEqual(1, chill.FrostStacks);
            Assert.AreEqual(0.2f, chill.Slow, 0.001f);
            effects.OnBlocked(blocked);
            Assert.AreEqual(0.4f, chill.Slow, 0.001f);
            effects.OnBlocked(blocked);
            Assert.IsTrue(chill.IsFrozen, "3. yük dondurur");
            Assert.AreEqual(0, chill.FrostStacks);

            chill.EndFreezeNow();
            chill.Tick();
            Assert.AreEqual(attacker.Max - 50, attacker.Current, "Mor: çözülürken 50 hasar");
        }

        [Test]
        public void FrostShield_TargetsWithoutStagger_ResistFreeze_SlowMoreInstead()
        {
            var boss = Dummy(new Vector2(500f, 560f));
            var chill = Chill.On(boss);
            chill.AddFrost(1f);
            chill.AddFrost(1f);
            Assert.IsTrue(chill.AddFrost(1f));
            Assert.IsFalse(chill.IsFrozen, "Boss donmaz");
            Assert.AreEqual(0.7f, chill.Slow, 0.001f, "Onun yerine %30 daha yavaşlar");
        }

        [Test]
        public void FrostSet_SlowedEnemiesHitLess()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            var attacker = Dummy(new Vector2(500f, 570f));
            var hit = new DamageInfo(40, Vector2.left, 0f, attacker.gameObject);

            equipment.Equip(Load("frost_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("frost_shield"), EquipmentTier.White);
            Assert.AreEqual(40, effects.Filter(hit).Amount, "Yavaş değilse azalmaz");
            Chill.Apply(attacker, 0.2f, 5f);
            Assert.AreEqual(36, effects.Filter(hit).Amount, "Turuncu: %10");
            equipment.Equip(Load("wooden_shield"));
            Assert.AreEqual(40, effects.Filter(hit).Amount, "Takım yoksa yok");
        }
    }
}
