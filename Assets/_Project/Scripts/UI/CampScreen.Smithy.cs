using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Demirci (SHA-103): tam ekran demirhane sahnesi. Arka plan elle çizilmiş bir ocak; sahnede üç istasyon var:
    /// solda Eritme Potası (saklanan eşyalar), ortada Örs (Atölye), sağda Malzeme Rafı (ortak envanter). Alttaki üç levhayla
    /// istasyon seçilir; arka plan o istasyona doğru kayar, panel karşı tarafta açılır. Ocaktan köz yükselir; dövünce ve
    /// eritince kıvılcım saçılır. Kampta sağ üstteki [Demirci] açar; ana menüdeki [Demirci] Kamp sahnesini bu ekran açık
    /// yükler (OpenSmithyOnLoad), o zaman kapatınca ana menüye dönülür.
    /// </summary>
    public partial class CampScreen
    {
        public enum SmithyTab
        {
            Materials,
            Items,
            Workshop,
        }

        /// <summary>Ana menü bir sonraki Kamp açılışında Demirci'yi açtırır (bir kez okunur).</summary>
        public static bool OpenSmithyOnLoad { get; set; }

        public const string SmithyResources = "Smithy/";

        // Arka plan ekranı her yönde bu kadar taşar; istasyon değişince taşan kısım kadar kayar.
        private const float BackdropOverscan = 1.2f;
        // Arka plan bu kadar yukarı kayar: örs, altındaki [Döv] düğmesinin üstünde kalsın.
        private const float BackdropLift = 64f;
        private const float PanSpeed = 5f;
        // Arka plan çiziminde (0..1, sol alt köşeden) istasyonların ve ocak ağzının yeri.
        private static readonly Vector2 CrucibleSpot = new Vector2(0.15f, 0.4f);
        private static readonly Vector2 AnvilSpot = new Vector2(0.51f, 0.33f);
        private static readonly Vector2 ShelfSpot = new Vector2(0.9f, 0.45f);
        private static readonly Vector2 ForgeMouth = new Vector2(0.565f, 0.5f);
        /// <summary>Panelin dilimli çerçevesi: çizimin 1 pikseli 1 birim (çizim ince ayrıntılı, 2'de çok kalın).</summary>
        private const float PanelPixelScale = 1f;

        private const float PanelTop = -96f;
        private const float PanelBottom = 92f;
        private const float StationPlaqueWidth = 230f;
        private const float StationPlaqueGap = 22f;
        private const int EmberCount = 26;
        private const float ShakeSeconds = 0.22f;

        public static readonly Color SmithyInk = new Color(0.9f, 0.86f, 0.78f);
        public static readonly Color SmithyMuted = new Color(0.6f, 0.56f, 0.5f);
        public static readonly Color EmberColor = new Color(1f, 0.55f, 0.18f);
        private static readonly Color PlaqueIdle = new Color(0.62f, 0.58f, 0.52f);

        private GameObject smithy;
        private RectTransform smithyRoot;
        private RectTransform smithyStage;
        private RectTransform backdrop;
        private RectTransform fxLayer;
        private Text smithyTitle;
        private Text smithyHint;
        private Text smithyBank;
        private Text backLabel;
        private Sprite smithyPanel;
        private Sprite smithyBackground;
        private Sprite glowSprite;
        private SmithyTab station = SmithyTab.Workshop;
        // İstasyon geçişi: eski panel kameranın tersine kayıp söner, yenisi öbür yandan kayarak girer.
        private const float SwapSeconds = 0.5f;
        private const float SwapDistance = 460f;
        private RectTransform swapOut;
        private RectTransform swapIn;
        private float swapAt = -10f;
        private float swapDirection;
        private bool closeSmithyToMenu;
        private float shakeUntil = -1f;
        private readonly Dictionary<SmithyTab, (RectTransform panel, Text label)> stations =
            new Dictionary<SmithyTab, (RectTransform, Text)>();
        private readonly List<Spark> sparks = new List<Spark>();
        private readonly List<Spark> embers = new List<Spark>();

        private class Spark
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Gravity;
            public float Born;
            public float Life;
            public Color Color;
        }

        public bool IsSmithyOpen => smithy != null && smithy.activeSelf;
        public SmithyTab? OpenSmithyTab => IsSmithyOpen ? station : (SmithyTab?)null;
        public bool IsMaterialsOpen => OpenSmithyTab == SmithyTab.Materials;
        public bool IsItemsOpen => OpenSmithyTab == SmithyTab.Items;
        public bool IsWorkshopOpen => OpenSmithyTab == SmithyTab.Workshop;

        private static string StationLabel(SmithyTab tab) => tab switch
        {
            SmithyTab.Materials => Loc.Get("smithy.shelf"),
            SmithyTab.Items => Loc.Get("smithy.crucible"),
            _ => Loc.Get("smithy.anvil"),
        };

        private static string StationHint(SmithyTab tab) => tab switch
        {
            SmithyTab.Materials => Loc.Get("camp.materials_hint"),
            SmithyTab.Items => Loc.Get("camp.items_hint"),
            _ => Loc.Format("camp.workshop_hint", CraftedGear.LevelsPerTier),
        };

        // Arka planda istasyonun durduğu nokta: arka plan bu noktayı ekranın neresine getirsin (x, ekran genişliğinin
        // oranı). Örs ortada; pota ve raf kendi panellerinin karşısında, ekranın üçte birinde.
        private static Vector2 StationSpot(SmithyTab tab) => tab switch
        {
            SmithyTab.Materials => ShelfSpot,
            SmithyTab.Items => CrucibleSpot,
            _ => AnvilSpot,
        };

        // İstasyonun ekranda duracağı x (merkezden): panelin bıraktığı boşluğun ortası.
        private static float StationScreenOffset(SmithyTab tab) => tab switch
        {
            SmithyTab.Materials => (ShelfPanelWidth + 24f) * 0.5f,
            SmithyTab.Items => -(CruciblePanelWidth + 24f) * 0.5f,
            _ => WorkshopColumnX,
        };

        /// <summary>Kampta sağ üstte, kasanın altında tek [Demirci] düğmesi.</summary>
        private void BuildSmithyButton(RectTransform root)
        {
            var open = MenuWidgets.FramedButton(root, "Smithy", Loc.Get("camp.smithy"), font, 16, frame, null, PixelScale,
                Vector2.one, new Vector2(-24f, -68f), new Vector2(170f, 38f));
            ((RectTransform)open.transform).pivot = Vector2.one;
            open.onClick.AddListener(() => OpenSmithy(SmithyTab.Workshop));
        }

        private void BuildSmithy(RectTransform root)
        {
            smithyBackground = Resources.Load<Sprite>(SmithyResources + "forge_background");
            smithyPanel = Resources.Load<Sprite>(SmithyResources + "smithy_panel");
            glowSprite = PixelGlow();

            smithyRoot = HudFactory.Rect(root, "Smithy", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(smithyRoot);
            smithy = smithyRoot.gameObject;
            // Arkadaki kamp düğmelerine tıklanmasın.
            HudFactory.Fill(smithyRoot, "Blocker", Color.black).raycastTarget = true;

            // Sallanma bütün sahneyi oynatır; arka plan da içinde.
            smithyStage = HudFactory.Rect(smithyRoot, "Stage", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(smithyStage);
            backdrop = HudFactory.Rect(smithyStage, "Backdrop", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1460f, 821f));
            var back = backdrop.gameObject.AddComponent<Image>();
            back.sprite = smithyBackground;
            back.color = smithyBackground != null ? Color.white : new Color(0.08f, 0.05f, 0.05f);
            back.raycastTarget = false;
            BuildEmbers();

            // Üst kenar ve alt kenar kararır: başlık ve levhalar sahnenin üstünde okunsun.
            var topShade = HudFactory.Fill(smithyStage, "TopShade", new Color(0f, 0f, 0f, 0.55f));
            Place(topShade.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 84f));
            topShade.rectTransform.pivot = new Vector2(0.5f, 1f);
            var bottomShade = HudFactory.Fill(smithyStage, "BottomShade", new Color(0f, 0f, 0f, 0.5f));
            Place(bottomShade.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 80f));
            bottomShade.rectTransform.pivot = new Vector2(0.5f, 0f);

            smithyTitle = HudFactory.Label(smithyStage, "Title", font, 28, TextAnchor.MiddleCenter, GoldText);
            Place(smithyTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(800f, 36f));
            smithyHint = HudFactory.Label(smithyStage, "Hint", font, DetailFontSize, TextAnchor.MiddleCenter, SmithyInk);
            smithyHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(smithyHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(1040f, 20f));

            var close = MenuWidgets.FramedButton(smithyStage, "Close", Loc.Get("common.back"), font, 16, frame, null, PixelScale,
                new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(170f, 40f));
            ((RectTransform)close.transform).pivot = new Vector2(0f, 1f);
            close.onClick.AddListener(CloseSmithy);
            backLabel = close.GetComponentInChildren<Text>();

            var bank = HudFactory.Rect(smithyStage, "Bank", Vector2.one, new Vector2(-24f, -22f), new Vector2(150f, 40f));
            bank.pivot = Vector2.one;
            if (frame != null)
                HudFactory.Sliced(bank, "Frame", frame, false, PixelScale);
            var coinIcon = HudFactory.Icon(bank, "Coin", coin, new Vector2(18f, 18f));
            Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(18f, 18f));
            smithyBank = HudFactory.Label(bank, "Amount", font, 16, TextAnchor.MiddleRight, GoldText);
            Place(smithyBank.rectTransform, new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(100f, 30f));

            BuildWorkshop(smithyStage);
            BuildItems(smithyStage);
            BuildMaterials(smithyStage);
            BuildStationPlaques(smithyStage);

            fxLayer = HudFactory.Rect(smithyRoot, "Fx", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(fxLayer);
            smithy.SetActive(false);
        }

        /// <summary>Alt kenarda üç levha, sahnedeki sırayla: Pota, Örs, Raf. Seçili olan altın yazılı ve parlak.</summary>
        private void BuildStationPlaques(RectTransform parent)
        {
            var order = new[] { SmithyTab.Items, SmithyTab.Workshop, SmithyTab.Materials };
            for (var i = 0; i < order.Length; i++)
            {
                var tab = order[i];
                var x = (i - 1) * (StationPlaqueWidth + StationPlaqueGap);
                var button = MenuWidgets.FramedButton(parent, "Station" + tab, StationLabel(tab), font, 18, frame, null, PixelScale,
                    new Vector2(0.5f, 0f), new Vector2(x, 38f), new Vector2(StationPlaqueWidth, 46f));
                button.onClick.AddListener(() => OpenSmithy(tab));
                stations[tab] = ((RectTransform)button.transform, button.GetComponentInChildren<Text>());
            }
        }

        /// <summary>Çerçeveli koyu panel (demir çerçeve; yoksa kampın çerçevesi).</summary>
        private RectTransform SmithyPanel(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = HudFactory.Rect(parent, name, anchor, position, size);
            rect.pivot = anchor;
            if (smithyPanel != null)
            {
                HudFactory.Sliced(rect, "Frame", smithyPanel, false, PanelPixelScale).raycastTarget = true;
                return rect;
            }
            HudFactory.Fill(rect, "Dim", new Color(0.05f, 0.04f, 0.04f, 0.9f), 6f).raycastTarget = true;
            if (frame != null)
                HudFactory.Sliced(rect, "Frame", frame, false, PixelScale);
            return rect;
        }

        private static Vector2 PanelCenterOffset => new Vector2(0f, (PanelTop + PanelBottom) * 0.5f);

        public void OpenSmithy(SmithyTab tab)
        {
            data ??= ProgressStore.LoadSettled();
            var wasOpen = IsSmithyOpen;
            smithy.SetActive(true);
            smithy.transform.SetAsLastSibling();
            if (fade != null)
                fade.transform.SetAsLastSibling();
            backLabel.text = Loc.Get(closeSmithyToMenu ? "smithy.back_menu" : "smithy.back_camp");
            smithyTitle.text = Loc.Get("camp.smithy") + " · " + StationLabel(tab);
            smithyHint.text = StationHint(tab);
            foreach (var pair in stations)
            {
                var active = pair.Key == tab;
                pair.Value.label.color = active ? GoldText : PlaqueIdle;
                pair.Value.panel.localScale = Vector3.one * (active ? 1.06f : 1f);
            }
            var previous = station;
            station = tab;
            SwapStation(wasOpen ? previous : tab, tab);
            switch (tab)
            {
                case SmithyTab.Materials:
                    OpenMaterials();
                    break;
                case SmithyTab.Items:
                    OpenItems();
                    break;
                default:
                    OpenWorkshop();
                    break;
            }
            RefreshSmithyBank();
            if (!wasOpen)
                SnapBackdrop();
            else
                SfxPlayer.Play(SfxId.UiClick);
        }

        /// <summary>Demirci'yi kapatır; ana menüden açıldıysa menüye döner.</summary>
        public void CloseSmithy()
        {
            if (closeSmithyToMenu)
            {
                Back();
                return;
            }
            ClearSparks();
            FinishSwap();
            smithy.SetActive(false);
            Refresh();
        }

        private RectTransform StationArea(SmithyTab tab) => (RectTransform)(tab switch
        {
            SmithyTab.Materials => materialsPanel,
            SmithyTab.Items => itemsPanel,
            _ => workshopPanel,
        }).transform;

        // Sahnedeki sıra: Pota (solda), Örs, Raf (sağda).
        private static int StationOrder(SmithyTab tab) => tab switch
        {
            SmithyTab.Items => 0,
            SmithyTab.Workshop => 1,
            _ => 2,
        };

        /// <summary>
        /// Paneli değiştirir. Aynı istasyonsa (ya da Demirci yeni açıldıysa) hemen; değilse kayarak: kamera sola (Pota'ya)
        /// gidiyorsa sahne sağa akar, eski panel sağa çıkar, yenisi soldan girer; sağa gidiyorsa tersi.
        /// </summary>
        private void SwapStation(SmithyTab from, SmithyTab to)
        {
            FinishSwap();
            foreach (var tab in new[] { SmithyTab.Items, SmithyTab.Workshop, SmithyTab.Materials })
            {
                var area = StationArea(tab);
                area.gameObject.SetActive(tab == to || tab == from);
                area.anchoredPosition = Vector2.zero;
                SetAreaAlpha(area, 1f, tab == to);
            }
            if (from == to)
                return;
            swapOut = StationArea(from);
            swapIn = StationArea(to);
            swapDirection = StationOrder(to) < StationOrder(from) ? 1f : -1f;
            swapAt = Time.unscaledTime;
            SetAreaAlpha(swapOut, 1f, false);
            SetAreaAlpha(swapIn, 0f, true);
            swapIn.anchoredPosition = new Vector2(-swapDirection * SwapDistance, 0f);
        }

        private void UpdateSwap()
        {
            if (swapIn == null)
                return;
            // Kademeli: eski panel ilk %60'ta çıkar, yenisi %30'dan sonra girer (ortada az üst üste biner).
            var t = Mathf.Clamp01((Time.unscaledTime - swapAt) / SwapSeconds);
            var outT = Mathf.Clamp01(t / 0.6f);
            var inT = Mathf.Clamp01((t - 0.3f) / 0.7f);
            swapOut.anchoredPosition = new Vector2(swapDirection * SwapDistance * outT * outT, 0f);
            SetAreaAlpha(swapOut, 1f - outT, false);
            var ease = 1f - (1f - inT) * (1f - inT) * (1f - inT);
            swapIn.anchoredPosition = new Vector2(-swapDirection * SwapDistance * (1f - ease), 0f);
            SetAreaAlpha(swapIn, ease, true);
            if (t >= 1f)
                FinishSwap();
        }

        private void FinishSwap()
        {
            if (swapIn == null)
                return;
            swapOut.gameObject.SetActive(false);
            swapOut.anchoredPosition = Vector2.zero;
            SetAreaAlpha(swapOut, 1f, true);
            swapIn.anchoredPosition = Vector2.zero;
            SetAreaAlpha(swapIn, 1f, true);
            swapOut = swapIn = null;
        }

        /// <summary>Panelin saydamlığı; çıkan panel tıklanmaz.</summary>
        private static void SetAreaAlpha(RectTransform area, float alpha, bool interactive)
        {
            // Unity'nin "sahte null"u ?? ile yakalanmaz; açık karşılaştırma.
            var group = area.GetComponent<CanvasGroup>();
            if (group == null)
                group = area.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;
            group.blocksRaycasts = interactive;
            group.interactable = interactive;
        }

        private void RefreshSmithyBank()
        {
            if (smithyBank != null && data != null)
                smithyBank.text = data.bank.ToString();
        }

        /// <summary>Awake sonunda: ana menüden Demirci istendiyse açar.</summary>
        private void OpenSmithyIfRequested()
        {
            if (!OpenSmithyOnLoad)
                return;
            OpenSmithyOnLoad = false;
            closeSmithyToMenu = true;
            OpenSmithy(SmithyTab.Workshop);
        }

        // ---- Arka plan, köz, kıvılcım ----

        private Vector2 BackdropSize()
        {
            var w = smithyRoot.rect.width > 1f ? smithyRoot.rect.width : 1280f;
            var h = smithyRoot.rect.height > 1f ? smithyRoot.rect.height : 720f;
            var aspect = smithyBackground != null ? smithyBackground.rect.width / smithyBackground.rect.height : 16f / 9f;
            var width = Mathf.Max(w, h * aspect) * BackdropOverscan;
            return new Vector2(width, width / aspect);
        }

        private Vector2 BackdropTarget(Vector2 size)
        {
            var w = smithyRoot.rect.width > 1f ? smithyRoot.rect.width : 1280f;
            var spot = StationSpot(station);
            // İstasyonun noktası panelin bıraktığı boşluğa gelsin; arka plan ekranın dışına taşmasın.
            var x = StationScreenOffset(station) - (spot.x - 0.5f) * size.x;
            var limit = Mathf.Max(0f, (size.x - w) * 0.5f);
            var h = smithyRoot.rect.height > 1f ? smithyRoot.rect.height : 720f;
            var lift = Mathf.Min(BackdropLift, Mathf.Max(0f, (size.y - h) * 0.5f));
            return new Vector2(Mathf.Clamp(x, -limit, limit), lift);
        }

        private void SnapBackdrop()
        {
            var size = BackdropSize();
            backdrop.sizeDelta = size;
            backdrop.anchoredPosition = BackdropTarget(size);
        }

        /// <summary>Arka planda (0..1) bir noktanın sahnedeki (smithyStage merkezli) yeri.</summary>
        private Vector2 BackdropPoint(Vector2 spot) =>
            backdrop.anchoredPosition + new Vector2((spot.x - 0.5f) * backdrop.sizeDelta.x, (spot.y - 0.5f) * backdrop.sizeDelta.y);

        private void UpdateSmithy()
        {
            if (!IsSmithyOpen)
                return;
            var size = BackdropSize();
            backdrop.sizeDelta = size;
            var k = 1f - Mathf.Exp(-PanSpeed * Time.unscaledDeltaTime);
            backdrop.anchoredPosition = Vector2.Lerp(backdrop.anchoredPosition, BackdropTarget(size), k);

            var shaking = Time.unscaledTime < shakeUntil;
            smithyStage.anchoredPosition = shaking
                ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 6f * ((shakeUntil - Time.unscaledTime) / ShakeSeconds)
                : Vector2.zero;

            UpdateEmbers();
            UpdateSparks();
            UpdateSwap();
            UpdateWorkshopShowcase();
            UpdateCrucibleShowcase();

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && (confirm == null || !confirm.activeSelf))
                CloseSmithy();
        }

        private void BuildEmbers()
        {
            for (var i = 0; i < EmberCount; i++)
            {
                var ember = NewSpark(backdrop, EmberColor, 4f);
                ember.Born = -Random.value * 4f;
                ember.Life = Random.Range(2.5f, 4.5f);
                embers.Add(ember);
            }
        }

        // Közler ocağın ağzından yükselir, salınır, söner; sönen yeniden doğar.
        private void UpdateEmbers()
        {
            var now = Time.unscaledTime;
            var size = backdrop.sizeDelta;
            var mouth = new Vector2((ForgeMouth.x - 0.5f) * size.x, (ForgeMouth.y - 0.5f) * size.y);
            foreach (var ember in embers)
            {
                var t = (now - ember.Born) / ember.Life;
                if (t >= 1f || t < 0f && ember.Born > now)
                {
                    if (t >= 1f)
                    {
                        ember.Born = now;
                        ember.Life = Random.Range(2.5f, 4.5f);
                        ember.Velocity = new Vector2(Random.Range(-60f, 60f), Random.Range(40f, 90f));
                    }
                    ember.Image.enabled = false;
                    continue;
                }
                if (t < 0f)
                {
                    ember.Image.enabled = false;
                    continue;
                }
                ember.Image.enabled = true;
                var age = now - ember.Born;
                var sway = Mathf.Sin(age * 2.3f + ember.Life * 7f) * 14f;
                ember.Rect.anchoredPosition = mouth + new Vector2(ember.Velocity.x * age * 0.4f + sway, ember.Velocity.y * age);
                var c = Color.Lerp(new Color(1f, 0.85f, 0.4f), EmberColor, t);
                ember.Image.color = new Color(c.r, c.g, c.b, (1f - t) * 0.9f);
            }
        }

        /// <summary>at noktasından (sahne koordinatı) kıvılcım saçar; ağır olanlar yere düşer.</summary>
        private void Burst(Vector2 at, Color color, int count, float speed = 340f)
        {
            for (var i = 0; i < count; i++)
            {
                var spark = NewSpark(fxLayer, color, Random.value < 0.3f ? 6f : 4f);
                spark.Rect.anchoredPosition = at;
                var angle = Random.Range(15f, 165f) * Mathf.Deg2Rad;
                spark.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.35f, 1f) * speed;
                spark.Gravity = 700f;
                spark.Born = Time.unscaledTime;
                spark.Life = Random.Range(0.45f, 0.9f);
                sparks.Add(spark);
            }
        }

        private void Shake() => shakeUntil = Time.unscaledTime + ShakeSeconds;

        private void UpdateSparks()
        {
            var now = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime;
            for (var i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i];
                var t = (now - spark.Born) / spark.Life;
                if (t >= 1f)
                {
                    Destroy(spark.Rect.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                spark.Velocity += Vector2.down * spark.Gravity * dt;
                spark.Rect.anchoredPosition += spark.Velocity * dt;
                var c = Color.Lerp(Color.white, spark.Color, Mathf.Clamp01(t * 3f));
                spark.Image.color = new Color(c.r, c.g, c.b, 1f - t * t);
            }
        }

        private void ClearSparks()
        {
            foreach (var spark in sparks)
                if (spark.Rect != null)
                    Destroy(spark.Rect.gameObject);
            sparks.Clear();
        }

        private static Spark NewSpark(RectTransform parent, Color color, float size)
        {
            var image = HudFactory.Fill(parent, "Spark", color);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * size;
            image.raycastTarget = false;
            return new Spark { Rect = rect, Image = image, Color = color };
        }

        /// <summary>
        /// Basamaklı (piksel üslubunda) yuvarlak parıltı: merkezde dolu, dışa doğru dört halkada söner. Tier rengine
        /// boyanır.
        /// </summary>
        private static Sprite PixelGlow()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size * 0.5f);
                    var step = Mathf.Floor((1f - Mathf.Clamp01(d)) * 5f) / 5f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, step * step * 0.8f));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }

        /// <summary>Piksel üslubunda ince halka (seviye atlama dalgası): 3 piksel kalın, dışa doğru yumuşamadan.</summary>
        private static Sprite PixelRing()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    var on = d <= size * 0.5f - 1f && d >= size * 0.5f - 4f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, on ? 1f : 0f));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }

        /// <summary>Malzemenin simgesi ve yanında "sahip/gerek" yazısı olan maliyet satırı.</summary>
        private Text CostRow(RectTransform parent, string name, Vector2 position, out Image icon)
        {
            icon = HudFactory.Icon(parent, name + "Icon", null, new Vector2(26f, 26f));
            Place(icon.rectTransform, new Vector2(0f, 1f), position, new Vector2(26f, 26f));
            var label = HudFactory.Label(parent, name, font, DetailFontSize, TextAnchor.MiddleLeft, SmithyInk);
            label.supportRichText = true;
            Place(label.rectTransform, new Vector2(0f, 1f), position + new Vector2(34f, -13f), new Vector2(320f, 22f));
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            return label;
        }

        private static Color TierColor(EquipmentTier tier) => EquipmentTiers.ColorOf(tier);
    }
}
