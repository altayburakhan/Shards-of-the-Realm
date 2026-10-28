using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SwingTrailTests
    {
        private static int Opaque(Sprite sprite, out int behind)
        {
            var texture = sprite.texture;
            var count = 0;
            behind = 0;
            var center = texture.width * 0.5f;
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    if (texture.GetPixel(x, y).a <= 0f)
                        continue;
                    count++;
                    if (x + 0.5f < center)
                        behind++;
                }
            }
            return count;
        }

        [Test]
        public void ArcaneTrail_IsPurple_AndCircles()
        {
            var normal = SwingTrailArt.Frames(new SwingTrailArt.Style(360f, 1.1f, false, false), 52f)[2].texture;
            var arcane = SwingTrailArt.Frames(new SwingTrailArt.Style(360f, 1.1f, false, false, false, true), 52f)[2].texture;
            Assert.AreNotSame(normal, arcane, "Ayrı önbellek");
            int purple = 0, behind = 0;
            var pixels = arcane.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0)
                    continue;
                if (p.r > p.g + 40 && p.b > p.g + 40)
                    purple++;
                if (i % arcane.width < arcane.width / 2)
                    behind++;
            }
            Assert.Greater(purple, 50, "Büyü izi mor");
            Assert.Greater(behind, 0, "Bütün çevreyi sarar (nişanın arkasına da)");
        }

        [Test]
        public void Frames_OpenAlongTheSwing_ThenFade_StayInTheArc()
        {
            var frames = SwingTrailArt.Frames(new SwingTrailArt.Style(120f, 1.1f, false, false), 52f);
            Assert.AreEqual(4, frames.Length);
            var first = Opaque(frames[0], out var behind0);
            var full = Opaque(frames[2], out var behind2);
            Assert.Greater(first, 0, "İlk karede iz başlar");
            Assert.Greater(full, first, "İz kılıçla birlikte açılır");
            Assert.AreEqual(0, behind0 + behind2, "120° yay nişanın arkasına taşmaz");
            Assert.AreEqual(Mathf.CeilToInt(1.1f * 52f * 2f) + 2, frames[0].texture.width, "Boyu menzile göre");
            Assert.AreEqual(FilterMode.Point, frames[0].texture.filterMode, "Keskin piksel");
            Assert.AreSame(frames, SwingTrailArt.Frames(new SwingTrailArt.Style(120f, 1.1f, false, false), 52f), "Önbellekten");
        }

        [Test]
        public void Upgrades_GrowTheTrail_ComboIsThicker_CritIsGold()
        {
            var normal = new SwingTrailArt.Style(120f, 1.1f, false, false);
            var wide = new SwingTrailArt.Style(200f, 3.1f, false, false);
            Assert.Greater(SwingTrailArt.Frames(wide, 52f)[0].texture.width, SwingTrailArt.Frames(normal, 52f)[0].texture.width);
            Assert.Greater(SwingTrailArt.Width(new SwingTrailArt.Style(120f, 1.1f, false, true)), SwingTrailArt.Width(normal), "Kombo daha kalın");

            var crit = SwingTrailArt.Frames(new SwingTrailArt.Style(120f, 1.1f, true, false), 52f)[2].texture;
            var gold = false;
            for (var y = 0; y < crit.height && !gold; y++)
                for (var x = 0; x < crit.width && !gold; x++)
                {
                    var c = crit.GetPixel(x, y);
                    gold = c.a > 0f && c.b < c.r - 0.3f;
                }
            Assert.IsTrue(gold, "Kritik iz altın sarısı");
        }

        [Test]
        public void SweepDirection_FollowsTheAttackAnimation()
        {
            // Saldırı iskeletlerinde kılıç sağ elde sağdan sola (saat yönünün tersine) gider; sağa bakışın karesi ters yönde.
            foreach (var facing in new[] { Facing8.South, Facing8.SouthWest, Facing8.West, Facing8.NorthWest, Facing8.North,
                         Facing8.NorthEast, Facing8.SouthEast })
                Assert.IsFalse(PlayerCombat.SweepsClockwise(facing), Facing8.Names[facing]);
            Assert.IsTrue(PlayerCombat.SweepsClockwise(Facing8.East));

            Assert.AreEqual(-60f, AimMath.SwingAngle(0f, 120f, 0f, false), 0.001f, "Ters yönde -yarı açıdan başlar");
            Assert.AreEqual(60f, AimMath.SwingAngle(0f, 120f, 1f, false), 0.001f);
            Assert.AreEqual(60f, AimMath.SwingAngle(0f, 120f, 0f), 0.001f, "Varsayılan saat yönünde");
        }

        [Test]
        public void Player_PlaysTrailOnAttack_TowardAim_ThenHides()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var trail = go.GetComponent<SwingTrail>();
                Assert.IsNotNull(trail, "Oyuncuda savurma izi");
                Assert.IsFalse(trail.Renderer.enabled, "Saldırmadan görünmez");
                typeof(SwingTrail).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(trail, null);
                var combat = go.GetComponent<PlayerCombat>();
                combat.SetAim(Vector2.down);

                // Oyundaki sıra: saldırı süpürme yönünü belirler, ardından iz oynar.
                Assert.IsTrue(combat.TryAttack());
                Assert.IsFalse(combat.SwingClockwise, "Aşağı saldırıda kılıç saat yönünün tersine");
                trail.Play(combat.AttackStreak);
                Assert.IsTrue(trail.Renderer.enabled);
                Assert.AreEqual(0, trail.CurrentFrame);
                Assert.AreEqual(-90f, Mathf.DeltaAngle(0f, trail.Renderer.transform.localEulerAngles.z), 0.01f, "Nişana döner");
                Assert.Greater(trail.Renderer.sortingOrder, go.transform.Find("Sprite").GetComponent<SpriteRenderer>().sortingOrder,
                    "Aşağı savururken karakterin önünde");

                Assert.IsTrue(trail.Renderer.flipY, "Aşağıda kılıç saat yönünün tersine süpürür: iz aynalı");

                trail.Tick(combat.SwingVisualSeconds * 0.6f);
                Assert.Greater(trail.CurrentFrame, 0, "İlerler");
                trail.Tick(1f);
                Assert.IsFalse(trail.Renderer.enabled, "Söner ve gizlenir");
                Assert.IsFalse(trail.IsPlaying);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
