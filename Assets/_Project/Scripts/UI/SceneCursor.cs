using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sahnenin fare imleci: açılınca kurulur (imleç sahneler arasında kalır; her sahne kendi imlecini kurar). Doku yoksa
    /// sistem imleci. Doku "Cursor" tipinde, okunabilir içe aktarılmalı; hotspot imlecin tıklayan ucu (sol üstten piksel).
    /// </summary>
    public class SceneCursor : MonoBehaviour
    {
        [SerializeField] private Texture2D texture;
        [SerializeField] private Vector2 hotspot;

        public Texture2D Texture => texture;
        public Vector2 Hotspot => hotspot;

        public void Configure(Texture2D cursor, Vector2 tip)
        {
            texture = cursor;
            hotspot = tip;
        }

        private void OnEnable() => Apply();

        public void Apply() => Cursor.SetCursor(texture, texture != null ? hotspot : Vector2.zero, CursorMode.Auto);
    }
}
