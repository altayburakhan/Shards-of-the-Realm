using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EquipmentTests
    {
        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        private static float Bonus(EquipmentDefinition item, PlayerStat stat)
        {
            var total = 0f;
            foreach (var m in item.modifiers)
            {
                if (m.stat == stat && m.operation == StatOperation.Add)
                    total += m.value;
            }
            return total;
        }

        [Test]
        public void StatGroup_ReplacesPreviousItem_KeepsUpgrades()
        {
            var stats = new PlayerStats();
            stats.SetBase(PlayerStat.AttackDamage, 10f);
            stats.AddModifiers(new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 1.2f) });

            stats.SetGroup("equipment:Weapon", new[] { StatModifier.Add(PlayerStat.AttackDamage, 4f) });
            Assert.AreEqual((10f + 4f) * 1.2f, stats.Get(PlayerStat.AttackDamage), 0.001f);

            stats.SetGroup("equipment:Weapon", new[] { StatModifier.Add(PlayerStat.AttackDamage, 14f) });
            Assert.AreEqual((10f + 14f) * 1.2f, stats.Get(PlayerStat.AttackDamage), 0.001f, "Eski silahın etkisi kalkar");

            stats.SetGroup("equipment:Weapon", null);
            Assert.AreEqual(10f * 1.2f, stats.Get(PlayerStat.AttackDamage), 0.001f, "Yükseltme yerinde kalır");
        }

        [Test]
        public void Definitions_AllPresentValid_ShieldTiersGetStronger()
        {
            var ids = new[] { "wooden_sword", "wooden_shield", "iron_sword", "iron_shield", "gold_sword", "gold_shield", "meteorite_sword", "meteorite_shield" };
            foreach (var id in ids)
            {
                var item = Load(id);
                Assert.IsNotNull(item, id);
                Assert.IsTrue(item.IsValid, $"{id}: görseller eksik");
                Assert.AreEqual(id.EndsWith("sword") ? EquipmentSlot.Weapon : EquipmentSlot.Shield, item.slot, id);
            }
            // Kılıçlar kademeli değil: her birinin kendi özelliği var (EquipmentTraitsTests). Kalkan bloğu kademeli.
            var shields = new[] { "wooden_shield", "iron_shield", "gold_shield", "meteorite_shield" };
            for (var i = 1; i < 4; i++)
                Assert.Greater(Bonus(Load(shields[i]), PlayerStat.BlockReduction), Bonus(Load(shields[i - 1]), PlayerStat.BlockReduction), shields[i]);
        }

        [Test]
        public void GripPixel_IsInsideTheHilt()
        {
            foreach (var id in new[] { "wooden_sword", "iron_sword", "gold_sword", "meteorite_sword" })
            {
                var item = Load(id);
                var tex = item.weaponSprite.rect;
                Assert.That(item.gripPixel.x, Is.InRange(0f, tex.width - 1), id);
                Assert.Greater(item.gripPixel.y, tex.height * 0.6f, $"{id}: kabza kılıcın alt kısmında");
            }
        }

        [Test]
        public void Equip_ChangesWhatThePlayerHolds()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var equipment = go.GetComponent<PlayerEquipment>();
                Assert.IsNotNull(equipment, "Oyuncuda ekipman bileşeni olmalı");
                var rig = go.GetComponent<EquipmentRig>();
                var body = go.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SandboxSceneBuilder.BodyFrame("idle", Facing8.South, 0));
                rig.Apply();
                Assert.AreEqual("wooden_sword", rig.Weapon.sprite.name, "Tahta kılıçla başlar");

                equipment.Equip(Load("gold_sword"));
                Assert.AreEqual("gold_sword", rig.Weapon.sprite.name);
                Assert.AreSame(Load("gold_sword"), equipment.Weapon);

                equipment.Equip(Load("iron_shield"));
                var sockets = AssetDatabase.LoadAssetAtPath<CharacterSockets>(CharacterSocketsBuilder.AssetPath);
                Assert.IsTrue(sockets.TryGet(body.sprite, out var frame));
                Assert.AreEqual(RigExpectation.ShieldSprite(go, "iron_shield", frame), rig.Shield.sprite.name,
                    "Önden bakışta demir kalkanın (ince ayardaki) yüzü");
                Assert.AreSame(Load("iron_shield"), equipment.Shield);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
