using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MimicChestTests
    {
        [Test]
        public void OpenRevealsMimic_KillingItOpensTheChestWhereItDied()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.MimicChestPrefabPath(SandboxSceneBuilder.DefaultRoot));
            Assert.IsNotNull(prefab, "Mimik sandık prefab'ı kurulu");
            var chestGo = Object.Instantiate(prefab);
            GameObject mimicGo = null;
            try
            {
                var chest = chestGo.GetComponent<Chest>();
                var mimic = chestGo.GetComponent<MimicChest>();
                var opened = 0;
                chest.Opened += _ => opened++;

                Assert.IsFalse(chest.Open(), "İlk istekte açılmaz");
                Assert.IsTrue(mimic.IsRevealed);
                Assert.IsNotNull(mimic.Mimic, "Mimik canlandı");
                Assert.IsNotNull(mimic.Mimic.GetComponent<MimicJaw>());
                Assert.IsFalse(chestGo.GetComponent<Collider2D>().enabled, "Sandık gizlendi");
                mimicGo = mimic.Mimic.gameObject;

                mimicGo.transform.position = new Vector3(3f, 2f, 0f);
                var health = mimicGo.GetComponent<Health>();
                health.Configure(10, Faction.Enemy, 0f);
                health.TakeDamage(new DamageInfo(100, Vector2.right));
                Assert.IsTrue(chest.IsOpened, "Mimik ölünce sandık açılır");
                Assert.AreEqual(1, opened);
                Assert.AreEqual(new Vector3(3f, 2f, 0f), chestGo.transform.position, "Öldüğü yerde");
                Assert.IsTrue(chestGo.GetComponent<Collider2D>().enabled);
            }
            finally
            {
                if (mimicGo != null)
                    Object.DestroyImmediate(mimicGo);
                Object.DestroyImmediate(chestGo);
            }
        }

        [Test]
        public void RollMimic_FromRoomFour_TwentyPercent_MoreWhenGuarded()
        {
            int Count(int room, bool guarded)
            {
                var count = 0;
                for (var i = 0; i < 4000; i++)
                    if (LootRoller.RollMimic(21UL, i, room, guarded))
                        count++;
                return count;
            }
            Assert.AreEqual(0, Count(LootRoller.MimicFromRoom - 1, true), "4. bölümden önce mimik yok");
            Assert.AreEqual(LootRoller.MimicChance, Count(LootRoller.MimicFromRoom, false) / 4000f, 0.03f);
            Assert.AreEqual(LootRoller.GuardedMimicChance, Count(LootRoller.MimicFromRoom, true) / 4000f, 0.03f);
        }
    }
}
