using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Büyü Kalkanı: blok tutulurken mor balon açılır, bırakınca söner; başka kalkanda çıkmaz.</summary>
    public class ArcaneBubbleTests
    {
        private GameObject player;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab);
            foreach (var type in new[] { typeof(PlayerEquipment), typeof(PlayerCombat), typeof(ArcaneBubble) })
                type.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.Invoke(player.GetComponent(type), null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        private static EquipmentDefinition Item(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");

        [Test]
        public void ArcaneShield_ShowsBubbleWhileBlocking()
        {
            var bubble = player.GetComponent<ArcaneBubble>();
            Assert.IsNotNull(bubble, "Oyuncu prefab'ında kurulu");
            player.GetComponent<PlayerEquipment>().Equip(Item("arcane_shield"));
            var combat = player.GetComponent<PlayerCombat>();
            combat.SetBlocking(true);
            bubble.Tick(1f);
            Assert.IsTrue(bubble.IsShown);
            Assert.AreEqual(1f, bubble.Openness, 0.001f);
            combat.SetBlocking(false);
            bubble.Tick(1f);
            Assert.IsFalse(bubble.IsShown, "Bırakınca söner");
        }

        [Test]
        public void OtherShield_NoBubble()
        {
            var bubble = player.GetComponent<ArcaneBubble>();
            player.GetComponent<PlayerEquipment>().Equip(Item("iron_shield"));
            player.GetComponent<PlayerCombat>().SetBlocking(true);
            bubble.Tick(1f);
            Assert.IsFalse(bubble.IsShown);
        }
    }
}
