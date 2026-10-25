using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollPickupIconTests
    {
        [Test]
        public void GroundScroll_ShowsItsTypeIcon_LikeTheCombineScreen_GlowInTypeColor()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                DungeonSceneBuilder.ScrollPickupPrefabPath(SandboxSceneBuilder.DefaultRoot));
            Assert.IsNotNull(prefab);
            foreach (var scroll in DungeonSceneBuilder.LoadStartingScrolls())
            {
                var go = Object.Instantiate(prefab);
                try
                {
                    var pickup = go.GetComponent<ScrollPickup>();
                    pickup.Show(scroll);
                    var renderer = go.GetComponentInChildren<SpriteRenderer>();
                    Assert.IsNotNull(scroll.icon, scroll.id);
                    Assert.AreSame(scroll.icon, renderer.sprite, $"{scroll.id}: birleştirme ekranındaki simge");
                    Assert.AreEqual(Color.white, renderer.color, "Simge boyanmaz");
                    Assert.AreEqual(ScrollPickup.IconWorldSize, renderer.bounds.size.y, 0.01f, "Yerde 1 karo boyunda");
                    Assert.AreEqual(ScrollPalette.PickupTint(scroll.id), go.GetComponentInChildren<Light2D>().color, "Parıltı türün renginde");
                    Assert.AreSame(scroll, pickup.Scroll);
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void SandboxPanel_CanDropEveryScrollType()
        {
            var player = new GameObject("Player");
            try
            {
                var panel = SandboxSceneBuilder.BuildCheatPanel(SandboxSceneBuilder.DefaultRoot, player, new GameObject[0]);
                Assert.AreEqual(DungeonSceneBuilder.LoadStartingScrolls().Count, panel.ScrollTypes.Count, "Her tür menüde");
                Object.DestroyImmediate(panel.gameObject);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }
    }
}
