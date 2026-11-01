using System.IO;
using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    public class EncounterScreenTests
    {
        private string savePath;
        private GameObject canvas;
        private EncounterScreen screen;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "encounter_test_progress.json");
            File.Delete(savePath);
            ProgressStore.PathOverride = savePath;
            canvas = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            screen = HudBuilder.BuildEncounterScreen(canvas, HudBuilder.PixelFont());
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.DestroyImmediate(canvas);
            ProgressStore.PathOverride = null;
            File.Delete(savePath);
        }

        private static EncounterScreen.Encounter Page(string id) =>
            new EncounterScreen.Encounter(id, id, "Yeni düşman", "Metin", "İpucu", null, Color.white);

        private void Tick() => typeof(EncounterScreen)
            .GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(screen, null);

        [Test]
        public void Page_NeedsText_AndShowsTipInGreen()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                // tr.txt'de karşılığı olmayan kimlik: metinler asset alanlarından gelir.
                definition.id = "TestEnemy";
                definition.displayName = "Goblin Yağmacı";
                Assert.IsFalse(EncounterScreen.TryCreate(definition, out _), "Metni yoksa tanıtılmaz (küçük balçık)");
                definition.encounterText = "Hızlıdır.";
                definition.encounterTip = "Blokla.";
                Assert.IsTrue(EncounterScreen.TryCreate(definition, out var page));
                Assert.AreEqual("TestEnemy", page.Id);
                Assert.AreEqual("Goblin Yağmacı", page.Title);
                StringAssert.Contains("Hızlıdır.", EncounterScreen.BodyText(page));
                StringAssert.Contains($"<color={EncounterScreen.TipColor}>İpucu: Blokla.", EncounterScreen.BodyText(page));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void Showing_PausesGame_AndRemembersForever()
        {
            Assert.IsTrue(screen.Offer(Page("Goblin")));
            Assert.IsFalse(screen.Offer(Page("Goblin")), "Zaten sırada");
            screen.ShowNext();
            Assert.IsTrue(screen.IsShown);
            Assert.AreEqual(0f, Time.timeScale, "Oyun durur");
            Assert.AreEqual("Goblin", screen.ShownTitle);
            Assert.IsEmpty(screen.GetComponentsInChildren<Shadow>(true), "Yazılar gölgesiz");
            Assert.IsTrue(ProgressStore.Load().HasSeen("Goblin"), "Kalıcı kayda yazıldı");

            screen.Close();
            Assert.IsFalse(screen.IsShown);
            Assert.AreEqual(0f, Time.timeScale, "Kapatan tuş oyuna sızmasın: bir kare daha durur");
            Tick();
            Assert.AreEqual(1f, Time.timeScale, "Sonra oyun sürer");

            Assert.IsFalse(screen.Offer(Page("Goblin")), "Görülen bir daha çıkmaz");
            var fresh = HudBuilder.BuildEncounterScreen(canvas, HudBuilder.PixelFont());
            Assert.IsTrue(fresh.HasSeen("Goblin"), "Oyun yeniden açılsa da hatırlanır");
        }

        [Test]
        public void SeveralNewEnemies_ShowOneAfterAnother_ThenReset()
        {
            screen.Offer(Page("Goblin"));
            screen.Offer(Page("Skeleton"));
            screen.ShowNext();
            Assert.AreEqual("Goblin", screen.ShownTitle);
            screen.Close();
            Assert.IsTrue(screen.IsShown, "Sıradaki hemen açılır");
            Assert.AreEqual("Skeleton", screen.ShownTitle);
            Assert.AreEqual(0f, Time.timeScale);
            screen.Close();
            Tick();
            Assert.AreEqual(1f, Time.timeScale);

            screen.ResetSeen();
            Assert.IsFalse(screen.HasSeen("Goblin"));
            Assert.IsTrue(screen.Offer(Page("Goblin")), "Sıfırlayınca yeniden çıkar");
        }

        [Test]
        public void WaterElitePage_ReadsTheBalanceNumbers()
        {
            using (new DefaultBalance())
            {
                var text = EncounterScreen.EliteText(EliteElement.Water, EnemyBalance.Current);
                StringAssert.Contains("0.5 sn'de bir azami canının %4 kadarını yeniler", text);
                StringAssert.Contains("2 kat canlı", text);
                StringAssert.Contains("%30 az hasar", EncounterScreen.EliteText(EliteElement.Earth, EnemyBalance.Current));
                StringAssert.Contains("%45 hızlı", EncounterScreen.EliteText(EliteElement.Air, EnemyBalance.Current));
            }
        }

        [Test]
        public void EveryEnemyBossAndElite_HasAnIntro()
        {
            EncounterTexts.FillMissing();
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyCatalogEditor.EnemyFolder }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition.id == SandboxSceneBuilder.SlimeSmallId)
                    Assert.IsFalse(EncounterScreen.TryCreate(definition, out _), "Küçük balçık büyüğün sayfasında anlatılır");
                else
                    Assert.IsTrue(EncounterScreen.TryCreate(definition, out _), definition.id);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:BossDefinition", new[] { DungeonSceneBuilder.BossDefinitionFolder }))
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(EncounterScreen.TryCreate(boss, null, out var page), boss.name);
                StringAssert.StartsWith(EncounterScreen.BossPrefix, page.Id);
            }
            foreach (var element in new[] { EliteElement.Fire, EliteElement.Water, EliteElement.Air, EliteElement.Earth })
            {
                Assert.IsTrue(EncounterScreen.TryCreateElite(element, null, out var elite), element.ToString());
                Assert.AreEqual(EncounterScreen.ElitePrefix + element, elite.Id, "Her elementin kendi sayfası");
            }
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.EncounterWindowPath), "PixelLab çizimi");
        }
    }
}
