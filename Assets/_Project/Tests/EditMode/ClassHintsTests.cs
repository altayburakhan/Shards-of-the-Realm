using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Savaşçının blok, Gerilim ve Kalkan Darbesi ipuçları: sırayla, birer kez, öğretileni yapınca söner.</summary>
    public class ClassHintsTests
    {
        private GameObject player;
        private GameObject canvas;
        private ClassHints hints;
        private int[] savedPrefs;

        private static readonly ClassHints.Hint[] AllHints =
            (ClassHints.Hint[])System.Enum.GetValues(typeof(ClassHints.Hint));

        [SetUp]
        public void SetUp()
        {
            // Editörün kendi kaydı bozulmasın: testten önce sakla, sonra geri yaz.
            savedPrefs = System.Array.ConvertAll(AllHints, h => PlayerPrefs.GetInt(ClassHints.PrefKey(h), 0));
            ClassHints.ResetSeen();
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            player.transform.position = new Vector3(700f, 700f, 0f);
            // Editörde Awake/OnEnable çalışmaz: elle.
            foreach (var behaviour in player.GetComponents<MonoBehaviour>())
                behaviour.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.NonPublic)?.Invoke(behaviour, null);
            typeof(PlayerGrit).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance |
                                                     System.Reflection.BindingFlags.NonPublic).Invoke(player.GetComponent<PlayerGrit>(), null);
            canvas = new GameObject("Canvas", typeof(Canvas));
            hints = HudBuilder.BuildClassHints(canvas, player.GetComponent<PlayerCombat>(), HudBuilder.PixelFont());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvas);
            Object.DestroyImmediate(player);
            for (var i = 0; i < AllHints.Length; i++)
            {
                if (savedPrefs[i] == 1)
                    PlayerPrefs.SetInt(ClassHints.PrefKey(AllHints[i]), 1);
                else
                    PlayerPrefs.DeleteKey(ClassHints.PrefKey(AllHints[i]));
            }
        }

        [Test]
        public void BlockHintFirst_BlockingDismissesIt_ThenGritHint_EachOnce()
        {
            Assert.IsTrue(hints.Applies, "Savaşçıda Gerilim ve Kalkan Darbesi var");
            hints.Tick(0f);
            Assert.IsNull(hints.Current, "Bölüm başında hemen değil");
            hints.Tick(5f);
            Assert.AreEqual(ClassHints.Hint.Block, hints.Current);
            StringAssert.Contains("<color", hints.Text, "Tuş adı vurgulu");
            Assert.IsTrue(ClassHints.Seen(ClassHints.Hint.Block));

            var combat = player.GetComponent<PlayerCombat>();
            combat.SetBlocking(true);
            combat.Filter(new DamageInfo(20, -combat.Aim, 0f, null));
            hints.Tick(5.1f);
            hints.Tick(5.1f + ClassHints.FadeSeconds + 0.01f);
            Assert.AreEqual(ClassHints.Hint.Grit, hints.Current, "Blok yapınca blok ipucu söner, Gerilim ipucu gelir");
            Assert.IsFalse(hints.Request(ClassHints.Hint.Grit), "Bir kez");
            Assert.IsFalse(hints.Request(ClassHints.Hint.Block), "Görüldü");
        }

        [Test]
        public void TouchTexts_ForControlsOnly_AndFade()
        {
            Assert.AreEqual("hint.warrior.block.touch", ClassHints.TextKey(ClassHints.Hint.Block, true));
            Assert.AreEqual("hint.warrior.grit", ClassHints.TextKey(ClassHints.Hint.Grit, true), "Tuş adı yok");
            Assert.AreEqual("hint.trap_dodge.touch", ClassHints.TextKey(ClassHints.Hint.TrapDodge, true));
            Assert.IsTrue(ClassHints.IsGeneral(ClassHints.Hint.TrapDodge), "diken ipucu her sınıfta çıkar");
            Assert.AreEqual(0f, ClassHints.Alpha(0f, 5f));
            Assert.AreEqual(1f, ClassHints.Alpha(2f, 5f));
            Assert.AreEqual(0f, ClassHints.Alpha(5f + ClassHints.FadeSeconds, 5f));
        }

        [Test]
        public void EveryHint_HasItsTexts_MageHintsAreSeparate()
        {
            foreach (ClassHints.Hint hint in System.Enum.GetValues(typeof(ClassHints.Hint)))
            {
                Assert.IsTrue(Core.Localization.Loc.Has(ClassHints.TextKey(hint, false)), hint + " metni");
                Assert.IsTrue(Core.Localization.Loc.Has(ClassHints.TextKey(hint, true)), hint + " telefon metni");
            }
            Assert.IsTrue(ClassHints.IsMageHint(ClassHints.Hint.MageReaction));
            Assert.IsFalse(ClassHints.IsMageHint(ClassHints.Hint.Block));
            StringAssert.Contains(".mage.", ClassHints.PrefKey(ClassHints.Hint.MageEcho));
        }
    }
}
