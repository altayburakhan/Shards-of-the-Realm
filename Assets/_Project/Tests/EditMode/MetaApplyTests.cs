using System.IO;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kamp gelişimlerinin kayıttan oyuncuya gerçekten indiğini uçtan uca doğrular (geçici kayıt dosyasıyla).</summary>
    public class MetaApplyTests
    {
        private string path;
        private GameObject player;
        private GameObject meta;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), $"shards_meta_apply_{System.Guid.NewGuid():N}.json");
            ProgressStore.PathOverride = path;
        }

        [TearDown]
        public void TearDown()
        {
            if (player != null)
                Object.DestroyImmediate(player);
            if (meta != null)
                Object.DestroyImmediate(meta);
            ProgressStore.Reset();
            ProgressStore.PathOverride = null;
            MetaPerks.SecretSenseActive = false;
        }

        /// <summary>Oyuncu prefabı; editörde Awake çalışmadığı için bileşenlerinki elle çağrılır.</summary>
        private GameObject Player()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab);
            foreach (var behaviour in player.GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.NonPublic |
                                                       System.Reflection.BindingFlags.Public)?.Invoke(behaviour, null);
            return player;
        }

        private void Apply(params (string id, int level)[] levels)
        {
            var data = new ProgressData();
            foreach (var (id, level) in levels)
                data.SetLevel(id, level);
            ProgressStore.Save(data);
            var catalog = AssetDatabase.LoadAssetAtPath<MetaUpgradeCatalog>(MetaUpgradeBuilder.CatalogPath(SandboxSceneBuilder.DefaultRoot));
            meta = new GameObject("Meta");
            var progression = meta.AddComponent<MetaProgression>();
            progression.Bind(null, player.GetComponent<PlayerUpgrades>(), null, catalog);
            progression.Apply();
        }

        [Test]
        public void RollUpgrades_ShortenTheDodgeCooldown()
        {
            var dodge = Player().GetComponent<PlayerDodge>();
            var baseCooldown = dodge.CooldownSeconds;
            var catalog = AssetDatabase.LoadAssetAtPath<MetaUpgradeCatalog>(MetaUpgradeBuilder.CatalogPath(SandboxSceneBuilder.DefaultRoot));
            var roll = catalog.Find(MetaUpgradeBuilder.Roll);
            var nimble = catalog.Find(MetaUpgradeBuilder.NimbleBody);

            Apply((roll.id, roll.MaxLevel), (nimble.id, nimble.MaxLevel));

            var expected = Mathf.Max(PlayerDodge.MinCooldown, baseCooldown + roll.ValueAt(roll.MaxLevel) + nimble.ValueAt(nimble.MaxLevel));
            Assert.Less(roll.valuePerLevel, 0f, "Takla Ustası beklemeyi azaltır");
            Assert.AreEqual(expected, dodge.CooldownSeconds, 0.001f, "Takla Ustası ve Çevik Beden yuvarlanma beklemesini kısaltır");
            Assert.Less(dodge.CooldownSeconds, baseCooldown);
        }

        [Test]
        public void ShadowStep_OpensACritWindow_WithoutCancellingAnotherForcedCrit()
        {
            var go = Player();
            var combat = go.GetComponent<PlayerCombat>();
            var perks = go.AddComponent<MetaPerks>();
            typeof(MetaPerks).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(perks, null);
            perks.DodgeCritSeconds = 1f;
            var onDodged = typeof(MetaPerks).GetMethod("OnDodged", System.Reflection.BindingFlags.Instance |
                                                                   System.Reflection.BindingFlags.NonPublic);

            // Takla 0.2 sn sürer: bitince 1 sn'lik kritik penceresi açılır.
            onDodged.Invoke(perks, new object[] { Vector2.right, 0.2f });
            var start = Time.time;
            perks.Tick(start + 0.25f);
            Assert.AreEqual(start + 1.25f, combat.CritWindowEnd, 0.01f, "Takla bitince pencere açılır");

            // Pencere açıkken Savaş Ritmi kesin kritiği kurar; pencerenin dolması onu silmemeli.
            combat.ForceNextCrit = true;
            perks.Tick(start + 3f);
            Assert.IsTrue(combat.ForceNextCrit, "Gölge Adım'ın süresi dolunca başka kaynağın kritiği kalır");
        }
    }
}
