using UnityEngine;
using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sahnenin fare imleci: açılınca kurulur (imleç sahneler arasında kalır; her sahne kendi imlecini kurar). Doku yoksa
    /// sistem imleci. Doku "Cursor" tipinde, okunabilir içe aktarılmalı; hotspot imlecin tıklayan ucu (sol üstten piksel).
    /// Tıklama animasyonu: sol tuşa basılıyken basılı kare (eldiven aşağı bastırır), bırakınca kısa bir an kıvılcımlı kare,
    /// sonra normal imleç. Kareler yoksa imleç değişmez.
    /// </summary>
    public class SceneCursor : MonoBehaviour
    {
        /// <summary>Bırakınca kıvılcımlı karenin ekranda kaldığı süre (sn).</summary>
        public const float ReleaseSeconds = 0.12f;

        public enum Frame
        {
            Normal,
            Pressed,
            Released,
        }

        [SerializeField] private Texture2D texture;
        [SerializeField] private Vector2 hotspot;
        [SerializeField] private Texture2D pressedTexture;
        [SerializeField] private Texture2D releasedTexture;

        private Frame shown = Frame.Normal;
        private float releasedAt = float.NegativeInfinity;

        public Texture2D Texture => texture;
        public Vector2 Hotspot => hotspot;
        public bool HasClickAnimation => pressedTexture != null;
        public Frame Shown => shown;

        public void Configure(Texture2D cursor, Vector2 tip, Texture2D pressed = null, Texture2D released = null)
        {
            texture = cursor;
            hotspot = tip;
            pressedTexture = pressed;
            releasedTexture = released;
        }

        /// <summary>Bu anda gösterilecek kare: basılıyken basılı, bırakıştan sonraki kısa sürede kıvılcımlı, yoksa normal.</summary>
        public static Frame FrameFor(bool held, float sinceRelease) =>
            held ? Frame.Pressed : sinceRelease >= 0f && sinceRelease < ReleaseSeconds ? Frame.Released : Frame.Normal;

        private void OnEnable() => Apply();

        public void Apply() => Show(Frame.Normal, true);

        private void Update()
        {
            if (!HasClickAnimation)
                return;
            var mouse = Mouse.current;
            if (mouse == null)
                return;
            if (mouse.leftButton.wasReleasedThisFrame)
                releasedAt = Time.unscaledTime;
            Show(FrameFor(mouse.leftButton.isPressed, Time.unscaledTime - releasedAt), false);
        }

        /// <summary>Kareyi değiştirir (aynıysa dokunmaz; imleci her karede yeniden kurmamak için).</summary>
        private void Show(Frame frame, bool force)
        {
            if (!force && frame == shown)
                return;
            shown = frame;
            var image = frame == Frame.Pressed && pressedTexture != null ? pressedTexture
                : frame == Frame.Released && releasedTexture != null ? releasedTexture
                : texture;
            Cursor.SetCursor(image, image != null ? hotspot : Vector2.zero, CursorMode.Auto);
        }
    }
}
