using NUnit.Framework;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SkillTreeViewTests
    {
        private static (GameObject root, SkillTreeView view, RectTransform tree) Make(Rect bounds)
        {
            var root = new GameObject("TreeView", typeof(RectTransform));
            var viewport = (RectTransform)root.transform;
            viewport.sizeDelta = new Vector2(800f, 400f);
            var tree = (RectTransform)new GameObject("Tree", typeof(RectTransform)).transform;
            tree.SetParent(viewport, false);
            var view = root.AddComponent<SkillTreeView>();
            view.Bind(tree, bounds);
            return (root, view, tree);
        }

        [Test]
        public void Bind_CentersTree_AndShrinksWhenTooBig()
        {
            var (root, view, _) = Make(new Rect(0f, 0f, 400f, 200f));
            try
            {
                Assert.AreEqual(1f, view.Zoom, "Sığan ağaç büyütülmez");
                Assert.AreEqual(new Vector2(-200f, -100f), view.Offset, "Ortalanır");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            (root, view, _) = Make(new Rect(-1000f, -500f, 2000f, 1000f));
            try
            {
                Assert.Less(view.Zoom, 1f, "Büyük ağaç küçültülerek sığdırılır");
                Assert.GreaterOrEqual(view.Zoom, SkillTreeView.MinZoom);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ZoomAround_KeepsPointUnderCursor_PanIsClamped()
        {
            var (root, view, _) = Make(new Rect(-300f, -150f, 600f, 300f));
            try
            {
                var cursor = new Vector2(100f, 50f);
                var before = (cursor - view.Offset) / view.Zoom;
                view.ZoomAround(cursor, 1.5f);
                Assert.AreEqual(1.5f, view.Zoom, 0.0001f);
                var after = (cursor - view.Offset) / view.Zoom;
                Assert.AreEqual(before.x, after.x, 0.01f, "İmlecin altındaki nokta yerinde kalır");
                Assert.AreEqual(before.y, after.y, 0.01f);

                view.ZoomAround(Vector2.zero, 10f);
                Assert.AreEqual(SkillTreeView.MaxZoom, view.Zoom, 0.0001f);

                view.Pan(new Vector2(100000f, 0f));
                // Ağacın sol kenarı pencerenin sağ kenarından Margin içeride kalır.
                Assert.AreEqual(400f - SkillTreeView.Margin, view.Offset.x - 300f * view.Zoom, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
