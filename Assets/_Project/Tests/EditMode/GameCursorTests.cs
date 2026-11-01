using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Oyun imleci: altın ok, Cursor tipinde, ucu dokunun içinde ve opak pikselde.</summary>
    public class GameCursorTests
    {
        [Test]
        public void GameCursor_IsImportedAsCursor_HotspotOnTheArrowTip()
        {
            var texture = CursorBuilder.LoadCursor(CursorBuilder.GameCursorPath);
            Assert.IsNotNull(texture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(CursorBuilder.GameCursorPath);
            Assert.AreEqual(TextureImporterType.Cursor, importer.textureType);
            var tip = CursorBuilder.GameHotspot;
            Assert.Less(tip.x, texture.width);
            Assert.Less(tip.y, texture.height);
            // Unity dokuyu alttan okur: sol üstten verilen uç y'yi çevir.
            Assert.Greater(texture.GetPixel((int)tip.x, texture.height - 1 - (int)tip.y).a, 0f, "Uç okun üstünde");
        }
    }
}
