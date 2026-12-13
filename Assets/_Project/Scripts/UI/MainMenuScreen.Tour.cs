using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana ekran tanıtımı (SHA-208, onboarding 2. adım; telefon ana ekranı). İlk koşu bitip ana ekrana dönülünce ekran
    /// iyice kararır (SHA-210: yumuşak açılarak, %86); önce Kamp, sonra Demirci yuvası karartmanın üstünde kalır, çevresinde hafif altın bir parıltı atar,
    /// üstünde ne işe yaradığını anlatan levha ve Devam / Tamam düğmesi çıkar. Bir kez görülür (PlayerPrefs); koşu sonu
    /// (RunEndScreen) bekleyen yapar, Sandbox'ta ipuçlarıyla sıfırlanır.
    /// </summary>
    public partial class MainMenuScreen
    {
        public const string TourPendingKey = "tour.home.pending";
        public const string TourSeenKey = "tour.home.seen";

        private const float TourDim = 0.86f;
        private const float TourDimFadeSeconds = 0.35f;
        private const float TourPanelWidth = 620f;
        private const float TourPanelPad = 34f;
        private const float TourTitleSize = 36;
        private const int TourBodySize = 25;
        private const float TourTitleGap = 40f;
        private const float TourButtonWidth = 260f;
        private const float TourButtonHeight = 78f;
        private const float TourArtUnit = 4f;
        private const float TourGlowSize = 260f;
        private static readonly Color TourGlow = new Color(1f, 0.82f, 0.38f, 0.5f);

        /// <summary>Koşu bitti: tanıtım görülmediyse ana ekran açılınca çıksın.</summary>
        public static void MarkTourPending()
        {
            if (PlayerPrefs.GetInt(TourSeenKey, 0) == 1)
                return;
            PlayerPrefs.SetInt(TourPendingKey, 1);
            PlayerPrefs.Save();
        }

        public static void ResetTour() => PlayerPrefs.DeleteKey(TourSeenKey);

        private static bool TourWaiting =>
            PlayerPrefs.GetInt(TourPendingKey, 0) == 1 && PlayerPrefs.GetInt(TourSeenKey, 0) != 1;

        /// <summary>Tanıtım ekranda mı.</summary>
        public bool IsTourShown => tourRoot != null;

        public int TourStep => tourStep;

        private RectTransform tourRoot;
        private RectTransform tourPanel;
        private Text tourTitle;
        private Text tourBody;
        private Text tourButtonLabel;
        private Image tourGlowImage;
        private Canvas tourLift;
        private int tourStep = -1;

        // Sıra: Kamp (dock 1), Demirci (dock 0).
        private static readonly int[] TourSockets = { 1, 0 };
        private static readonly string[] TourTitles = { "menu.camp", "menu.smithy" };
        private static readonly string[] TourBodies = { "tour.camp.body", "tour.smithy.body" };

        /// <summary>Ana ekran açılınca (siyahtan açılma bitince) bekleyen tanıtımı başlatır.</summary>
        public void TryStartTour()
        {
            if (IsTourShown || ConsentPrompt.IsOpen || !TourWaiting || !IsHomeShown || !HasCamp || dockButtons[1] == null)
                return;
            StartTour();
        }

        /// <summary>Tanıtımı açar (testler ve önizleme için de).</summary>
        public void StartTour()
        {
            if (IsTourShown)
                return;
            var root = (RectTransform)transform;
            tourRoot = HudFactory.Rect(root, "HomeTour", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(tourRoot);
            tourRoot.SetAsLastSibling();
            var dim = HudFactory.Fill(tourRoot, "Dim", new Color(0f, 0f, 0f, TourDim));
            dim.raycastTarget = true; // arkadaki düğmelere dokunulmasın
            UiFactory.Stretch(dim.rectTransform);
            dim.rectTransform.offsetMin = new Vector2(0f, -400f);
            dim.rectTransform.offsetMax = new Vector2(0f, 400f);
            StartCoroutine(FadeTourDim(dim));

            tourPanel = HudFactory.Rect(tourRoot, "Panel", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            tourPanel.pivot = new Vector2(0.5f, 0f);
            var body = ChunkyArt.Plate(tourPanel, "Body", TourArtUnit);
            UiFactory.Stretch(body.rectTransform);
            body.raycastTarget = true;

            var textWidth = TourPanelWidth - 2f * TourPanelPad;
            tourTitle = HudFactory.Label(tourPanel, "Title", font, (int)TourTitleSize, TextAnchor.UpperCenter, Color.white);
            tourTitle.raycastTarget = false;
            tourTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            ChunkyArt.StyleText(PixelTextEffect.ApplyGold(tourTitle), (int)TourTitleSize);
            tourBody = HudFactory.Label(tourPanel, "Text", font, TourBodySize, TextAnchor.UpperCenter, Color.white);
            tourBody.raycastTarget = false;
            tourBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tourBody.verticalOverflow = VerticalWrapMode.Overflow;
            tourBody.lineSpacing = 1.15f;
            ChunkyArt.StyleText(PixelTextEffect.Apply(tourBody), TourBodySize);
            tourBody.rectTransform.sizeDelta = new Vector2(textWidth, 10f);

            var button = ChunkyArt.MakeButton(tourPanel, "Next", new Vector2(0.5f, 0f),
                new Vector2(0f, TourPanelPad + TourButtonHeight * 0.5f), new Vector2(TourButtonWidth, TourButtonHeight),
                ChunkyArt.Gold, false, TourArtUnit, out var face);
            tourButtonLabel = HudFactory.Label(face, "Label", font, 30, TextAnchor.MiddleCenter, ChunkyArt.GoldInk);
            tourButtonLabel.raycastTarget = false;
            tourButtonLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiFactory.Stretch(tourButtonLabel.rectTransform);
            tourButtonLabel.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * TourArtUnit);
            button.onClick.AddListener(NextTourStep);

            tourStep = -1;
            NextTourStep();
        }

        /// <summary>Karartma sıfırdan TourDim'e yumuşakça koyulaşır (ölçeksiz zamanla).</summary>
        private System.Collections.IEnumerator FadeTourDim(Image dim)
        {
            for (var t = 0f; t < TourDimFadeSeconds && dim != null; t += Time.unscaledDeltaTime)
            {
                dim.color = new Color(0f, 0f, 0f, TourDim * Mathf.SmoothStep(0f, 1f, t / TourDimFadeSeconds));
                yield return null;
            }
            if (dim != null)
                dim.color = new Color(0f, 0f, 0f, TourDim);
        }

        private void NextTourStep()
        {
            Unlift();
            tourStep++;
            if (tourStep >= TourSockets.Length)
            {
                EndTour();
                return;
            }
            var socket = dockButtons[TourSockets[tourStep]];
            if (socket == null || !socket.gameObject.activeInHierarchy)
            {
                NextTourStep();
                return;
            }
            Lift((RectTransform)socket.transform);
            FillTourPanel((RectTransform)socket.transform);
        }

        /// <summary>Yuvayı karartmanın üstüne çıkarır (kendi sıralamasıyla; dokunmayı almaz) ve arkasına altın parıltı koyar.</summary>
        private void Lift(RectTransform socket)
        {
            tourLift = socket.gameObject.AddComponent<Canvas>();
            tourLift.overrideSorting = true;
            var rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            tourLift.sortingLayerID = rootCanvas.sortingLayerID;
            tourLift.sortingOrder = rootCanvas.sortingOrder + 50;
            tourGlowImage = HudFactory.Icon(socket, "TourGlow", SoftGlow, Vector2.one * TourGlowSize);
            tourGlowImage.raycastTarget = false;
            tourGlowImage.color = TourGlow;
            tourGlowImage.transform.SetAsFirstSibling();
            tourGlowImage.rectTransform.anchoredPosition = new Vector2(0f, 4f * DockScale);
        }

        private void Unlift()
        {
            if (tourGlowImage != null)
                Destroy(tourGlowImage.gameObject);
            tourGlowImage = null;
            if (tourLift != null)
                Destroy(tourLift);
            tourLift = null;
        }

        private void FillTourPanel(RectTransform socket)
        {
            tourTitle.text = Loc.Get(TourTitles[tourStep]);
            tourBody.text = Loc.Get(TourBodies[tourStep]);
            tourButtonLabel.text = Loc.Get(tourStep == TourSockets.Length - 1 ? "tour.done" : "tour.next");
            ChunkyArt.StyleText(PixelTextEffect.Apply(tourButtonLabel), 30, ChunkyArt.Gold.Light);

            var bodyHeight = tourBody.preferredHeight;
            var height = TourPanelPad + TourTitleSize + TourTitleGap + bodyHeight + 30f + TourButtonHeight + TourPanelPad;
            tourPanel.sizeDelta = new Vector2(TourPanelWidth, height);
            tourTitle.rectTransform.anchorMin = tourTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tourTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            tourTitle.rectTransform.anchoredPosition = new Vector2(0f, -TourPanelPad);
            tourTitle.rectTransform.sizeDelta = new Vector2(TourPanelWidth, TourTitleSize + 8f);
            tourBody.rectTransform.anchorMin = tourBody.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tourBody.rectTransform.pivot = new Vector2(0.5f, 1f);
            tourBody.rectTransform.anchoredPosition = new Vector2(0f, -TourPanelPad - TourTitleSize - TourTitleGap);
            tourBody.rectTransform.sizeDelta = new Vector2(TourPanelWidth - 2f * TourPanelPad, bodyHeight + 4f);

            // Levha yuvanın üstünde: altı yuvanın tepesinden biraz yukarıda (Başla göbeğinin de üstünde kalır).
            var top = tourRoot.InverseTransformPoint(socket.TransformPoint(new Vector3(0f, socket.rect.yMax, 0f)));
            var bottom = top.y - tourRoot.rect.yMin + 40f;
            if (playRect != null)
            {
                var hubTop = tourRoot.InverseTransformPoint(playRect.TransformPoint(new Vector3(0f, playRect.rect.yMax, 0f)));
                bottom = Mathf.Max(bottom, hubTop.y - tourRoot.rect.yMin + 20f);
            }
            tourPanel.anchoredPosition = new Vector2(0f, bottom);
        }

        private void EndTour()
        {
            Unlift();
            PlayerPrefs.SetInt(TourSeenKey, 1);
            PlayerPrefs.DeleteKey(TourPendingKey);
            PlayerPrefs.Save();
            if (tourRoot != null)
                Destroy(tourRoot.gameObject);
            tourRoot = null;
            tourStep = -1;
        }

        /// <summary>Parıltı yavaşça nefes alır (Update'ten).</summary>
        private void TickTour(float time)
        {
            if (tourGlowImage == null)
                return;
            var pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
            var color = TourGlow;
            color.a = Mathf.Lerp(0.32f, 0.62f, pulse);
            tourGlowImage.color = color;
            tourGlowImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.06f, pulse);
        }
    }
}
