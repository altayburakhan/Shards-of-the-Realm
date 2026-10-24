using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.UI;

namespace ShardsOfTheRealm.Tests
{
    public class CursorClickTests
    {
        [Test]
        public void Frames_PressedWhileHeld_SparkBrieflyAfterRelease()
        {
            Assert.AreEqual(SceneCursor.Frame.Pressed, SceneCursor.FrameFor(true, 5f));
            Assert.AreEqual(SceneCursor.Frame.Released, SceneCursor.FrameFor(false, 0.05f));
            Assert.AreEqual(SceneCursor.Frame.Normal, SceneCursor.FrameFor(false, SceneCursor.ReleaseSeconds + 0.01f));
            Assert.AreEqual(SceneCursor.Frame.Normal, SceneCursor.FrameFor(false, float.PositiveInfinity));
        }

        [Test]
        public void MenuCursor_HasClickFrames()
        {
            var cursor = CursorBuilder.AddMenuCursor();
            try
            {
                Assert.IsTrue(cursor.HasClickAnimation);
                Assert.AreEqual(CursorBuilder.MenuHotspot, cursor.Hotspot);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cursor.gameObject);
            }
        }
    }
}
