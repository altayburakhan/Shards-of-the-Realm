using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Hiçlik takımı (Ekipman_Listesi.txt 9): yarık, Z ışınlanma, kalkanın çekişi, takımda geçici kalkan.</summary>
    public class VoidSetTests : EquipmentEffectTestBase
    {
        private static void Swing(EquipmentEffects effects, Health target)
        {
            typeof(EquipmentEffects).GetMethod("VoidOnAttack",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(effects, new object[] { 1 });
            effects.OnSwordHit(target, 5);
        }

        [Test]
        public void VoidSword_OpensARiftEveryFifthSwing_PullingNearby()
        {
            Player(out var equipment, out var effects);
            var target = Enemy(Origin + new Vector2(2f, 0f));
            var near = Enemy(Origin + new Vector2(2.8f, 0f));
            equipment.Equip(Load("void_sword"), EquipmentTier.Blue);

            for (var i = 0; i < 4; i++)
                Swing(effects, target);
            Assert.IsFalse(near.TryGetComponent(out Pull _), "4 savurmada yarık yok");
            effects.OnSwordHit(target, 5);
            Assert.IsFalse(near.TryGetComponent(out Pull _), "Aynı savurmadaki ikinci isabet sayılmaz");
            Swing(effects, target);
            var pull = near.GetComponent<Pull>();
            Assert.IsTrue(pull.IsPulled, "5. savurmada yarık açılır, 1 birimdekini çeker");
            var before = Vector2.Distance(near.transform.position, target.transform.position);
            pull.Step(0.2f);
            Assert.Less(Vector2.Distance(near.transform.position, target.transform.position), before, "Yarığa doğru kayar");
        }

        [Test]
        public void Rift_RadiusGrowsWithTier_OrangeHurtsWhenClosing()
        {
            Player(out var equipment, out var effects);
            var at = Origin + new Vector2(3f, 0f);
            var mid = Enemy(at + new Vector2(1.6f, 0f));

            equipment.Equip(Load("void_sword"), EquipmentTier.Blue);
            Assert.AreEqual(0, effects.OpenRift(at), "Mavide 1 birim");
            equipment.Equip(Load("void_sword"), EquipmentTier.Purple);
            Assert.AreEqual(1, effects.OpenRift(at), "Morda 2 birim");
            Assert.AreEqual(0, effects.CloseRiftsNow(), "Morda kapanırken vurmaz");

            equipment.Equip(Load("void_sword"), EquipmentTier.Orange);
            Assert.AreEqual(4f, equipment.Effect(EquipmentEffect.RiftEveryHits), "Turuncuda her 4. vuruş");
            effects.OpenRift(at);
            Assert.AreEqual(1, effects.CloseRiftsNow());
            Assert.AreEqual(85, mid.Current, "Kapanırken 15 hasar");
        }

        [Test]
        public void VoidSet_PulledEnemiesGiveShieldPoints_ThatAbsorbDamage()
        {
            var player = Player(out var equipment, out var effects);
            Enemy(Origin + new Vector2(4f, 0f));
            Enemy(Origin + new Vector2(4.5f, 1f));
            equipment.Equip(Load("void_sword"), EquipmentTier.Orange);
            effects.OpenRift(Origin + new Vector2(4f, 0.5f));
            Assert.AreEqual(0, effects.ShieldPoints, "Kalkan yokken takım bonusu yok");

            equipment.Equip(Load("void_shield"), EquipmentTier.Purple);
            effects.OpenRift(Origin + new Vector2(4f, 0.5f));
            Assert.AreEqual(10, effects.ShieldPoints, "İki düşman x 5 (iki parçanın büyüğü)");

            var hit = effects.Filter(new DamageInfo(14, Vector2.down));
            Assert.AreEqual(4, hit.Amount, "Önce kalkan puanı karşılar");
            Assert.AreEqual(0, effects.ShieldPoints);
            Assert.AreEqual("HP 80/100 +6", PlayerHud.FormatHealth(80, 100, 6));
        }

        [Test]
        public void VoidStep_TeleportsTowardTheCursor_StopsBeforeWalls()
        {
            var player = Player(out var equipment, out var effects);
            equipment.Equip(Load("void_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("void_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.VoidStep, effects.Special);

            var to = effects.VoidStep(Vector2.right);
            Assert.AreEqual(Origin.x + 5f, to.x, 0.01f, "5 birim");
            Assert.AreEqual(to.x, player.transform.position.x, 0.01f);

            var wall = new GameObject("Wall", typeof(BoxCollider2D));
            wall.transform.position = (Vector3)(to + new Vector2(3f, 0f));
            wall.GetComponent<BoxCollider2D>().size = new Vector2(1f, 4f);
            try
            {
                Physics2D.SyncTransforms();
                var stopped = effects.VoidStep(Vector2.right);
                Assert.Less(stopped.x, to.x + 2.6f, "Duvarın içine girmez");
                Assert.Greater(stopped.x, to.x + 2f, "Duvarın önüne kadar gider");
            }
            finally
            {
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void VoidShield_EveryThirdBlockPullsNearbyEnemies()
        {
            Player(out var equipment, out var effects);
            var near = Enemy(Origin + new Vector2(1.8f, 0f));
            var far = Enemy(Origin + new Vector2(3.5f, 0f));
            var boss = Enemy(Origin + new Vector2(0f, 1.5f));
            Object.DestroyImmediate(boss.GetComponent<Stagger>());
            equipment.Equip(Load("void_shield"), EquipmentTier.Green);

            effects.OnBlocked(HitFrom(near));
            effects.OnBlocked(HitFrom(near));
            Assert.IsFalse(near.TryGetComponent(out Pull _), "İki blokta çekmez");
            effects.OnBlocked(HitFrom(near));
            Assert.IsTrue(near.GetComponent<Pull>().IsPulled, "3. blokta 2 birimdekini çeker");
            Assert.IsFalse(far.TryGetComponent(out Pull _), "Yeşilde 2 birim");
            Assert.IsFalse(boss.TryGetComponent(out Pull _), "Sersemleyemeyen (boss) çekilmez");

            equipment.Equip(Load("void_shield"), EquipmentTier.Orange);
            Assert.AreEqual(2f, equipment.Effect(EquipmentEffect.BlockPullEvery), "Turuncuda her 2 blokta");
            Assert.AreEqual(4f, equipment.Effect(EquipmentEffect.BlockPullSeconds));
        }
    }
}
