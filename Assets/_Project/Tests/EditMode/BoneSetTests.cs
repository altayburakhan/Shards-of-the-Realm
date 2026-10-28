using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kemik takımı (Ekipman_Listesi.txt 13): iskelet yoldaşlar, ufak iskelet, saldırı hızı ve can bonusları.</summary>
    public class BoneSetTests : EquipmentEffectTestBase
    {
        [TearDown]
        public void RemoveCompanions()
        {
            foreach (var ally in EnemyController.Allies.ToArray())
                if (ally != null)
                    Object.DestroyImmediate(ally.gameObject);
            EnemyController.Allies.Clear();
            EquipmentEffects.RoomNumber = 1;
        }

        private static float Damage(GameObject player) => player.GetComponent<PlayerCombat>().AttackDamage;

        [Test]
        public void BoneSword_SummonsByTier_StatsFromPlayerDamage()
        {
            var player = Player(out var equipment, out var effects);
            Assert.IsNotNull(effects.SkeletonPrefab, "Oyuncuda yoldaş iskelet prefab'ı");
            Assert.IsNotNull(effects.ArcherPrefab, "Okçu iskelet prefab'ı");
            Assert.IsNotNull(effects.GiantPrefab, "Dev iskelet prefab'ı");
            Assert.IsTrue(effects.ArcherPrefab.GetComponent<EnemyController>().Definition.ranged, "Okçu iskelet ok atar");

            equipment.Equip(Load("bone_sword"), EquipmentTier.Green);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.SummonSkeletons, effects.Special);
            Assert.AreEqual(1, effects.SummonSkeletons(), "Yeşilde bir iskelet");
            var skeleton = effects.Companion(EquipmentEffects.CompanionKind.Skeleton);
            Assert.IsTrue(skeleton.IsAlly);
            var health = skeleton.GetComponent<Health>();
            Assert.AreEqual(Faction.Player, health.Faction, "Oyuncunun tarafında: düşmanlar vurur, oyuncu vurmaz");
            Assert.AreEqual(Mathf.RoundToInt(Damage(player) * 2f), health.Max, "Can = hasarın iki katı");
            Assert.AreEqual(Mathf.RoundToInt(Damage(player) * 0.5f), skeleton.AttackDamage, "Hasar = yarısı");
            Assert.AreEqual(0, effects.SummonSkeletons(), "Yaşarken yeniden çağrılmaz");

            equipment.Equip(Load("bone_sword"), EquipmentTier.Orange);
            Assert.AreEqual(2, effects.SummonSkeletons(), "Turuncuda okçu ve dev eklenir");
            var giant = effects.Companion(EquipmentEffects.CompanionKind.Giant);
            Assert.AreEqual(Mathf.RoundToInt(Damage(player) * 3f), giant.GetComponent<Health>().Max, "Dev: can 3x");
            Assert.AreEqual("GiantSkeleton", giant.Definition.id, "Dev iskelet kendi karakteri");
            Assert.IsTrue(effects.Companion(EquipmentEffects.CompanionKind.Archer).Definition.ranged);
        }

        [Test]
        public void Companions_TargetEnemies_EnemiesTargetTheNearestOfPlayerAndCompanions()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("bone_sword"), EquipmentTier.Green);
            effects.SummonSkeletons();
            var ally = effects.Companion(EquipmentEffects.CompanionKind.Skeleton);
            ally.transform.position = Origin + new Vector2(5f, 0f);

            var prefab = effects.SkeletonPrefab;
            var foe = Object.Instantiate(prefab, Origin + new Vector2(6f, 0f), Quaternion.identity).GetComponent<EnemyController>();
            try
            {
                typeof(EnemyController).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(foe, null);
                Physics2D.SyncTransforms();
                ally.ChooseTarget();
                Assert.AreEqual(foe.transform, ally.Target, "Yoldaş en yakın düşmanı hedefler");
                foe.ChooseTarget();
                Assert.AreEqual(ally.transform, foe.Target, "Düşman oyuncudan yakın olan yoldaşa yönelir");
            }
            finally
            {
                Object.DestroyImmediate(foe.gameObject);
            }
        }

        [Test]
        public void BoneShield_KilledEnemiesMayRiseAsSmallSkeletons()
        {
            Player(out var equipment, out var effects);
            EquipmentEffects.RoomNumber = 6;
            Assert.IsNull(effects.OnEnemyDied(Origin), "Kalkan yokken olmaz");
            equipment.Equip(Load("bone_shield"), EquipmentTier.White);
            effects.Roll = () => 0.5f;
            Assert.IsNull(effects.OnEnemyDied(Origin), "%5'in dışında");
            effects.Roll = () => 0.01f;
            var small = effects.OnEnemyDied(Origin + Vector2.right);
            Assert.IsNotNull(small);
            Assert.AreEqual(12, small.GetComponent<Health>().Max, "Can = bölüm x 2");
            Assert.AreEqual(6, small.AttackDamage, "Hasar = bölüm");
            for (var i = 0; i < 6; i++)
                effects.OnEnemyDied(Origin + Vector2.right);
            Assert.AreEqual(EquipmentEffects.MaxSmallSkeletons, effects.SmallSkeletonCount, "En fazla 4");
        }

        [Test]
        public void BoneSet_CompanionsAttackFaster_OrangeTougher()
        {
            var player = Player(out var equipment, out var effects);
            equipment.Equip(Load("bone_shield"), EquipmentTier.Green);
            Assert.AreEqual(1.15f, effects.CompanionSpeedMultiplier, 0.001f, "Kalkan: +%15");
            equipment.Equip(Load("bone_sword"), EquipmentTier.Green);
            Assert.AreEqual(1.30f, effects.CompanionSpeedMultiplier, 0.001f, "Takım: toplamda +%30");

            equipment.Equip(Load("bone_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("bone_shield"), EquipmentTier.Orange);
            Assert.AreEqual(2f, effects.CompanionSpeedMultiplier, 0.001f, "Turuncu takım: +%100");
            effects.SummonSkeletons();
            var skeleton = effects.Companion(EquipmentEffects.CompanionKind.Skeleton);
            Assert.AreEqual(Mathf.RoundToInt(Damage(player) * 2f * 2f), skeleton.GetComponent<Health>().Max, "Canı da +%100");
            Assert.AreEqual(2f, skeleton.AttackSpeed, 0.001f);
        }
    }
}
