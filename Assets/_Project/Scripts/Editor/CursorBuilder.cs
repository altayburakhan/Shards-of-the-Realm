using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Fare imleçleri (PixelLab): menü ve karakter yaratma zırh eldiveni, oyun sahneleri (Zindan, Sandbox) altın ok
    /// (Art/UI/Candidates/Cursors/00_gold_arrow_1; koyu zeminde ucu net, nişan için).
    /// İmleç dokusu 2 kat büyütülmüş (piksel tekrarı) PNG'dir; Unity onu "Cursor" tipinde, okunabilir alır.
    /// </summary>
    public static class CursorBuilder
    {
        public const string MenuCursorPath = "Assets/_Project/Art/UI/Cursors/cursor_menu.png";
        /// <summary>Menü imlecinin (zırh eldiveni) tıklayan ucu: işaret parmağının ucu (büyütülmüş dokuda, sol üstten piksel).</summary>
        public static readonly Vector2 MenuHotspot = new Vector2(6f, 4f);

        /// <summary>İmleç dokusunu Cursor tipine çevirip yükler (yoksa null: sistem imleci).</summary>
        public static Texture2D LoadCursor(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Cursor || !importer.isReadable))
            {
                importer.textureType = TextureImporterType.Cursor;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Sahneye imleç kuran nesne ekler (texture null: sistem imleci).</summary>
        public static SceneCursor Add(Texture2D texture, Vector2 hotspot)
        {
            var cursor = new GameObject("Cursor").AddComponent<SceneCursor>();
            cursor.Configure(texture, hotspot);
            return cursor;
        }

        /// <summary>Tıklama animasyonunun kareleri: basılı (eldiven bastırır) ve bırakış (parmak ucunda kıvılcım).</summary>
        public const string MenuPressedPath = "Assets/_Project/Art/UI/Cursors/cursor_menu_pressed.png";
        public const string MenuReleasedPath = "Assets/_Project/Art/UI/Cursors/cursor_menu_release.png";

        /// <summary>Oyun imleci: altın ok (aday 00_gold_arrow_1, 2 kat büyütülmüş).</summary>
        public const string GameCursorPath = "Assets/_Project/Art/UI/Cursors/cursor_game.png";
        /// <summary>Okun ucu (büyütülmüş dokuda, sol üstten piksel): nişan buraya.</summary>
        public static readonly Vector2 GameHotspot = new Vector2(8f, 6f);

        public static SceneCursor AddGameCursor() => Add(LoadCursor(GameCursorPath), GameHotspot);

        public static SceneCursor AddMenuCursor()
        {
            var cursor = Add(LoadCursor(MenuCursorPath), MenuHotspot);
            cursor.Configure(cursor.Texture, MenuHotspot, LoadCursor(MenuPressedPath), LoadCursor(MenuReleasedPath));
            return cursor;
        }
    }
}
