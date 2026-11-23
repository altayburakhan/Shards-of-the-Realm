using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Büyücünün HUD'u "Yıldız Usturlabı": savaşçının Kırık Hilal'inden ayrı tema (gece laciverti, arcane camgöbeği, ay
    /// gümüşü). Ekranın altında açık bir büyü kitabı; ortada usturlap (can küresi deliğinde, Yankı dış halkada saat
    /// yönünde dolar), element çubuğu usturlabın tepesinde yay üstüne gömülü altıgen taşlar, yetenekler sayfalarda
    /// baklava yuvalarda (sol: Büyü, Işınlanma, Z tarifi; sağ: Çevre, R tarifi, İksir). Çizimler PixelLab
    /// (Tools/ui_art/mage_hud_art.py, Resources/Hud/Mage). Sahne yüklenince oyuncu büyücüyse savaşçı gövdesini gizleyip
    /// kendini kurar; sahne kurulumuna dokunmaz (Dungeon da Sandbox da aynı).
    /// </summary>
    public class MageHud : MonoBehaviour
    {
        public const string ArtFolder = "Hud/Mage/";
        public const string BodyName = "MageHudBody";
        /// <summary>Gövde çizimi (panel birimi) ve alt kenarının panelin altına göre yeri (usturlap taşar).</summary>
        public static readonly Vector2 BodySize = new Vector2(560f, 128f);
        public const float BodyBottom = -6f;
        public const float AstrolabeSize = 128f;
        /// <summary>
        /// Telefonda HUD sol üst köşede ve kanatlar gizli: büyü kitabı sayfaları yerine yalnız usturlap (gövdenin ortasındaki
        /// kare) ve element taşları kürenin üstünde ekrandan taşmasın diye sağında (SHA-84).
        /// </summary>
        public const string MobileBodyArt = "mage_hud_astrolabe";
        public const float MobileGemAngle = 90f;

        /// <summary>Yetenek yuvalarının merkezleri (SkillBar sırasıyla: Büyü, Çevre, Işınlanma, Z, R, İksir).</summary>
        public static readonly Vector2[] SlotCenters =
        {
            new Vector2(-94f, 44f), new Vector2(94f, 44f), new Vector2(-152f, 58f),
            new Vector2(-206f, 42f), new Vector2(152f, 58f), new Vector2(206f, 42f),
        };
        public static readonly Vector2 LargeSocket = new Vector2(54f, 54f);
        public static readonly Vector2 SmallSocket = new Vector2(44f, 44f);

        /// <summary>Element taşlarının yayı: usturlap merkezinden yarıçap ve taşlar arası açı.</summary>
        public const float GemRadius = 70f;
        public const float GemStep = 26f;
        public static readonly Vector2 GemSize = new Vector2(30f, 28f);

        /// <summary>Tuş taşlarının büyücü rengi (gümüş taş camgöbeğine çalar).</summary>
        public static readonly Color KeyTint = new Color(0.72f, 0.95f, 1f, 1f);

        private static readonly string[] WarriorParts = { "HudWings", "HudGlyphs" };
        private static readonly string[] WarriorOrbParts = { "GritCrescent", "GritGlow", "Frame" };

        public static Sprite Art(string name) => Resources.Load<Sprite>(ArtFolder + name);

        /// <summary>HUD paneli: PlayerHud'un bulunduğu nesne (yetenek çubuğu ve can küresi onun çocukları).</summary>
        public static RectTransform HudPanelOf(PlayerHud hud) =>
            hud == null ? null : hud.GetComponentInChildren<SkillBar>(true) != null ? (RectTransform)hud.transform : hud.transform.parent as RectTransform;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryAttach();

        /// <summary>Sahnede büyücü ve HUD varsa büyücü gövdesini kurar (zaten kuruluysa dokunmaz).</summary>
        public static MageHud TryAttach()
        {
            var caster = Object.FindAnyObjectByType<MageCasting>();
            var hud = Object.FindAnyObjectByType<PlayerHud>(FindObjectsInactive.Include);
            if (caster == null || !caster.enabled || hud == null)
                return null;
            // PlayerHud HUD panelinin kendisinde durur (HudBuilder: HudPanel).
            var panel = HudPanelOf(hud);
            if (panel == null)
                return null;
            var existing = panel.GetComponentInChildren<MageHud>(true);
            if (existing != null)
                return existing;
            var mobile = Core.PlatformInfo.IsMobile;
            var body = (mobile ? Art(MobileBodyArt) : null) ?? Art("mage_hud_body");
            if (body == null)
                return null;
            var size = mobile && body.name.StartsWith(MobileBodyArt) ? Vector2.one * AstrolabeSize : BodySize;
            var root = HudFactory.Rect(panel, BodyName, new Vector2(0.5f, 0f), new Vector2(0f, BodyBottom), size);
            root.pivot = new Vector2(0.5f, 0f);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            root.SetAsFirstSibling();
            var image = root.gameObject.AddComponent<Image>();
            image.sprite = body;
            image.raycastTarget = false;
            var mageHud = root.gameObject.AddComponent<MageHud>();
            mageHud.Build(panel, hud, caster);
            return mageHud;
        }

        private void Build(RectTransform panel, PlayerHud hud, MageCasting caster)
        {
            // Savaşçı gövdesi ve hilaller gizlenir; can küresinin arka cam, sıvı ve parlaması kalır (usturlabın deliğinde).
            foreach (var name in WarriorParts)
            {
                var part = panel.Find(name);
                if (part != null)
                    part.gameObject.SetActive(false);
            }
            var orb = panel.Find("HealthBar");
            foreach (var name in WarriorOrbParts)
            {
                var part = orb != null ? orb.Find(name) : null;
                if (part != null)
                    part.gameObject.SetActive(false);
            }

            // Yankı halkası: usturlabın dış kanalında saat yönünde dolar; doluyken hale nabız atar.
            var center = new Vector2(0f, -BodyBottom + MageHudLayout.OrbY);
            var glow = Ring("EchoGlow", Art("mage_echo_glow"), center, false);
            var fill = Ring("EchoFill", Art("mage_echo_fill"), center, true);
            hud.BindEchoArt(fill, glow);

            // Element tuşları her zaman görünür (onboarding): taş yayının iki yanında 1-4 mühürleri. Telefonda element
            // düğmeleri zaten var.
            if (!Core.PlatformInfo.IsMobile)
            {
                var label = panel.GetComponentInChildren<Text>(true);
                BuildElementKeys(label != null ? label.font : null);
            }

            var skills = panel.GetComponentInChildren<SkillBar>(true);
            if (skills != null)
            {
                skills.ApplyMageLayout(SlotCenters, LargeSocket, SmallSocket, Art("mage_socket_l"), Art("mage_socket_s"),
                    Art("mage_socket_l_mask"), Art("mage_socket_s_mask"),
                    new[] { Art("mage_icon_cast"), Art("mage_icon_around"), Art("mage_icon_blink"), Art("mage_icon_recipe") },
                    KeyTint, caster);
            }

            RecolorMenuBar();

            var bar = ElementBar.TryAttach();
            if (bar != null && skills != null)
                bar.UseArc(new Vector2(0f, MageHudLayout.OrbY), GemRadius, GemStep, Art("mage_gem"), GemSize,
                    skills.SlotRect(SkillBar.Special), skills.SlotRect(SkillBar.ShieldSpecial),
                    Core.PlatformInfo.IsMobile ? MobileGemAngle : 0f);
        }

        /// <summary>Element mühürleri: tuş numarası ve elementi (panel birimi, panelin alt ortasından).</summary>
        public static readonly (MagicElement element, string key, Vector2 position)[] ElementKeys =
        {
            (MagicElement.Fire, "1", new Vector2(-84f, 92f)), (MagicElement.Water, "2", new Vector2(-62f, 106f)),
            (MagicElement.Lightning, "3", new Vector2(62f, 106f)), (MagicElement.Earth, "4", new Vector2(84f, 92f)),
        };
        public const float ElementKeySize = 20f;

        private static string KeyIdOf(MagicElement element) =>
            Gameplay.Player.KeyBindings.ElementIds[Mathf.Clamp((int)element, 0, Gameplay.Player.KeyBindings.ElementIds.Length - 1)];

        private void BuildElementKeys(Font font)
        {
            var root = HudFactory.Rect(transform, "ElementKeys", new Vector2(0.5f, 0f), new Vector2(0f, -BodyBottom), Vector2.zero);
            foreach (var (element, key, position) in ElementKeys)
            {
                var seal = HudFactory.Rect(root, "Key_" + element, new Vector2(0.5f, 0.5f), position, Vector2.one * ElementKeySize);
                seal.pivot = new Vector2(0.5f, 0.5f);
                var gem = Art("mage_gem");
                if (gem != null)
                {
                    var back = HudFactory.Fill(seal, "Back", Color.white);
                    back.sprite = gem;
                    back.raycastTarget = false;
                }
                var icon = HudFactory.Icon(seal, "Icon", MageCasting.ElementIcon(element), Vector2.one * (ElementKeySize - 2f));
                icon.raycastTarget = false;
                if (font == null)
                    continue;
                var text = HudFactory.Label(seal, "Number", font, 8, TextAnchor.MiddleCenter, SkillBar.MageKeyText);
                PixelTextEffect.Apply(text).OutlineColor = new Color(0.02f, 0.03f, 0.08f, 1f);
                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(12f, 10f);
                rect.anchoredPosition = new Vector2(0f, -4f);
                // Tuş ayarlardan değişebilir: skillbar.key.<element> = [[fire]] ...
                LocalizedText.Set(text, "skillbar.key." + KeyIdOf(element));
                text.raycastTarget = false;
            }
        }

        /// <summary>Sağ alttaki menü kanadı ve düğmeleri büyücü renklerinde (mage_hud_art.py menu: mor tonlar laciverte).</summary>
        private static void RecolorMenuBar()
        {
            var menu = Object.FindAnyObjectByType<GameMenu>(FindObjectsInactive.Include);
            if (menu == null)
                return;
            var wing = Art("mage_menu_wing");
            var socket = Art("mage_menu_socket");
            foreach (var t in menu.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "MenuBar")
                    continue;
                foreach (Transform child in t)
                {
                    var target = child.name == "Background" ? child : child.Find("Background");
                    if (target == null || !target.TryGetComponent(out Image image))
                        continue;
                    var sprite = child.name == "Background" ? wing : socket;
                    if (sprite != null)
                        image.sprite = sprite;
                }
            }
        }

        /// <summary>Usturlap merkezinde kare halka katmanı (gövdenin çocuğu: gövdeyle birlikte çizilir).</summary>
        private Image Ring(string name, Sprite sprite, Vector2 center, bool radial)
        {
            var rect = HudFactory.Rect(transform, name, new Vector2(0.5f, 0f), center, Vector2.one * AstrolabeSize);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            if (radial)
            {
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = 0f;
            }
            return image;
        }
    }

    /// <summary>Büyücü HUD'unun ortak ölçüleri (panel birimi, panelin alt ortasından).</summary>
    public static class MageHudLayout
    {
        /// <summary>Usturlap ve can küresinin merkezi (savaşçının can küresiyle aynı yükseklik).</summary>
        public const float OrbY = 58f;
    }
}
