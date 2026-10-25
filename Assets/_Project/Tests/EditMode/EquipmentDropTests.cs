using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EquipmentDropTests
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
        }

        private EquipmentPickup Pickup(EquipmentDefinition item)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                DungeonSceneBuilder.EquipmentPickupPrefabPath(SandboxSceneBuilder.DefaultRoot));
            var pickup = Track(Object.Instantiate(prefab)).GetComponent<EquipmentPickup>();
            pickup.SetItem(item);
            return pickup;
        }

        private GameObject Player() =>
            Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot))));

        [Test]
        public void TossArc_StartsRisesBouncesAndLands()
        {
            var from = new Vector3(1f, 1f, 0f);
            var to = new Vector3(2f, 1f, 0f);
            Assert.AreEqual(from, DropToss.Position(from, to, 0f, 0.8f));
            Assert.AreEqual(to, DropToss.Position(from, to, 1f, 0.8f));

            var peak = DropToss.Position(from, to, DropToss.MainArcShare * 0.5f, 0.8f);
            Assert.AreEqual(1.8f, peak.y, 0.001f, "Ana kavisin tepesi");
            Assert.AreEqual(1.5f, peak.x, 0.001f, "Yolun yarısında");

            var touchdown = DropToss.Position(from, to, DropToss.MainArcShare, 0.8f);
            Assert.AreEqual(to.x, touchdown.x, 0.001f);
            Assert.AreEqual(to.y, touchdown.y, 0.001f, "İlk inişte yerde");

            var bounce = DropToss.Position(from, to, (1f + DropToss.MainArcShare) * 0.5f, 0.8f);
            Assert.Greater(bounce.y, to.y, "Küçük sekme");
            Assert.Less(bounce.y - to.y, peak.y - from.y, "Sekme ana kavisten alçak");
        }

        [Test]
        public void Toss_IsNotLandedUntilItFinishes()
        {
            var toss = Track(new GameObject("Toss")).AddComponent<DropToss>();
            Assert.IsTrue(toss.Landed, "Başlamadıysa yerde");
            toss.Begin(Vector3.zero, Vector3.right, 0.5f);
            Assert.IsFalse(toss.Landed);
            toss.Step(0.3f);
            Assert.IsFalse(toss.Landed);
            Assert.Greater(toss.transform.position.y, 0f, "Havada");
            toss.Step(0.3f);
            Assert.IsTrue(toss.Landed);
            Assert.AreEqual(Vector3.right, toss.transform.position);
        }

        [Test]
        public void Landing_IsNearby_Deterministic_AndAvoidsWalls()
        {
            var origin = new Vector3(5f, 5f, 0f);
            var a = DropToss.Landing(origin, 42UL, 0.7f, null);
            Assert.AreEqual(a, DropToss.Landing(origin, 42UL, 0.7f, null), "Aynı seed aynı yer");
            Assert.AreEqual(0.7f, Vector3.Distance(origin, a), 0.001f);

            // Yalnızca sol yarı yürünebilir: iniş noktası hep oraya düşer.
            for (ulong seed = 0; seed < 20; seed++)
                Assert.Less(DropToss.Landing(origin, seed, 0.7f, p => p.x < origin.x - 0.1f).x, origin.x, $"seed {seed}");

            Assert.AreEqual(origin, DropToss.Landing(origin, 1UL, 0.7f, p => false), "Her yön duvarsa ölüm yerine düşer");
        }

        [Test]
        public void EquipmentRolls_AreDeterministic_RareForNormals_CommonForElites_AlwaysForBoss()
        {
            var pool = new[] { "iron", "gold", "meteorite" };
            int normal = 0, elite = 0;
            const int enemies = 4000;
            for (var i = 0; i < enemies; i++)
            {
                if (EquipmentDrops.Roll(pool, 9UL, i, false) != null) normal++;
                if (EquipmentDrops.Roll(pool, 9UL, i, true) != null) elite++;
            }
            Assert.AreEqual(EquipmentDrops.NormalDropChance, normal / (float)enemies, 0.015f);
            Assert.AreEqual(EquipmentDrops.EliteDropChance, elite / (float)enemies, 0.03f);

            for (var i = 0; i < 50; i++)
                Assert.AreEqual(EquipmentDrops.Roll(pool, 9UL, i, true), EquipmentDrops.Roll(pool, 9UL, i, true));
            Assert.IsNull(EquipmentDrops.Roll(new string[0], 9UL, 3, true), "Havuz boşsa düşmez");

            for (ulong seed = 0; seed < 20; seed++)
                Assert.IsNotNull(EquipmentDrops.RollBoss(pool, seed), "Boss hep düşürür");
        }

        [Test]
        public void Nearest_PicksClosestUsableItem()
        {
            var near = Pickup(Load("iron_sword"));
            near.transform.position = new Vector3(0.3f, 0f, 0f);
            var far = Pickup(Load("gold_sword"));
            far.transform.position = new Vector3(0.6f, 0f, 0f);
            var candidates = new List<IInteractable> { far, near };
            Assert.AreSame(near, PlayerInteractor.Nearest(candidates, Vector2.zero));

            near.Toss().Begin(near.transform.position, near.transform.position);
            Assert.AreSame(far, PlayerInteractor.Nearest(candidates, Vector2.zero), "Havadaki eşya odaklanmaz");
            Assert.IsNull(PlayerInteractor.Nearest(new List<IInteractable>(), Vector2.zero));
        }

        [Test]
        public void Interactor_FocusesItemInRange_AndShowsPrompt()
        {
            var player = Player();
            var interactor = player.GetComponent<PlayerInteractor>();
            var pickup = Pickup(Load("iron_shield"));
            pickup.transform.position = player.transform.position + new Vector3(0.4f, 0f, 0f);
            Physics2D.SyncTransforms();

            interactor.Refresh();
            Assert.AreSame(pickup, interactor.Focused);
            Assert.IsTrue(pickup.IsFocused);
            var prompt = pickup.GetComponentInChildren<TMPro.TextMeshPro>(true);
            Assert.IsTrue(prompt.gameObject.activeSelf, "Yaklaşınca ipucu görünür");
            Assert.AreEqual("[E] Al: " + ShardsOfTheRealm.Gameplay.Equipment.EquipmentTiers.Colored("Demir Kalkan", ShardsOfTheRealm.Gameplay.Equipment.EquipmentTier.White), prompt.text);

            pickup.transform.position = player.transform.position + new Vector3(3f, 0f, 0f);
            Physics2D.SyncTransforms();
            interactor.Refresh();
            Assert.IsNull(interactor.Focused);
            Assert.IsFalse(prompt.gameObject.activeSelf, "Uzaklaşınca ipucu kaybolur");
        }

        [Test]
        public void Interact_EquipsItem_AndLeavesOldOneOnTheGround()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            equipment.Equip(Load("wooden_sword"));

            var pickup = Pickup(Load("meteorite_sword"));
            pickup.Interact(player);
            Assert.AreSame(Load("meteorite_sword"), equipment.Weapon, "Yeni kılıç elde");
            Assert.AreSame(Load("wooden_sword"), pickup.Item, "Eski kılıç yerde kalır");
            Assert.AreEqual("wooden_sword", pickup.GetComponentInChildren<SpriteRenderer>().sprite.name);
            Assert.IsFalse(pickup.CanInteract, "Bırakılan kılıç zıplarken hemen geri alınmaz");
            Assert.IsTrue(pickup.gameObject.activeSelf);

            // Yuvası boşsa yerdeki eşya alınır ve kaybolur.
            var shield = Pickup(Load("gold_shield"));
            shield.Interact(player);
            Assert.AreSame(Load("gold_shield"), equipment.Shield);
            Assert.IsFalse(shield.gameObject.activeSelf);
        }

        [Test]
        public void Interact_SameItemInHand_StillLeavesTheHeldOneOnTheGround()
        {
            // Meteorit Kılıç eldeyken yerdeki Meteorit Kılıç alınınca biri kaybolmamalı.
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            equipment.Equip(Load("meteorite_sword"));

            var pickup = Pickup(Load("meteorite_sword"));
            pickup.Interact(player);
            Assert.AreSame(Load("meteorite_sword"), equipment.Weapon);
            Assert.IsTrue(pickup.gameObject.activeSelf, "Eldeki kılıç yere bırakılır");
            Assert.AreSame(Load("meteorite_sword"), pickup.Item);
        }

        [Test]
        public void Interact_DoesNothingWhileItemIsFalling()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var pickup = Pickup(Load("gold_sword"));
            pickup.Toss().Begin(Vector3.zero, Vector3.right);
            pickup.Interact(player);
            Assert.IsNull(equipment.Weapon, "Havadayken alınmaz");
            pickup.Toss().Step(1f);
            pickup.Interact(player);
            Assert.AreSame(Load("gold_sword"), equipment.Weapon);
        }

        [Test]
        public void Scroll_CannotBeCollectedWhileFalling()
        {
            var go = Track(new GameObject("Scroll", typeof(CircleCollider2D)));
            var scroll = go.AddComponent<ScrollPickup>();
            var toss = go.AddComponent<DropToss>();
            toss.Begin(Vector3.zero, Vector3.right);
            Assert.IsFalse(scroll.Collect(), "Havadayken alınmaz");
            toss.Step(1f);
            Assert.IsTrue(scroll.Collect());
        }
    }
}
