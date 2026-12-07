using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Dokunmatik kontrollerin aynı karede okunan değerleri. Ekrandaki çubuk ve tuşlar sanal gamepad'e de yazar, ama
    /// Input System o olayı ancak bir sonraki karede işler (telefonda ~17 ms fazladan gecikme). Dokunma olayları
    /// EventSystem'de (-1000) PlayerInputReader'dan önce geldiği için oyuncu girdisi buradan aynı karede okunur.
    /// Anahtar: sanal gamepad'deki denetimin yolu (ör. "&lt;Gamepad&gt;/leftStick"), eylemlerin bağıyla aynı.
    /// </summary>
    public static class TouchInput
    {
        private struct Button
        {
            public bool Down;
            public int PressFrame;
            public int ReleaseFrame;
        }

        private static readonly Dictionary<string, int> registered = new Dictionary<string, int>();
        private static readonly Dictionary<string, Vector2> vectors = new Dictionary<string, Vector2>();
        private static readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();

        /// <summary>Ekranda bu yola yazan bir dokunmatik kontrol var mı?</summary>
        public static bool Knows(string path) => path != null && registered.ContainsKey(path);

        /// <summary>Kontrol açılınca çağrılır (aynı yola birden çok kontrol yazabilir: saldırı ve blok tuşunun nişanı).</summary>
        public static void Register(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            registered.TryGetValue(path, out var count);
            registered[path] = count + 1;
        }

        /// <summary>Kontrol kapanınca çağrılır; son kontrol de kapanınca yolun değeri silinir.</summary>
        public static void Unregister(string path)
        {
            if (string.IsNullOrEmpty(path) || !registered.TryGetValue(path, out var count))
                return;
            if (count > 1)
            {
                registered[path] = count - 1;
                return;
            }
            registered.Remove(path);
            vectors.Remove(path);
            buttons.Remove(path);
        }

        public static void SetVector(string path, Vector2 value)
        {
            if (!string.IsNullOrEmpty(path))
                vectors[path] = value;
        }

        /// <summary>Bu yola yazan bir kontrol varsa onun son değeri (henüz yazmadıysa sıfır) ve true.</summary>
        public static bool TryGetVector(string path, out Vector2 value)
        {
            if (!Knows(path))
            {
                value = Vector2.zero;
                return false;
            }
            vectors.TryGetValue(path, out value);
            return true;
        }

        public static void SetButton(string path, bool down)
        {
            if (string.IsNullOrEmpty(path))
                return;
            buttons.TryGetValue(path, out var state);
            if (state.Down == down)
                return;
            state.Down = down;
            if (down)
                state.PressFrame = Time.frameCount;
            else
                state.ReleaseFrame = Time.frameCount;
            buttons[path] = state;
        }

        /// <summary>Basılı mı; aynı karede basılıp bırakılan dokunuş da o karede basılı sayılır (kaçmasın).</summary>
        public static bool IsPressed(string path) =>
            buttons.TryGetValue(path, out var state) && (state.Down || state.PressFrame == Time.frameCount);

        public static bool WasPressedThisFrame(string path) =>
            buttons.TryGetValue(path, out var state) && state.PressFrame == Time.frameCount;

        public static bool WasReleasedThisFrame(string path) =>
            buttons.TryGetValue(path, out var state) && state.ReleaseFrame == Time.frameCount;

        /// <summary>Testler ve sahne değişimi için: her şeyi unutur.</summary>
        public static void Clear()
        {
            registered.Clear();
            vectors.Clear();
            buttons.Clear();
        }
    }
}
