using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Görüntü ayarları (SHA-73): HUD ölçeği, küçük haritayı göster/gizle, bilgisayarda ekran kipi ve çözünürlük.
    /// PlayerPrefs'te saklanır; değişince ve her sahne yüklenince uygulanır (alt HUD paneli ölçeklenir, küçük harita
    /// açılır/kapanır; sağ alttaki menü kanadı kendi boyunda kalır). Sahne kurulumuna dokunmaz.
    /// </summary>
    public static class DisplaySettings
    {
        public const string HudScaleKey = "display.hud_scale";
        public const string MinimapKey = "display.minimap";
        public const float HudScaleMin = 0.7f;
        /// <summary>Üst sınır: daha büyükte büyücünün geniş gövdesi sağ alttaki menü kanadına biniyor.</summary>
        public const float HudScaleMax = 1.1f;
        /// <summary>Alt HUD panelinin kurulumdaki ölçeği (HudBuilder.PanelScale).</summary>
        public const float BasePanelScale = 0.6f;

        public static event Action Changed;

        /// <summary>HUD ölçeği çarpanı (1 = kurulumdaki boy).</summary>
        public static float HudScale
        {
            // Telefonda ayarı yok (SHA-255): eskiden değiştirilmiş olsa da kurulumdaki boy.
            get => Core.PlatformInfo.IsMobile ? 1f : Mathf.Clamp(PlayerPrefs.GetFloat(HudScaleKey, 1f), HudScaleMin, HudScaleMax);
            set
            {
                PlayerPrefs.SetFloat(HudScaleKey, Mathf.Clamp(value, HudScaleMin, HudScaleMax));
                Apply();
            }
        }

        public static bool ShowMinimap
        {
            // Telefonda mini harita yok (SHA-149): küçük ekranda oyunu kapatıyordu; harita menüde.
            get => !Core.PlatformInfo.IsMobile && PlayerPrefs.GetInt(MinimapKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(MinimapKey, value ? 1 : 0);
                Apply();
            }
        }

        // ---- Ekran (yalnız bilgisayar) ----

        public static bool Fullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        public static void ToggleFullscreen()
        {
            var mode = Fullscreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            Screen.SetResolution(Screen.width, Screen.height, mode);
            Changed?.Invoke();
        }

        /// <summary>Desteklenen çözünürlükler (en-boy tekrarı olmadan, küçükten büyüğe).</summary>
        public static List<Vector2Int> Resolutions()
        {
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!list.Contains(size))
                    list.Add(size);
            }
            if (list.Count == 0)
                list.Add(new Vector2Int(Screen.width, Screen.height));
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list;
        }

        public static Vector2Int CurrentResolution => new Vector2Int(Screen.width, Screen.height);

        /// <summary>Sıradaki çözünürlüğe geçer (sonuncudan sonra başa döner).</summary>
        public static void NextResolution()
        {
            var list = Resolutions();
            var index = list.IndexOf(CurrentResolution);
            var next = list[(index + 1) % list.Count];
            Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
            Changed?.Invoke();
        }

        public static string ResolutionText(Vector2Int size) => $"{size.x}x{size.y}";

        // ---- Uygulama ----

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply();

        /// <summary>Ayarları sahnedeki HUD'a, menü kanadına ve küçük haritaya uygular.</summary>
        public static void Apply()
        {
            var scale = Vector3.one * (BasePanelScale * HudScale);
            foreach (var hud in UnityEngine.Object.FindObjectsByType<PlayerHud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var panel = MageHud.HudPanelOf(hud);
                if (panel != null)
                    panel.localScale = scale;
            }
            foreach (var map in UnityEngine.Object.FindObjectsByType<Minimap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                map.gameObject.SetActive(ShowMinimap);
            Changed?.Invoke();
        }
    }
}
