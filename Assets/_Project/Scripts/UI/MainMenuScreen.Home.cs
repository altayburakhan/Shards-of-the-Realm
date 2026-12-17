using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefon ana ekranı (SHA-166, yalnızca dik ekranda; PC menüsü aynı kalır). Hybrid-casual düzen:
    /// - Üstte altın kasası (Kamp'ta harcanan), sağ üstte ayarlar çarkı (MenuSettings).
    /// - Logo; ortada iki sayfa (SHA-269): açılışta Bölge sayfası (MainMenuScreen.Regions), yana kaydırınca sınıf sahnesi:
    ///   süzülen arma, altında runlu ışık kaidesi, ad levhası. Sınıf oklarla değişir, seçim kalıcıdır.
    /// - Altta başparmak hizasında dock: Demirci, Kamp, Hikâye, Jenerik; ortada dock'tan taşan, en öndeki büyük yuvarlak
    ///   Başla (çapraz kılıçlar): seçili sınıfla doğrudan karakter yaratmaya gider (ayrı sınıf seçme ekranı yok).
    /// - Android geri tuşu: iki kez basınca çıkar.
    /// Çizimler PixelLab'da, Kırık Hilal HUD diliyle: Resources/MainMenu/Home.
    /// </summary>
    public partial class MainMenuScreen
    {
        public const string HomeArt = ArtResources + "Home/";
        /// <summary>Ana ekranda seçili sınıf (PlayerPrefs).</summary>
        public const string HomeClassKey = "Shards.HomeClass";
        /// <summary>Dock ve yazı levhalarında bir sanat pikseli bu kadar tuval birimi (dik tuval 800 genişlik).</summary>
        public const float DockScale = 1.5f;
        public const float KitScale = 2f;
        public const float CrestScale = 3.75f;
        public const float IconScale = 3f;
        public const float HubIconScale = 5f;
        /// <summary>Geri tuşuna ikinci basışın çıkış sayıldığı süre.</summary>
        public const float BackQuitSeconds = 2f;

        /// <summary>Dock çiziminde (521x200, sol üstten piksel) yuvaların ortası; ortadaki büyük göbek Macera.</summary>
        public static readonly Vector2[] DockSockets =
        {
            new Vector2(53f, 144f), new Vector2(150f, 144f), new Vector2(260f, 104f), new Vector2(369f, 144f),
            new Vector2(466f, 144f),
        };
        public static readonly string[] DockTabs = { "smithy", "camp", "adventure", "story", "credits" };
        private static readonly string[] DockLabels = { "menu.smithy", "menu.camp", "menu.adventure", "menu.story", "credits.button" };
        /// <summary>Küçük yuvaların altındaki yazının yuva ortasından uzaklığı (sanat pikseli).</summary>
        private const float SocketLabelDrop = 33f;
        private const float DockBottom = 16f;
        /// <summary>Ortadaki Başla yuvarlağı: çapı (tuval birimi) ve dock'taki yuvanın üstüne taşma payı.</summary>
        public const float HubDiameter = 345f;
        private const float HubRaise = 110f;
        /// <summary>Dock çiziminde göbeğin ortası (sol üstten piksel).</summary>
        private static readonly Vector2 DockHub = new Vector2(260f, 90.5f);
        /// <summary>Sınıf sahnesinin içeriğinin sığması için gereken yükseklik (daha kısa ekranda küçülür).</summary>
        private const float StageNeed = 600f;
        /// <summary>Armanın ortası (sahne içeriğinin ortasına göre); kaide altında, levha onun altında.</summary>
        private const float CrestY = 95f;
        public const float PedestalScale = 2.25f;
        private const float LogoBottom = 430f;
        // SHA-184: perde ince; asıl karartma kenar kararması (MainMenuScreen.HomeLight).
        private static readonly Color HomeVeil = new Color(0.02f, 0.01f, 0.05f, 0.2f);
        private static readonly Color TabLabel = new Color(0.86f, 0.82f, 0.95f);

        private RectTransform home;
        private RectTransform stage;
        private RectTransform stageContent;
        private RectTransform crestRect;
        private RectTransform playRect;
        private Image homeCrest;
        private Image homeLock;
        private Image crestGlow;
        private Image pedestalGlow;
        private Image playGlow;
        private Text homeName;
        private Text homeRole;
        private Text goldLabel;
        private Text toast;
        private Button playButton;
        private UIShine[] hubShines;
        private const float HubShinePhase = 0.15f;

        /// <summary>Başla kilitliyken (sınıf açılmamış) parıltı durur.</summary>
        private void SyncHubShine()
        {
            if (hubShines == null || playButton == null)
                return;
            foreach (var shine in hubShines)
            {
                if (shine != null)
                    shine.enabled = playButton.interactable;
            }
        }
        private readonly Button[] dockButtons = new Button[5];
        private int homeClass;
        private float crestSlide;
        private float lockedShake;
        private float backArmedUntil = -10f;
        private float toastUntil;

        public bool IsHomeShown => home != null && home.gameObject.activeSelf;
        public int HomeClassIndex => homeClass;
        public Button HomePlayButton => playButton;
        public Button DockButton(int index) => dockButtons[index];

        /// <summary>Ana ekranı kurar (yalnızca dik ekranda, Awake'te; sahneye kaydedilmez).</summary>
        private void BuildHome()
        {
            if (home != null)
                return;
            var root = (RectTransform)transform;
            home = HudFactory.Rect(root, "Home", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(home);
            // Ayarlar çarkının ve kararmanın altında.
            home.SetSiblingIndex(mainPanel.transform.GetSiblingIndex());
            ApplySafeArea(home);

            var veil = HudFactory.Fill(home, "Veil", HomeVeil);
            veil.raycastTarget = false;
            var veilRect = veil.rectTransform;
            UiFactory.Stretch(veilRect);
            // Güvenli alanın dışını da örtsün.
            veilRect.offsetMin = new Vector2(0f, -400f);
            veilRect.offsetMax = new Vector2(0f, 400f);
            BuildHomeLight(veil);

            BuildTopBar();
            MoveLogoToHome();
            BuildDock();
            BuildStage();
            BuildToast();
            // En önde: dock'un ve sahnenin üstünde.
            BuildHub();

            homeClass = SavedHomeClass();
            ShowHomeClass(0);
        }

        /// <summary>Çentik ve alt çubuk payı: güvenli alanın dışına bir şey konmaz.</summary>
        private static void ApplySafeArea(RectTransform rect)
        {
            var safe = Screen.safeArea;
            var canvas = rect.GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            rect.offsetMin = new Vector2(0f, safe.yMin / scale);
            rect.offsetMax = new Vector2(0f, -(Screen.height - safe.yMax) / scale);
        }

        private Sprite HomeSprite(string name) => Resources.Load<Sprite>(HomeArt + name);

        private void BuildTopBar()
        {
            var chipSprite = HomeSprite("home_chip");
            var size = chipSprite != null ? chipSprite.rect.size * KitScale : new Vector2(218f, 58f);
            var chip = HudFactory.Rect(home, "Gold", new Vector2(0f, 1f), Vector2.zero, size);
            chip.pivot = new Vector2(0f, 1f);
            chip.anchoredPosition = new Vector2(20f, -20f);
            HudFactory.Icon(chip, "Frame", chipSprite, size).rectTransform.anchoredPosition = Vector2.zero;
            var coin = HudFactory.Icon(chip, "Coin", HomeSprite("home_coin"), Vector2.one * 44f);
            Center(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(38f, 0f), Vector2.one * 44f);
            goldLabel = HudFactory.Label(chip, "Amount", font, 24, TextAnchor.MiddleRight, PixelTextEffect.GoldTop);
            Center(goldLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12f, 2f), new Vector2(size.x - 80f, size.y));
            PixelTextEffect.Apply(goldLabel);
            RefreshGold();
            BuildBestiaryButton(size.y);
        }

        /// <summary>Altın çipinin altında tombul yuvarlak düğme, içinde canavar kitabı: Canavar Ansiklopedisi (SHA-212).</summary>
        private void BuildBestiaryButton(float chipHeight)
        {
            const float size = 88f;
            var button = ChunkyArt.MakeButton(home, "Bestiary", new Vector2(0f, 1f),
                new Vector2(20f + size * 0.5f, -20f - chipHeight - 14f - size * 0.5f), Vector2.one * size, ChunkyArt.Violet, true,
                size / ChunkyArt.RoundPixels, out var face);
            var icon = HudFactory.Icon(face, "Icon", HomeSprite("home_tab_bestiary"), Vector2.one * 64f);
            icon.raycastTarget = false;
            icon.rectTransform.anchoredPosition = new Vector2(0f, size * 0.06f);
            button.onClick.AddListener(() => BestiaryScreen.Open());
        }

        public void RefreshGold()
        {
            if (goldLabel != null)
                goldLabel.text = ProgressStore.LoadSettled().bank.ToString("N0");
        }

        /// <summary>Menünün logosu (amblem + başlık, süzülür) ana ekranın üstüne taşınır.</summary>
        private void MoveLogoToHome()
        {
            if (titleGroup == null && mainPanel != null)
                titleGroup = mainPanel.transform.Find("Title") as RectTransform;
            if (titleGroup == null)
                return;
            titleGroup.SetParent(home, false);
            titleGroup.anchorMin = titleGroup.anchorMax = titleGroup.pivot = new Vector2(0.5f, 1f);
            titleGroup.anchoredPosition = new Vector2(0f, -96f);
            titleGroup.localScale = Vector3.one * 0.9f;
            titleRest = titleGroup.anchoredPosition;
        }

        private void BuildDock()
        {
            var dockSprite = HomeSprite("home_dock");
            var size = dockSprite != null ? dockSprite.rect.size * DockScale : new Vector2(781f, 300f);
            var dock = HudFactory.Rect(home, "Dock", new Vector2(0.5f, 0f), Vector2.zero, size);
            dock.pivot = new Vector2(0.5f, 0f);
            dock.anchoredPosition = new Vector2(0f, DockBottom);
            var body = HudFactory.Icon(dock, "Body", dockSprite, size);
            body.rectTransform.anchoredPosition = Vector2.zero;
            body.raycastTarget = true; // dock'un arkasına dokunma geçmesin

            for (var i = 0; i < DockTabs.Length; i++)
            {
                // Ortadaki yuva Başla'nın altında kalır (BuildHub).
                if (i == 2)
                    continue;
                var center = new Vector2(DockSockets[i].x, -DockSockets[i].y) * DockScale;
                var socket = HudFactory.Rect(dock, "Tab_" + DockTabs[i], new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                var hit = 74f * DockScale;
                Center(socket, new Vector2(0f, 1f), center, Vector2.one * hit);
                var art = HomeSprite("home_tab_" + DockTabs[i]);
                var iconSize = Vector2.one * 32f * IconScale;
                var icon = HudFactory.Icon(socket, "Icon", art, iconSize);
                // Yazıya yer kalsın diye simge biraz yukarıda.
                icon.rectTransform.anchoredPosition = new Vector2(0f, 7f * DockScale);
                // Bütün yuva dokunmayı alır (simgenin saydam pikselleri de).
                var area = HudFactory.Fill(socket, "Hit", Color.clear);
                area.raycastTarget = true;
                UiFactory.Stretch(area.rectTransform);
                var button = socket.gameObject.AddComponent<Button>();
                button.targetGraphic = icon;
                var colors = button.colors;
                colors.pressedColor = new Color(0.75f, 0.7f, 0.85f, 1f);
                colors.disabledColor = new Color(0.45f, 0.42f, 0.5f, 0.9f);
                button.colors = colors;

                var label = HudFactory.Label(socket, "Label", font, 16, TextAnchor.MiddleCenter, TabLabel);
                LocalizedText.Set(label, DockLabels[i]);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                Center(label.rectTransform, new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -SocketLabelDrop * DockScale), new Vector2(200f, 32f));
                PixelTextEffect.Apply(label).OutlineColor = new Color(0.05f, 0.03f, 0.09f, 1f);
                dockButtons[i] = button;
            }

            dockButtons[0].onClick.AddListener(() => HomeLaunch(ClassSelectFor.Smithy));
            dockButtons[1].onClick.AddListener(() => HomeLaunch(ClassSelectFor.Camp));
            dockButtons[3].onClick.AddListener(ReplayStory);
            dockButtons[4].onClick.AddListener(() => FadeTo(ShowCredits));
            dockButtons[0].gameObject.SetActive(HasCamp);
            dockButtons[1].gameObject.SetActive(HasCamp);
            dockButtons[3].gameObject.SetActive(!string.IsNullOrEmpty(introScenePath));
        }

        private float DockHeight
        {
            get
            {
                var dock = HomeSprite("home_dock");
                return (dock != null ? dock.rect.height : 200f) * DockScale;
            }
        }

        /// <summary>Başla yuvarlağının ortasının yüksekliği (ana ekranın altından).</summary>
        private float HubCenterY => DockBottom + DockHeight - DockHub.y * DockScale + HubRaise;
        private float HubTop => HubCenterY + HubDiameter * 0.5f;

        /// <summary>
        /// Ortadaki büyük yuvarlak Başla: dock'taki göbeğin üstüne oturur, ondan büyük ve yukarı taşar, her şeyin önünde.
        /// İçinde çapraz kılıçlar ve "Başla"; nabız gibi atar, arkasında mor ışık.
        /// </summary>
        private void BuildHub()
        {
            var art = HomeSprite("home_hub");
            // Dock ile aynı piksel katı (1,5): 230 piksellik çizim 345 birim.
            var size = art != null ? art.rect.size * DockScale : Vector2.one * HubDiameter;
            playRect = HudFactory.Rect(home, "Hub", new Vector2(0.5f, 0f), Vector2.zero, size);
            playRect.pivot = new Vector2(0.5f, 0.5f);
            playRect.anchoredPosition = new Vector2(0f, HubCenterY);
            playGlow = HudFactory.Icon(playRect, "Glow", SoftGlow, size * 1.3f);
            playGlow.preserveAspect = false;
            playGlow.raycastTarget = false;
            playGlow.rectTransform.anchoredPosition = Vector2.zero;
            var face = HudFactory.Icon(playRect, "Face", art, size);
            face.rectTransform.anchoredPosition = Vector2.zero;
            face.raycastTarget = true;
            face.gameObject.AddComponent<CircleHitArea>();
            var icon = HudFactory.Icon(playRect, "Icon", HomeSprite("home_tab_adventure"), Vector2.one * 32f * HubIconScale);
            icon.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            // Çerçeve ve kılıçların üstünden tek parıltı birlikte süzülür (SHA-194): ortak alan ve faz, ızgara çizim pikseli.
            var hubPixels = size / DockScale;
            hubShines = new[]
            {
                UIShine.Set(face, true, playRect, hubPixels, HubShinePhase),
                UIShine.Set(icon, true, playRect, hubPixels, HubShinePhase),
            };
            playButton = playRect.gameObject.AddComponent<Button>();
            playButton.targetGraphic = face;
            var colors = playButton.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.9f, 1f);
            colors.disabledColor = new Color(0.5f, 0.48f, 0.55f, 1f);
            playButton.colors = colors;
            var label = HudFactory.Label(playRect, "Label", UiFonts.Title, 64, TextAnchor.MiddleCenter, Color.white);
            LocalizedText.Set(label, "menu.start");
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            Center(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(size.x, 72f));
            PixelTextEffect.ApplyGold(label).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            playButton.onClick.AddListener(() => HomeLaunch(ClassSelectFor.Adventure));
            dockButtons[2] = playButton;
            if (homeCrest != null)
            {
                playButton.interactable = ClassCatalog.All[homeClass].Unlocked;
                SyncHubShine();
            }
        }

        private void BuildStage()
        {
            stage = HudFactory.Rect(home, "Stage", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = new Vector2(0f, HubTop + 12f);
            stage.offsetMax = new Vector2(0f, -LogoBottom);
            // Kaydırmayı alan saydam zemin.
            var touch = HudFactory.Fill(stage, "Touch", Color.clear);
            touch.raycastTarget = true;
            UiFactory.Stretch(touch.rectTransform);
            // SHA-269: yana kaydırma Bölge ve Sınıf sayfaları arasında geçer; sınıf oklarla değişir.
            stage.gameObject.AddComponent<HomeSwipe>().Swiped = _ => ToggleHomePage();

            stageContent = HudFactory.Rect(stage, "Content", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(800f, StageNeed));

            // Runlu taş sunak (PixelLab); üst yüzeyinde ışık, arma üstünde süzülür.
            var pedestalArt = HomeSprite("home_pedestal");
            if (pedestalArt != null)
            {
                var pedestal = HudFactory.Icon(stageContent, "Pedestal", pedestalArt, pedestalArt.rect.size * PedestalScale);
                pedestal.raycastTarget = false;
                pedestal.rectTransform.anchoredPosition = new Vector2(0f, -95f);
            }
            pedestalGlow = HudFactory.Icon(stageContent, "PedestalGlow", HomeGlow, new Vector2(300f, 82f));
            pedestalGlow.preserveAspect = false;
            pedestalGlow.raycastTarget = false;
            pedestalGlow.rectTransform.anchoredPosition = new Vector2(0f, -35f);

            crestGlow = HudFactory.Icon(stageContent, "Glow", SoftGlow, Vector2.one * 380f);
            crestGlow.preserveAspect = false;
            crestGlow.raycastTarget = false;
            crestGlow.rectTransform.anchoredPosition = new Vector2(0f, CrestY);

            homeCrest = HudFactory.Icon(stageContent, "Crest", null, Vector2.one * 64f * CrestScale);
            homeCrest.raycastTarget = false;
            crestRect = homeCrest.rectTransform;
            homeLock = HudFactory.Icon(crestRect, "Lock", padlockSprite, Vector2.one * 64f * 1.5f);
            homeLock.raycastTarget = false;
            homeLock.rectTransform.anchoredPosition = Vector2.zero;

            var left = ArrowButton("Prev", "home_arrow_left", new Vector2(-250f, 45f));
            left.onClick.AddListener(() => ShowHomeClass(-1));
            var right = ArrowButton("Next", "home_arrow_right", new Vector2(250f, 45f));
            right.onClick.AddListener(() => ShowHomeClass(1));

            var plateSprite = HomeSprite("home_plate");
            var plateSize = plateSprite != null ? plateSprite.rect.size * KitScale : new Vector2(290f, 82f);
            var plate = HudFactory.Icon(stageContent, "Plate", plateSprite, plateSize);
            plate.raycastTarget = false;
            plate.rectTransform.anchoredPosition = new Vector2(0f, -205f);
            homeName = HudFactory.Label(plate.rectTransform, "Name", font, 32, TextAnchor.MiddleCenter, Color.white);
            homeName.raycastTarget = false;
            UiFactory.Stretch(homeName.rectTransform);
            homeName.rectTransform.offsetMin = new Vector2(0f, 4f);
            PixelTextEffect.ApplyGold(homeName).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);

            homeRole = HudFactory.Label(stageContent, "Role", font, 24, TextAnchor.UpperCenter, RoleColor);
            homeRole.raycastTarget = false;
            homeRole.horizontalOverflow = HorizontalWrapMode.Wrap;
            Center(homeRole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(680f, 70f));
            PixelTextEffect.Apply(homeRole);
            BuildRegionPage();
        }

        private Button ArrowButton(string name, string sprite, Vector2 position)
        {
            var art = HomeSprite(sprite);
            var size = art != null ? art.rect.size * KitScale : Vector2.one * 90f;
            var rect = HudFactory.Rect(stageContent, name, new Vector2(0.5f, 0.5f), position, size);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = HudFactory.Icon(rect, "Face", art, size);
            image.rectTransform.anchoredPosition = Vector2.zero;
            // Parmak için iri dokunma alanı.
            var hit = HudFactory.Fill(rect, "Hit", Color.clear);
            hit.raycastTarget = true;
            UiFactory.Stretch(hit.rectTransform);
            hit.rectTransform.offsetMin = new Vector2(-30f, -40f);
            hit.rectTransform.offsetMax = new Vector2(30f, 40f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.7f, 0.85f, 1f);
            button.colors = colors;
            return button;
        }

        private void BuildToast()
        {
            toast = HudFactory.Label(home, "Toast", font, 24, TextAnchor.MiddleCenter, Color.white);
            toast.raycastTarget = false;
            Center(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, HubTop + 24f), new Vector2(700f, 36f));
            PixelTextEffect.Apply(toast);
            toast.color = WithAlpha(Color.white, 0f);
        }

        private static int SavedHomeClass()
        {
            var id = PlayerPrefs.GetString(HomeClassKey, ClassCatalog.SelectedClassId);
            for (var i = 0; i < ClassCatalog.All.Length; i++)
                if (ClassCatalog.All[i].Id == id && ClassCatalog.All[i].Unlocked)
                    return i;
            return 0;
        }

        /// <summary>Sınıf sahnesinde step kadar ilerler (0: yalnızca gösterir). Açık sınıf seçilir ve kaydedilir.</summary>
        public void ShowHomeClass(int step)
        {
            var count = ClassCatalog.All.Length;
            homeClass = ((homeClass + step) % count + count) % count;
            var option = ClassCatalog.All[homeClass];
            if (step != 0)
            {
                crestSlide = step;
                Core.Audio.SfxPlayer.Play(Core.Audio.SfxId.UiClick);
            }
            if (homeCrest != null)
            {
                homeCrest.sprite = homeClass < classCrests.Length ? classCrests[homeClass] : null;
                homeCrest.color = option.Unlocked ? Color.white : LockedCrest;
                homeLock.gameObject.SetActive(!option.Unlocked);
                homeName.text = option.Name;
                homeRole.text = option.Unlocked ? option.Detail("role") : option.Description;
                crestGlow.color = WithAlpha(Color.Lerp(CrystalViolet, option.Accent, 0.45f), 0.55f);
                pedestalGlow.color = WithAlpha(Color.Lerp(CrystalViolet, option.Accent, 0.3f), 0.8f);
                TintHomeLight(option.Accent);
            }
            if (playButton != null)
            {
                playButton.interactable = option.Unlocked;
                SyncHubShine();
            }
            if (!option.Unlocked)
                return;
            ClassCatalog.Select(option.Id);
            PlayerPrefs.SetString(HomeClassKey, option.Id);
        }

        /// <summary>Seçili sınıfla oyunu, Kamp'ı ya da Demirci'yi açar; kilitli sınıfta arma sallanır.</summary>
        public bool HomeLaunch(ClassSelectFor target)
        {
            if (IsFading)
                return false;
            if (!ClassCatalog.All[homeClass].Unlocked)
            {
                lockedShake = 1f;
                return false;
            }
            if (target != ClassSelectFor.Adventure && !HasCamp)
                return false;
            SelectFor = target;
            PlayerPrefs.Save();
            return ChooseClass(homeClass);
        }

        private void ShowToast(string key)
        {
            if (toast == null)
                return;
            toast.text = Loc.Get(key);
            toastUntil = Time.unscaledTime + BackQuitSeconds;
        }

        /// <summary>Android geri tuşu: ilk basışta uyarı, süresi içinde ikincide çıkış.</summary>
        private void HomeBack()
        {
            if (Time.unscaledTime < backArmedUntil)
            {
                Quit();
                return;
            }
            backArmedUntil = Time.unscaledTime + BackQuitSeconds;
            ShowToast("menu.back_to_quit");
        }

        // Arma süzülür ve sınıf değişince yana kayarak gelir; kaide ve göbek nefes alır, BAŞLA nabız gibi atar.
        private void UpdateHome(float time)
        {
            if (!IsHomeShown)
                return;
            var delta = Time.unscaledDeltaTime;
            crestSlide = Mathf.MoveTowards(crestSlide, 0f, delta * 5f);
            lockedShake = Mathf.MoveTowards(lockedShake, 0f, delta * 2.5f);
            var shake = Mathf.Sin(time * 60f) * 14f * lockedShake;
            // Ritimler ayrı: arma 1,1, hale 0,8, kaide 0,6 hızında (aynı nabız sabit görüntü gibi algılanıyordu).
            crestRect.anchoredPosition = new Vector2(crestSlide * 180f + shake, CrestY + Mathf.Sin(time * 1.1f) * 7f);
            var crestColor = homeCrest.color;
            crestColor.a = 1f - Mathf.Abs(crestSlide) * 0.9f;
            homeCrest.color = crestColor;
            crestGlow.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(time * 0.8f + 0.9f));
            pedestalGlow.rectTransform.localScale = new Vector3(1f + 0.05f * Mathf.Sin(time * 0.6f + 2.1f), 1f, 1f);
            var beat = playButton.interactable ? 0.03f * Mathf.Max(0f, Mathf.Sin(time * 3.2f)) : 0f;
            playRect.localScale = Vector3.one * (1f + beat);
            playGlow.color = WithAlpha(Color.Lerp(CrystalViolet, HubGold, 0.3f),
                playButton.interactable ? 0.38f + 0.14f * Mathf.Sin(time * 3.2f) : 0f);
            UpdateHomeLight(time);
            UpdateRegions(time);

            // Kısa ekranda sınıf sahnesi sığacak kadar küçülür.
            var height = stage.rect.height;
            stageContent.localScale = Vector3.one * (height > 0f && height < StageNeed ? height / StageNeed : 1f);

            if (toast != null)
                toast.color = WithAlpha(Color.white, Mathf.Clamp01((toastUntil - Time.unscaledTime) * 3f));

            if (Application.isPlaying && credits == null && UiInput.BackPressed && !MenuSettings.BlocksBack)
                HomeBack();
        }

        private static Sprite homeGlow;

        /// <summary>
        /// Ana ekranın ışığı: PixelSprites.Glow'dan güçlü (o, menüde hafif parıltı için yalnızca merkezde belirgin).
        /// Altı basamakta söner, merkezde tam dolu; Image.color ile boyanır.
        /// </summary>
        public static Sprite HomeGlow
        {
            get
            {
                if (homeGlow != null)
                    return homeGlow;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size * 0.5f);
                        var step = Mathf.Floor((1f - Mathf.Clamp01(d)) * 6f) / 6f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(step, 1.3f)));
                    }
                }
                texture.Apply();
                return homeGlow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f, 0,
                    SpriteMeshType.FullRect);
            }
        }

        private static void Center(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
