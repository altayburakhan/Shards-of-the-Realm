using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Appearance;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class CharacterCreationTests
    {
        private const string TestRoot = "Assets/_Project/__CharacterCreationTest";

        [TearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TestRoot);

        [Test]
        public void Appearance_ValidateKeepsIndicesInRange_AndUnknownStyleFallsBack()
        {
            var look = new CharacterAppearance { hairStyle = "yok", hairColor = 99, eyeColor = -3 };
            look.Validate();
            Assert.AreEqual(AppearancePalette.DefaultHairStyle, look.hairStyle, "bilinmeyen stil varsayılana döner");
            Assert.AreEqual(AppearancePalette.HairColors.Length - 1, look.hairColor);
            Assert.AreEqual(0, look.eyeColor);

            var copy = JsonUtility.FromJson<CharacterAppearance>(JsonUtility.ToJson(look));
            Assert.AreEqual(look.hairStyle, copy.hairStyle);

            for (var seed = 0; seed < 20; seed++)
            {
                var random = CharacterAppearance.Random(new System.Random(seed));
                Assert.IsTrue(AppearancePalette.HasStyle(random.hairStyle), "rastgele görünümde bilinen stil");
            }
        }

        [Test]
        public void Palette_SwapsSkinEyeAndHairTones()
        {
            var look = new CharacterAppearance { skinColor = 3, eyeColor = 1, hairColor = 2 };
            var from = new List<Color32>();
            var to = new List<Color32>();
            AppearancePalette.BodySwaps(look, from, to);
            Assert.AreEqual(AppearancePalette.SkinBase.Length + AppearancePalette.EyeBase.Length, from.Count);
            Assert.LessOrEqual(from.Count, PaletteSwap.MaxSwaps, "gölgelendirici hepsini değiştirebilmeli");
            Assert.AreEqual(AppearancePalette.SkinTones[3].Tones[0], to[0]);
            Assert.AreEqual(AppearancePalette.EyeColors[1].Tones[0], to[AppearancePalette.SkinBase.Length]);

            AppearancePalette.HairSwaps(look, from, to);
            Assert.AreEqual(AppearancePalette.HairBase.Length, from.Count);
            Assert.AreEqual(AppearancePalette.HairColors[2].Tones[3], to[3]);
            Assert.AreEqual(5, AppearancePalette.HairStyles.Length, "4 saç + kel");
        }

        [Test]
        public void BuiltScene_PreviewsAndChangesTheLook()
        {
            // Kayıttan okunan görünüm teste karışmasın.
            CharacterAppearance.Current = new CharacterAppearance();
            CharacterCreationSceneBuilder.Build(TestRoot);
            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen);
            Assert.IsNotNull(screen.GetComponentInParent<Canvas>().GetComponent<UnityEngine.UI.GraphicRaycaster>(), "Butonlar tıklanabilmeli");
            Assert.IsNotNull(Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>());
            Assert.AreEqual(DungeonSceneBuilder.ScenePath(TestRoot), screen.GameScenePath, "Maceraya Başla zindanı açar");
            Assert.AreEqual(4, screen.HairStyleCount, "kel dışındaki 4 saç stili");
            Assert.AreEqual(CursorBuilder.MenuCursorPath, AssetDatabase.GetAssetPath(Object.FindAnyObjectByType<SceneCursor>().Texture),
                "menüyle aynı imleç");

            Assert.AreEqual(Facing8.South, screen.Direction, "önden bakar");
            Assert.IsNotNull(screen.BodySprite);
            StringAssert.Contains("south", screen.BodySprite.name);
            Assert.IsNotNull(screen.HairSprite, "erkeğin ilk stili saçlı");
            StringAssert.Contains("hair_messy_south", screen.HairSprite.name);

            screen.Rotate(1);
            Assert.AreEqual(Facing8.SouthEast, screen.Direction);
            StringAssert.Contains("south-east", screen.HairSprite.name, "saç da döner");

            screen.NextStyle(-1);
            Assert.AreEqual("Kel", screen.StyleLabel, "listenin başından geri: sona sarar");
            Assert.IsNull(screen.HairSprite, "kelde saç yok");

            screen.SetSkinColor(4);
            Assert.AreEqual(4, screen.Appearance.skinColor);
        }

        [Test]
        public void CharacterLook_RecolorsBody_AndSeatsHairOnEveryFrame()
        {
            var root = new GameObject("Player");
            var body = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            var hair = new GameObject("Hair").AddComponent<SpriteRenderer>();
            hair.transform.SetParent(root.transform, false);
            CharacterCreationSceneBuilder.LoadHair(out var styles, out var sprites);
            var look = root.AddComponent<CharacterLook>();
            look.Configure(body, hair, HairAnchorsBuilder.GetOrCreate(), styles, sprites, 42f, 52f);
            look.Apply(new CharacterAppearance { hairStyle = "long", skinColor = 4, hairColor = 2 });

            Sprite Frame(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{CharacterCreationSceneBuilder.BodyFolder}body_{name}.png");
            var idle = Frame("idle_south_0");
            body.sprite = idle;
            look.Refresh();
            Assert.AreNotSame(idle, body.sprite, "gövde seçilen tene boyanmış kopyayla değişir");
            Assert.AreEqual(idle.name, body.sprite.name, "kopya aynı adı taşır (ekipman soketleri adla bulunur)");
            Assert.IsTrue(look.HairVisible);
            StringAssert.Contains("hair_long_south", hair.sprite.name);
            Assert.AreEqual(new Vector3(1f + look.HairNudge(Facing8.South).x, 10f, 0f) / 52f, hair.transform.localPosition, "bekleme karesinde kafanın üstünde");

            body.sprite = Frame("roll_west_1");
            look.Refresh();
            Assert.IsTrue(look.HairVisible, "taklada saç kafayla döner");
            Assert.AreNotEqual(0f, hair.transform.localEulerAngles.z);
            body.sprite = Frame("roll_north_2");
            look.Refresh();
            Assert.IsFalse(look.HairVisible, "kafa görünmüyorsa saç gizlenir");

            look.Apply(new CharacterAppearance { hairStyle = AppearancePalette.BaldStyle });
            body.sprite = idle;
            look.Refresh();
            Assert.IsFalse(look.HairVisible, "kelde saç yok");
            Object.DestroyImmediate(root);
        }
    }
}
