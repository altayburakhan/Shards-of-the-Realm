using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda duraklatma penceresi (SHA-175): sol üstteki tuşa basınca oyun durur ve ortada tek pencere açılır (yan
    /// sütun yok): Oyuna Dön, Ayarlar, Pes Et (SHA-236), Oyundan Çık. Ayarlar oyun menüsünü ayarlar sekmesinde açar
    /// (SHA-203); menü kapanınca bu pencereye dönülür. Karakter (envanter) oyun ekranının sol altındaki düğmede (SHA-255).
    /// Sahnede kayıtlı üç düğmeli pencere telefonda gizlenir, bu pencere çalışırken kurulur (sahne kaydı gerekmez).
    /// </summary>
    public partial class PauseMenu
    {
        public static string QuitLabel => Core.Localization.Loc.Get("pause.quit");

        // Ölçüler duraklatma tuvalinin biriminde (dikte 400 genişlik); çizim pikseli MobileArtUnit (oyun menüsünün
        // telefon sayfalarıyla aynı görünür boyda).
        private const float MobileArtUnit = 2f;
        // SHA-255: düğmeler ve yazılar küçüldü, Karakter düğmesi oyun ekranının sol altına taşındı.
        private const float MobileWidth = 280f;
        private const float MobileButtonWidth = 224f;
        private const float MobileButtonHeight = 44f;
        private const float MobileButtonStep = 54f;
        private const float MobileTop = 54f;
        private const float MobileBottom = 22f;
        private const int MobileTitleSize = 18;
        private const int MobileFontSize = 13;

        /// <summary>Oyun menüsü bu pencereden açıldı: kapanınca duraklatma penceresi yeniden açılır.</summary>
        private bool returnToPause;

        /// <summary>Telefondaki pencerenin düğmeleri (yukarıdan aşağı; testler ve önizleme için).</summary>
        public Button[] MobileButtons { get; private set; } = new Button[0];

        /// <summary>
        /// Telefon penceresi (SHA-203): oyun menüsünün telefon sayfaları gibi tombul koyu levha, üstte başlık levhası,
        /// iri basılır düğmeler (Oyuna Dön altın, ötekiler mor). Ayarlar oyun menüsünün telefon Ayarlar sayfasını açar.
        /// </summary>
        private void BuildMobileMenu()
        {
            if (menuWindow == null || menuWindow.name == "MobileMenu")
                return;
            var old = menuWindow;
            var parent = (RectTransform)old.transform.parent;
            old.SetActive(false);
            Destroy(old);

            var entries = new (string name, string key, bool gold)[]
            {
                ("Resume", "pause.resume", true),
                ("Settings", "settings.title", false),
                ("Surrender", "pause.surrender", false),
                ("MainMenu", "pause.quit", false),
            };
            var height = MobileTop + (entries.Length - 1) * MobileButtonStep + MobileButtonHeight + MobileBottom;
            var window = HudFactory.Rect(parent, "MobileMenu", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MobileWidth, height));
            var body = ChunkyArt.Plate(window, "Body", MobileArtUnit);
            UiFactory.Stretch(body.rectTransform);
            body.raycastTarget = true;
            menuWindow = window.gameObject;

            // Başlık levhası pencerenin üst kenarına oturur.
            var plate = HudFactory.Rect(window, "TitlePlate", new Vector2(0.5f, 1f), new Vector2(0f, 0f), Vector2.zero);
            plate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(plate, "Body", MobileArtUnit);
            var title = HudFactory.Label(plate, "Title", font, MobileTitleSize, TextAnchor.MiddleCenter, Color.white);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.raycastTarget = false;
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 2f);
            ChunkyArt.StyleText(PixelTextEffect.ApplyGold(title), MobileTitleSize);
            LocalizedText.Set(title, "pause.title");
            plate.sizeDelta = new Vector2(Mathf.Max(150f, title.preferredWidth + 48f), MobileTitleSize + 22f);

            var buttons = new Button[entries.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                var (name, key, gold) = entries[i];
                var button = ChunkyArt.MakeButton(window, name, new Vector2(0.5f, 1f),
                    new Vector2(0f, -MobileTop - MobileButtonHeight * 0.5f - i * MobileButtonStep),
                    new Vector2(MobileButtonWidth, MobileButtonHeight), gold ? ChunkyArt.Gold : ChunkyArt.Violet, false,
                    MobileArtUnit, out var face);
                var label = HudFactory.Label(face, "Label", font, MobileFontSize, TextAnchor.MiddleCenter, Color.white);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                UiFactory.Stretch(label.rectTransform);
                // Yazı dudağın üstündeki yüzün ortasında.
                label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
                ChunkyArt.StyleText(PixelTextEffect.Apply(label), MobileFontSize, gold ? ChunkyArt.GoldInk : (Color?)null);
                label.text = Core.Localization.Loc.Get(key);
                // Çıkış ve Pes Et düğmelerinin yazısını SetMainMenuLabel yönetir (onay sorusu).
                if (name != "MainMenu" && name != "Surrender")
                    LocalizedText.Set(label, key);
                buttons[i] = button;
            }
            resumeButton = buttons[0];
            settingsButton = buttons[1];
            surrenderButton = buttons[2];
            surrenderButton.GetComponentInChildren<Text>().color = WarningText;
            mainMenuButton = buttons[3];
            mainMenuButton.GetComponentInChildren<Text>().color = WarningText;
            MobileButtons = buttons;
            SetMainMenuLabel();
        }

        /// <summary>Duraklatmayı kapatıp oyun menüsünü verilen sekmede açar (kapanınca buraya dönülür).</summary>
        private void OpenGameMenu(GameMenu.Tab tab)
        {
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            if (gameMenu == null)
                return;
            Close();
            returnToPause = gameMenu.Open(tab);
            if (!returnToPause)
                Open();
        }

        /// <summary>Oyun menüsü kapandıysa duraklatma penceresi yeniden açılır (Update).</summary>
        private void ReturnFromGameMenu()
        {
            if (!returnToPause || GameMenu.IsAnyOpen)
                return;
            returnToPause = false;
            Open();
        }
    }
}
