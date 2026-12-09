using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda duraklatma penceresi (SHA-175): sol üstteki tuşa basınca oyun durur ve ortada tek pencere açılır (yan
    /// sütun yok): Oyuna Dön, Karakter, Harita, Yetenekler, Ayarlar, Oyundan Çık. Karakter / Harita / Yetenekler oyun
    /// menüsünü o sekmede açar; menü kapanınca bu pencereye dönülür. Düğmeler dokunmaya uygun büyüklükte.
    /// Sahnede kayıtlı üç düğmeli pencere telefonda gizlenir, bu pencere çalışırken kurulur (sahne kaydı gerekmez).
    /// </summary>
    public partial class PauseMenu
    {
        public static string QuitLabel => Core.Localization.Loc.Get("pause.quit");

        private const float MobileButtonWidth = 220f;
        private const float MobileButtonHeight = 30f;
        private const float MobileButtonStep = 38f;
        private const float MobileWidth = 280f;
        private const float MobileTitleSpace = 34f;
        private const float MobilePadding = 20f;
        private const int MobileFontSize = 10;
        /// <summary>Alt kenarda pencere çerçevesine ek pay (son düğme çerçeveye yapışmasın).</summary>
        private const float MobileBottomExtra = 14f;

        /// <summary>Oyun menüsü bu pencereden açıldı: kapanınca duraklatma penceresi yeniden açılır.</summary>
        private bool returnToPause;

        /// <summary>Telefondaki pencerenin düğmeleri (yukarıdan aşağı; testler ve önizleme için).</summary>
        public Button[] MobileButtons { get; private set; } = new Button[0];

        private void BuildMobileMenu()
        {
            if (menuWindow == null || menuWindow.name == "MobileMenu")
                return;
            var old = menuWindow;
            var parent = (RectTransform)old.transform.parent;
            old.SetActive(false);
            Destroy(old);

            var entries = new (string name, string key, System.Action action)[]
            {
                ("Resume", "pause.resume", null),
                ("Character", "pause.character", () => OpenGameMenu(GameMenu.Tab.Inventory)),
                ("Map", "gamemenu.tab.map", () => OpenGameMenu(GameMenu.Tab.Map)),
                ("Skills", "gamemenu.tab.skills", () => OpenGameMenu(GameMenu.Tab.Skills)),
                ("Settings", "settings.title", null),
                ("MainMenu", "pause.quit", null),
            };
            var height = MobileTitleSpace + (entries.Length - 1) * MobileButtonStep + MobileButtonHeight + 2f * MobilePadding + MobileBottomExtra;
            var window = Window(parent, "MobileMenu", "pause.title", new Vector2(MobileWidth, height));
            menuWindow = window.gameObject;
            var buttons = new Button[entries.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                var (name, key, action) = entries[i];
                var button = MenuWidgets.FramedButton(window, name, Core.Localization.Loc.Get(key), font, MobileFontSize,
                    buttonFrame, null, 1f, new Vector2(0.5f, 1f),
                    new Vector2(0f, -(MobileTitleSpace + MobilePadding) - i * MobileButtonStep),
                    new Vector2(MobileButtonWidth, MobileButtonHeight));
                if (name != "MainMenu")
                    LocalizedText.Set(button, key);
                NoWrap(button);
                if (action != null)
                    button.onClick.AddListener(() => action());
                buttons[i] = button;
            }
            resumeButton = buttons[0];
            settingsButton = buttons[4];
            mainMenuButton = buttons[5];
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
