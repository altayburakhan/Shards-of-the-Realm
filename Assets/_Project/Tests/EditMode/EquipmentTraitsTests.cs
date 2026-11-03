using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Silah_Bilgileri.txt'teki parça özellikleri.</summary>
    public class EquipmentTraitsTests
    {
        private readonly List<Object> created = new List<Object>();

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
            foreach (var wall in Object.FindObjectsByType<ShieldWall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(wall.gameObject);
            foreach (var pickup in Object.FindObjectsByType<EquipmentPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(pickup.gameObject);
        }

        private GameObject Player()
        {
            var player = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot))));
            // sahnedeki başka nesnelerden uzakta (duvarın yeri boş olsun)
            player.transform.position = new Vector3(500f, 500f, 0f);
            player.GetComponent<PlayerCombat>().SetAim(Vector2.right);
            return player;
        }

        private static float Modifier(EquipmentDefinition item, PlayerStat stat)
        {
            var total = 0f;
            foreach (var modifier in item.modifiers)
                if (modifier.stat == stat)
                    total += modifier.value;
            return total;
        }

        [Test]
        public void Swords_IronHasRangeAndDamage_GoldAndMeteoriteHaveTraitsInstead()
        {
            var iron = Load("iron_sword");
            Assert.AreEqual(3f, Modifier(iron, PlayerStat.AttackDamage), "Demir Kılıç +3 hasar");
            Assert.AreEqual(0.2f, Modifier(iron, PlayerStat.AttackRange), 0.0001f, "Demir Kılıç menzili +0.2");
            Assert.AreEqual(0f, Modifier(Load("gold_sword"), PlayerStat.AttackDamage));
            Assert.AreEqual(0f, Modifier(Load("meteorite_sword"), PlayerStat.AttackDamage));
            Assert.AreEqual(EquipmentAbility.BreakTraps, Load("meteorite_sword").ability);
            Assert.AreEqual(EquipmentAbility.None, Load("iron_shield").ability, "Kalkan Darbesi her kalkanla (Gerilim)");
            Assert.AreEqual(EquipmentAbility.PlaceableWall, Load("meteorite_shield").ability);
        }

        [Test]
        public void GoldPieces_RaiseChestChance_FivePercentEach()
        {
            Assert.AreEqual(0.05f, Load("gold_sword").chestChanceBonus, 0.0001f);
            Assert.AreEqual(0.05f, Load("gold_shield").chestChanceBonus, 0.0001f);

            var equipment = Player().GetComponent<PlayerEquipment>();
            equipment.Equip(Load("gold_sword"));
            equipment.Equip(Load("wooden_shield"));
            Assert.AreEqual(0.05f, equipment.ChestChanceBonus, 0.0001f);
            equipment.Equip(Load("gold_shield"));
            Assert.AreEqual(0.10f, equipment.ChestChanceBonus, 0.0001f, "İkisi birlikte +%10");

            var settings = new GenerationSettings { chestChance = 0.35f };
            Assert.AreEqual(0.45f, DungeonRun.WithEquipment(settings, equipment).chestChance, 0.0001f);
            settings.chestChance = 0.97f;
            Assert.AreEqual(1f, DungeonRun.WithEquipment(settings, equipment).chestChance, "En fazla %100");
        }

        [Test]
        public void MeteoriteSword_BreaksTrapsItsBladeTouches()
        {
            var trap = Track(new GameObject("Trap", typeof(BoxCollider2D))).AddComponent<Trap>();
            trap.transform.position = new Vector3(0.6f, 0f, 0f);
            Physics2D.SyncTransforms();

            var found = new List<IBreakable>();
            Assert.AreEqual(1, MeleeHitScanner.FindBreakablesInBox(new Vector2(0.6f, 0f), new Vector2(0.8f, 0.2f), 0f, found));
            Assert.AreEqual(0, MeleeHitScanner.FindBreakablesInBox(new Vector2(3f, 0f), new Vector2(0.8f, 0.2f), 0f, found),
                "Namluya değmeyen tuzak kırılmaz");

            var player = Player();
            var combat = player.GetComponent<PlayerCombat>();
            var equipment = player.GetComponent<PlayerEquipment>();
            equipment.Equip(Load("iron_sword"));
            Assert.IsFalse(combat.BreaksTraps, "Başka kılıç tuzak kırmaz");
            equipment.Equip(Load("meteorite_sword"));
            Assert.IsTrue(combat.BreaksTraps);

            trap.Break();
            Assert.IsTrue(trap.IsBroken);
            Assert.IsFalse(trap.gameObject.activeSelf, "Kırılan tuzak kalkar");
            Assert.IsFalse(trap.TryHit(player.GetComponent<Collider2D>()), "Kırık tuzak vurmaz");
        }

        [Test]
        public void MeteoriteShield_PlacedAsWall_InFrontOfThePlayer_AndTakenBack()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var combat = player.GetComponent<PlayerCombat>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            Physics2D.SyncTransforms();

            equipment.Equip(Load("iron_shield"));
            Assert.IsFalse(placer.TryPlace(), "Başka kalkan dikilmez");

            equipment.Equip(Load("meteorite_shield"));
            Assert.IsTrue(placer.TryPlace());
            var wall = placer.Wall;
            Assert.IsNotNull(wall);
            Assert.AreEqual((Vector2)player.transform.position + Vector2.right * placer.Distance, (Vector2)wall.transform.position,
                "Nişan yönünde, önüne");
            Assert.IsFalse(wall.GetComponent<Collider2D>().isTrigger, "Düşmanı durdurur");
            Assert.AreEqual(Faction.Player, wall.Health.Faction, "Düşman vuruşları duvara da işler");
            Assert.AreEqual(DungeonSceneBuilder.ShieldWallHealth, wall.Health.Max);
            Assert.IsNull(equipment.Shield, "Kalkan elden çıkar");
            Assert.IsFalse(combat.CanBlock, "Kalkansız blok yok");
            Assert.IsFalse(placer.TryPlace(), "Aynı anda tek duvar");
            Assert.AreEqual("[E] Al: " + ShardsOfTheRealm.Gameplay.Equipment.EquipmentTiers.Colored("Meteorit Kalkan", ShardsOfTheRealm.Gameplay.Equipment.EquipmentTier.White), wall.PromptText);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.MeteoriteWallSpritePath), wall.Icon.sprite,
                "Göktaşı barikatı görünür, yerdeki kalkan simgesi değil");

            wall.Interact(player);
            Assert.AreSame(Load("meteorite_shield"), equipment.Shield, "Geri alınır");
            Assert.IsTrue(combat.CanBlock);
            Assert.IsNull(placer.Wall);
        }

        [Test]
        public void ShieldWall_TakingItBackWithAnotherShield_LeavesThatShieldOnTheGround()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            Physics2D.SyncTransforms();
            equipment.Equip(Load("meteorite_shield"));
            Assert.IsTrue(placer.TryPlace());
            var wall = placer.Wall;
            var spot = wall.transform.position;

            equipment.Equip(Load("gold_shield"));
            wall.Interact(player);
            Assert.AreSame(Load("meteorite_shield"), equipment.Shield);
            var dropped = Object.FindObjectsByType<EquipmentPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(1, dropped.Length);
            Assert.AreSame(Load("gold_shield"), dropped[0].Item, "Eldeki kalkan duvarın yerine bırakılır");
            Assert.AreEqual(spot, dropped[0].transform.position);
        }

        [Test]
        public void ShieldWall_EnemiesWearItDown_BrokenWallDropsTheShield_RoomChangeReturnsIt()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var placer = player.GetComponent<ShieldWallPlacer>();
            Physics2D.SyncTransforms();
            equipment.Equip(Load("meteorite_shield"));
            Assert.IsTrue(placer.TryPlace());
            var wall = placer.Wall;

            var enemy = Track(new GameObject("Enemy")).AddComponent<Health>();
            enemy.Configure(10, Faction.Enemy, 0f);
            Assert.IsTrue(wall.TryContact(enemy, 0f), "Dayanan düşman hasar verir");
            Assert.IsFalse(wall.TryContact(enemy, 0.1f), "Aralıkla");
            Assert.IsTrue(wall.TryContact(enemy, 1f));
            Assert.AreEqual(wall.Health.Max - 2 * wall.ContactDamage, wall.Health.Current);
            Assert.IsFalse(wall.TryContact(player.GetComponent<Health>(), 5f), "Oyuncu duvarı aşındırmaz");

            placer.OnWallBroken(wall);
            Assert.IsNull(placer.Wall);
            var dropped = Object.FindObjectsByType<EquipmentPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(1, dropped.Length);
            Assert.AreSame(Load("meteorite_shield"), dropped[0].Item, "Yıkılınca kalkan yere düşer");

            // bölüm değişirken yerdeki duvar sökülür, kalkan ele döner
            dropped[0].Interact(player);
            Assert.IsTrue(player.GetComponent<EquipmentBag>().EquipFrom(0), "Yerden alınan kalkan çantadan takılır");
            Assert.IsTrue(placer.TryPlace());
            placer.Recall();
            Assert.IsNull(placer.Wall);
            Assert.AreSame(Load("meteorite_shield"), equipment.Shield);
        }
    }
}
