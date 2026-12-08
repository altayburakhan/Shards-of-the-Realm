using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Dik ekranda bütün tuvaller (SHA-140; PC'de ve yatay telefonda hiçbir şey yapmaz). Arayüz yatay referansla kurulu
    /// (HUD 640x360, menüler 1280x720). Telefon dik tutulunca her tuvalin referansı çevrilir: genişlik, yatay yüksekliğin
    /// PortraitWidthRatio katı (HUD 400, menüler 800), genişliğe göre ölçeklenir; yazılar yataydaki boyuta yakın kalır.
    /// Bu genişliğe sığmayan sabit genişlikli pencereler (ekranı yatay dolduran kapların içinde aranır) sığacak kadar
    /// küçültülür; dik düzeni olan ekranlar (SHA-142) zaten sığar. Açılınca kurulan pencereler için sık sık yeniden bakar.
    /// </summary>
    public class PortraitCanvases : MonoBehaviour
    {
        /// <summary>Dik tuval genişliği / yatay referans yüksekliği (HUD: 360 → 400).</summary>
        public const float PortraitWidthRatio = 400f / 360f;
        /// <summary>Küçültülen pencerenin kenarlarda bıraktığı boşluk (tuval birimi).</summary>
        public const float Margin = 6f;
        /// <summary>Ekranı yatay dolduran kapların içine en çok bu kadar inilir.</summary>
        private const int MaxDepth = 3;
        private const float RefreshSeconds = 0.2f;

        private readonly struct Original
        {
            public readonly Vector2 Resolution;
            public readonly CanvasScaler.ScreenMatchMode Mode;
            public readonly float Match;

            public Original(CanvasScaler scaler)
            {
                Resolution = scaler.referenceResolution;
                Mode = scaler.screenMatchMode;
                Match = scaler.matchWidthOrHeight;
            }
        }

        private static readonly Dictionary<CanvasScaler, Original> Originals = new Dictionary<CanvasScaler, Original>();
        /// <summary>Küçültülen pencere: oyunun verdiği ölçek, küçültme oranı ve en son uygulanan ölçek.</summary>
        private struct FitState
        {
            public Vector3 Original;
            public float Factor;
            public Vector3 Applied;
        }

        private static readonly Dictionary<RectTransform, FitState> Fitted = new Dictionary<RectTransform, FitState>();
        private static readonly List<RectTransform> FittedKeys = new List<RectTransform>();
        private static readonly List<CanvasScaler> Dead = new List<CanvasScaler>();
        private static readonly List<RectTransform> DeadRects = new List<RectTransform>();
        private float nextRefresh;

        /// <summary>Dik tuvalin referans ölçüsü (yatay referanstan).</summary>
        public static Vector2 PortraitResolution(Vector2 landscape) => new Vector2(landscape.y * PortraitWidthRatio, landscape.x);

        /// <summary>Genişliği available'ı (kenar boşluğuyla) aşan pencerenin ölçeği (sığıyorsa 1).</summary>
        public static float FitScale(float width, float available) =>
            width > 0f && width > available - 2f * Margin ? Mathf.Max(0.1f, (available - 2f * Margin) / width) : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (!PlatformInfo.IsMobile)
                return;
            var go = new GameObject(nameof(PortraitCanvases));
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<PortraitCanvases>();
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshSeconds;
                Refresh();
            }
            Reapply();
        }

        /// <summary>
        /// Pencerenin ölçeğini oyun değiştirdiyse (ör. menünün açılış animasyonu her kare ölçek verir) yeni ölçek asıl
        /// sayılır ve küçültme onun üstüne yeniden uygulanır.
        /// </summary>
        private static void Reapply()
        {
            FittedKeys.Clear();
            FittedKeys.AddRange(Fitted.Keys);
            foreach (var rect in FittedKeys)
            {
                if (rect == null)
                    continue;
                var fit = Fitted[rect];
                if (rect.localScale == fit.Applied)
                    continue;
                fit.Original = rect.localScale;
                fit.Applied = fit.Original * fit.Factor;
                rect.localScale = fit.Applied;
                Fitted[rect] = fit;
            }
        }

        /// <summary>Bütün tuvallere dik / yatay düzeni uygular (sahne yüklenince ve sık sık).</summary>
        public static void Refresh()
        {
            var portrait = PlatformInfo.IsPortrait;
            foreach (var scaler in FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || !scaler.isActiveAndEnabled)
                    continue;
                var canvas = scaler.GetComponent<Canvas>();
                if (canvas == null || !canvas.isRootCanvas)
                    continue;
                if (!Originals.TryGetValue(scaler, out var original))
                    Originals[scaler] = original = new Original(scaler);
                if (portrait)
                {
                    Set(scaler, PortraitResolution(original.Resolution), CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, 0f);
                    // Genişliğe göre ölçeklenen tuvalin genişliği tam referans genişliğidir; rect.width ise referans
                    // değiştiği karede henüz eski ölçüyü verir.
                    Fit((RectTransform)scaler.transform, PortraitResolution(original.Resolution).x, 0);
                }
                else
                    Set(scaler, original.Resolution, original.Mode, original.Match);
            }
            if (!portrait)
                RestoreFitted();
            Forget();
        }

        private static void Set(CanvasScaler scaler, Vector2 resolution, CanvasScaler.ScreenMatchMode mode, float match)
        {
            if (scaler.referenceResolution != resolution)
                scaler.referenceResolution = resolution;
            if (scaler.screenMatchMode != mode)
                scaler.screenMatchMode = mode;
            if (!Mathf.Approximately(scaler.matchWidthOrHeight, match))
                scaler.matchWidthOrHeight = match;
        }

        /// <summary>
        /// Kabın çocukları: yatayda gerilen (kabı dolduran) çocukların içine iner; sabit genişlikli olan sığmıyorsa küçülür,
        /// sonradan sığarsa (ör. dik düzene geçen ekran) eski ölçeğine döner.
        /// </summary>
        private static void Fit(RectTransform parent, float available, int depth)
        {
            if (available <= 0f)
                return;
            for (var i = 0; i < parent.childCount; i++)
            {
                if (!(parent.GetChild(i) is RectTransform child) || !child.gameObject.activeSelf)
                    continue;
                if (child.GetComponent<PortraitLayoutIgnore>() != null)
                    continue;
                var stretched = child.anchorMin.x <= 0.001f && child.anchorMax.x >= 0.999f;
                if (stretched)
                {
                    if (depth < MaxDepth)
                        Fit(child, available * (child.anchorMax.x - child.anchorMin.x) + child.sizeDelta.x, depth + 1);
                    continue;
                }
                var known = Fitted.TryGetValue(child, out var saved);
                var original = known && child.localScale == saved.Applied ? saved.Original : child.localScale;
                var scale = FitScale(child.rect.width * Mathf.Abs(original.x), available);
                if (scale < 1f)
                {
                    var target = original * scale;
                    Fitted[child] = new FitState { Original = original, Factor = scale, Applied = target };
                    if (child.localScale != target)
                        child.localScale = target;
                }
                else if (known)
                {
                    Fitted.Remove(child);
                    child.localScale = original;
                }
            }
        }

        private static void RestoreFitted()
        {
            foreach (var pair in Fitted)
                if (pair.Key != null && pair.Key.localScale == pair.Value.Applied)
                    pair.Key.localScale = pair.Value.Original;
            Fitted.Clear();
        }

        private static void Forget()
        {
            Dead.Clear();
            foreach (var pair in Originals)
                if (pair.Key == null)
                    Dead.Add(pair.Key);
            foreach (var key in Dead)
                Originals.Remove(key);
            DeadRects.Clear();
            foreach (var pair in Fitted)
                if (pair.Key == null)
                    DeadRects.Add(pair.Key);
            foreach (var key in DeadRects)
                Fitted.Remove(key);
        }
    }
}
