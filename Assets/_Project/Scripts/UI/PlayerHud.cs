using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyuncunun canını gösterir (HUD'un ortasındaki küre): kan kırmızısı sıvı alttan dolar, altındaki levhada "Can 80/100".
    /// Geçici kalkan puanı varsa (Hiçlik takımı, Kalkan Darbesi) yanında "+6" yazar. Oyuncuda Gerilim (PlayerGrit) varsa
    /// küreyi saran iki hilal alttan dolar: darbeye yetecek kadar dolunca parlak, yetmiyorsa soluk; Gerilim yetmeden darbe
    /// istenince bir an kırmızı yanar. Kanatlardaki glif ve kristal ışığı da Gerilim'le güçlenir. Kalkan Darbesi
    /// vurulabilir olunca hilallerin dışı ve kalkan yuvasının çevresi nabız gibi yanar, kalkan yuvasında "+ Sol Tık" taşı
    /// belirir (blok + saldırı = darbe). Fare hilallerin üstüne gelince Gerilim'in açıklaması açılır.
    /// </summary>
    public class PlayerHud : MonoBehaviour, IHudTipSource
    {
        [SerializeField] private Health target;
        [SerializeField] private Text healthLabel;
        [Tooltip("Can çubuğunun dolan kısmı (boşsa yalnızca yazı).")]
        [SerializeField] private RectTransform fill;
        private Gameplay.Equipment.EquipmentEffects effects;
        // Mana Kalkanı bölüm başında eklenir (HUD bağlandıktan sonra olabilir): bulunana dek aranır.
        private Gameplay.Player.MageWard wardCache;
        private Gameplay.Player.MageWard ward =>
            wardCache != null ? wardCache : target != null ? wardCache = target.GetComponent<Gameplay.Player.MageWard>() : null;
        private int shownShield = -1;
        private Gameplay.Player.PlayerGrit grit;
        private Gameplay.Player.MageEcho echo;
        /// <summary>Yankı hilalleri: dolarken açık mavi, doluyken nabız gibi parlar.</summary>
        public static readonly Color EchoLow = new Color(0.4f, 0.55f, 0.9f, 1f);
        public static readonly Color EchoFull = new Color(0.62f, 0.85f, 1f, 1f);
        private Gameplay.Player.ShieldBash bash;
        [Tooltip("Gerilim kristalinin dolan maskesi (Filled; boşsa can çubuğunun altında ince şerit kurulur).")]
        [SerializeField] private Image gritFill;
        [Tooltip("Kanatlardaki glif ve kristal ışığı katmanı (saydamlığı Gerilim'e bağlı).")]
        [SerializeField] private Image glyphLayer;
        private float gritFlash;
        [Tooltip("Hilallerin dış halesi (Kalkan Darbesi hazırken yanar).")]
        [SerializeField] private Image gritGlow;
        [Tooltip("Kalkan yuvasının çevresindeki halka (Kalkan Darbesi hazırken yanar).")]
        [SerializeField] private Image bashGlow;
        [Tooltip("Kalkan yuvasındaki \"+ Sol Tık\" taşı (Kalkan Darbesi hazırken görünür).")]
        [SerializeField] private RectTransform bashCue;

        /// <summary>Nabzın hızı (radyan/sn) ve hazır ışıklarının en düşük/en yüksek saydamlığı.</summary>
        public const float PulseSpeed = 5f;
        public const float GlowMinAlpha = 0.35f;
        public const float GlowMaxAlpha = 0.9f;
        /// <summary>"+ Sol Tık" taşının büyüklüğü (HUD küçük olduğu için yuvanın tuşundan iri).</summary>
        public const float CueScale = 1.4f;

        // Kristal teması: darbeye yetince parlak lavanta-mor, yetmezken soluk çivit.
        public static readonly Color GritReady = new Color(0.74f, 0.6f, 0.95f, 1f);
        public static readonly Color GritLow = new Color(0.47f, 0.38f, 0.7f, 1f);
        public static readonly Color GritDenied = new Color(1f, 0.25f, 0.2f, 1f);
        /// <summary>Gerilim çubuğunun kalınlığı (HUD birimi).</summary>
        public const float GritHeight = 4f;

        /// <summary>Gerilim boşken glif ışığının saydamlığı (soluk nefes) ve doluyken ulaştığı üst sınır.</summary>
        public const float GlyphIdleAlpha = 0.1f;
        public const float GlyphFullAlpha = 0.85f;

        /// <summary>Glif ışığının saydamlığı: Gerilim'le artar, üstüne hafif bir nefes biner.</summary>
        public static float GlyphAlpha(float gritFraction, float time) =>
            Mathf.Lerp(GlyphIdleAlpha, GlyphFullAlpha, Mathf.Clamp01(gritFraction)) + 0.05f * Mathf.Sin(time * 2f);

        /// <summary>Gerilim çubuğunun dolu oranı (0..1; çubuk yoksa 0).</summary>
        public float GritFraction => gritFill == null ? 0f : gritFill.type == Image.Type.Filled ? gritFill.fillAmount : gritFill.rectTransform.anchorMax.x;

        public string HealthText => healthLabel != null ? healthLabel.text : string.Empty;
        public bool HasBar => fill != null;
        /// <summary>Çubuğun dolu oranı (0..1).</summary>
        public float BarFraction => fill == null ? 0f :
            fill.TryGetComponent(out Image image) && image.type == Image.Type.Filled ? image.fillAmount : fill.anchorMax.x;

        public static string FormatHealth(int current, int max, int shield = 0) =>
            shield > 0
                ? Core.Localization.Loc.Format("hud.health_shield", current, max, shield)
                : Core.Localization.Loc.Format("hud.health", current, max);

        /// <summary>Kalkan Darbesi vurulabilir mi: elde kalkan var, Gerilim yetiyor ve bekleme bitti.</summary>
        public static bool BashReady(float grit, float minGrit, bool available, float cooldownRemaining) =>
            available && grit > 0f && grit >= minGrit && cooldownRemaining <= 0f;

        /// <summary>0..1 arası nabız (hazır ışıkları).</summary>
        public static float Pulse(float time) => 0.5f + 0.5f * Mathf.Sin(time * PulseSpeed);

        /// <summary>Şu an Kalkan Darbesi hazır mı (HUD'un gösterdiği).</summary>
        public bool IsBashReady => grit != null && bash != null &&
                                   BashReady(grit.Current, bash.MinGrit, bash.IsAvailable, bash.CooldownRemaining);

        /// <summary>"+ Sol Tık" taşı görünüyor mu.</summary>
        public bool IsBashCueShown => bashCue != null && bashCue.gameObject.activeSelf;

        /// <summary>Kalkan Darbesi hazır ışıklarını bağlar (HUD kurulumu).</summary>
        public void BindBashCue(Image crescentGlow, Image socketGlow, RectTransform cue)
        {
            gritGlow = crescentGlow;
            bashGlow = socketGlow;
            bashCue = cue;
            RefreshBashCue(Time.unscaledTime);
        }

        /// <summary>Hilallerin açıklaması: Gerilim nasıl dolar, nasıl harcanır ve şu anki değerler.</summary>
        public string TipFor(int index)
        {
            if (Echo != null)
            {
                var echoBody = "<color=#9fd0ff>" + Core.Localization.Loc.Get("hud.echo.class") + "</color>\n" +
                    Core.Localization.Loc.Format("hud.echo.tip", Core.Localization.Loc.Number(Gameplay.Player.MageEcho.GhostSeconds)) +
                    "\n" + Core.Localization.Loc.Format("hud.echo.values", Core.Localization.Loc.Number(Mathf.Floor(echo.Current)),
                        Core.Localization.Loc.Number(Gameplay.Player.MageEcho.Max));
                return HudTooltip.Format(Core.Localization.Loc.Get("hud.echo.name"), echoBody);
            }
            if (grit == null)
                return string.Empty;
            var body = "<color=#c8b0ff>" + Core.Localization.Loc.Get("hud.grit.class") + "</color>\n" +
                       Core.Localization.Loc.Format("hud.grit.tip", Core.Localization.Loc.Number(grit.PerfectMultiplier),
                Core.Localization.Loc.Number(bash != null ? bash.MinGrit : 0f));
            if (bash != null)
                body += "\n" + Core.Localization.Loc.Format("skillbar.grit.values", Core.Localization.Loc.Number(Mathf.Floor(grit.Current)),
                    Core.Localization.Loc.Number(Mathf.Floor(grit.Max)), Core.Localization.Loc.Number(bash.DamageFor(grit.Current)));
            return HudTooltip.Format(Core.Localization.Loc.Get("hud.grit.name"), body);
        }

        /// <summary>Gerilim kristalinin dolumunu bağlar (HUD kurulumu; Filled görsel).</summary>
        public void BindGrit(Image crystalFill, Image glyphs = null)
        {
            gritFill = crystalFill;
            glyphLayer = glyphs;
        }

        /// <summary>
        /// Büyücü HUD'u (MageHud): Yankı hilaller yerine usturlabın halkasında dolar. Halkanın kendi renkleri var, boyanmaz;
        /// doluyken parlar ve hale nabız atar. Glif katmanı yok.
        /// </summary>
        public void BindEchoArt(Image ringFill, Image ringGlow)
        {
            gritFill = ringFill;
            gritGlow = ringGlow;
            glyphLayer = null;
            echoRing = true;
        }

        private bool echoRing;

        public void Bind(Health health, Text label, RectTransform barFill = null)
        {
            fill = barFill;
            if (isActiveAndEnabled && target != null)
                target.Changed -= OnChanged;

            target = health;
            healthLabel = label;

            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (target != null)
                target.Changed -= OnChanged;
            if (bash != null)
                bash.NotEnoughGrit -= OnNotEnoughGrit;
        }

        private void Subscribe()
        {
            if (target == null)
                return;

            target.Changed += OnChanged;
            effects = target.GetComponent<Gameplay.Equipment.EquipmentEffects>();
            grit = target.GetComponent<Gameplay.Player.PlayerGrit>();
            // Kurulumda kristal bağlanmadıysa (eski sahneler) oyun başlayınca ince şerit kurulur; düzenleyicide kurulmaz.
            if (grit != null && fill != null && gritFill == null && Application.isPlaying)
                BuildGritBar();
            else if (gritFill != null)
                RefreshGrit(0f);
            if (bash != null)
                bash.NotEnoughGrit -= OnNotEnoughGrit;
            bash = target.GetComponent<Gameplay.Player.ShieldBash>();
            if (bash != null)
                bash.NotEnoughGrit += OnNotEnoughGrit;
            OnChanged(target.Current, target.Max);
        }

        /// <summary>Geçici kalkan puanları ve büyücünün Mana Kalkanı (SHA-90).</summary>
        private int Shield => (effects != null ? effects.ShieldPoints : 0) + (ward != null ? ward.Points : 0);

        // Geçici kalkan süreyle biter: değişince yazı yenilenir.
        private void Update()
        {
            if (target != null && Shield != shownShield)
                OnChanged(target.Current, target.Max);
            RefreshGrit(Time.unscaledDeltaTime);
        }

        /// <summary>Can çubuğunun dolumuyla aynı alanda, alt kenarda ince Gerilim çubuğu (arkasında koyu oluk).</summary>
        private void BuildGritBar()
        {
            var parent = fill.parent;
            var track = HudFactory.Fill(parent, "GritTrack", new Color(0f, 0f, 0f, 0.55f));
            CopyBottomStrip(track.rectTransform);
            gritFill = HudFactory.Fill(parent, "GritFill", GritLow);
            CopyBottomStrip(gritFill.rectTransform);
            // Yazı çubukların üstünde kalsın.
            if (healthLabel != null)
                healthLabel.transform.SetAsLastSibling();
            RefreshGrit(0f);
        }

        private void CopyBottomStrip(RectTransform strip)
        {
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.offsetMin = new Vector2(fill.offsetMin.x, fill.offsetMin.y);
            strip.offsetMax = new Vector2(fill.offsetMax.x, fill.offsetMin.y + GritHeight);
        }

        private void OnNotEnoughGrit() => gritFlash = 1f;

        /// <summary>Gerilim çubuğunu günceller (Update'ten; testlerde elle).</summary>
        /// <summary>Oyuncu büyücüyse Yankı (Gerilim kapalı); yoksa null.</summary>
        private Gameplay.Player.MageEcho Echo
        {
            get
            {
                if ((echo == null || !echo.enabled) && target != null && (grit == null || !grit.enabled))
                    echo = target.GetComponent<Gameplay.Player.MageEcho>();
                return echo != null && echo.enabled ? echo : null;
            }
        }

        /// <summary>Büyücüde hilaller Yankı'yı gösterir: dolu oranı, doluyken parlama ve dış hale.</summary>
        private void RefreshEcho(Gameplay.Player.MageEcho mage)
        {
            var fraction = mage.Fraction;
            if (gritFill.type == Image.Type.Filled)
                gritFill.fillAmount = fraction;
            else
            {
                gritFill.rectTransform.anchorMax = new Vector2(fraction, 0f);
                gritFill.enabled = fraction > 0.02f;
            }
            var pulse = Pulse(Time.unscaledTime);
            if (echoRing)
                gritFill.color = mage.IsFull ? Color.Lerp(Color.white, EchoFull, 0.4f * pulse) : new Color(1f, 1f, 1f, 0.85f);
            else
                gritFill.color = mage.IsFull ? Color.Lerp(EchoFull, Color.white, 0.35f * pulse) : EchoLow;
            if (gritGlow != null)
            {
                gritGlow.enabled = mage.IsFull;
                var glow = echoRing ? Color.white : EchoFull;
                glow.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha, pulse);
                gritGlow.color = glow;
            }
            if (bashGlow != null)
                bashGlow.enabled = false;
            if (bashCue != null && bashCue.gameObject.activeSelf)
                bashCue.gameObject.SetActive(false);
            if (glyphLayer != null)
            {
                var c = Color.Lerp(Color.white, EchoFull, 0.5f);
                c.a = GlyphAlpha(fraction, Time.unscaledTime);
                glyphLayer.color = c;
            }
        }

        public void RefreshGrit(float deltaTime)
        {
            if (gritFill != null && Echo != null)
            {
                RefreshEcho(echo);
                return;
            }
            if (gritFill == null || grit == null)
                return;
            gritFlash = Mathf.MoveTowards(gritFlash, 0f, deltaTime * 3f);
            if (gritFill.type == Image.Type.Filled)
                gritFill.fillAmount = grit.Fraction;
            else
            {
                gritFill.rectTransform.anchorMax = new Vector2(grit.Fraction, 0f);
                gritFill.enabled = grit.Fraction > 0.02f;
            }
            var ready = bash == null || grit.Current >= bash.MinGrit;
            var color = ready ? GritReady : GritLow;
            if (IsBashReady)
                color = Color.Lerp(GritReady, Color.white, 0.35f * Pulse(Time.unscaledTime));
            gritFill.color = Color.Lerp(color, GritDenied, gritFlash);
            RefreshBashCue(Time.unscaledTime);
            if (glyphLayer != null)
            {
                var glow = Color.Lerp(Color.white, GritDenied, gritFlash);
                glow.a = GlyphAlpha(grit.Fraction, Time.unscaledTime);
                glyphLayer.color = glow;
            }
        }

        /// <summary>Hazır ışıkları: darbe vurulabilirken nabız gibi yanar, taş görünür; değilse söner.</summary>
        private void RefreshBashCue(float time)
        {
            var ready = IsBashReady;
            var pulse = Pulse(time);
            var glow = GritReady;
            glow.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha, pulse);
            if (gritGlow != null)
            {
                gritGlow.enabled = ready;
                gritGlow.color = glow;
            }
            if (bashGlow != null)
            {
                bashGlow.enabled = ready;
                bashGlow.color = glow;
            }
            if (bashCue != null)
            {
                if (bashCue.gameObject.activeSelf != ready)
                    bashCue.gameObject.SetActive(ready);
                bashCue.localScale = Vector3.one * (CueScale + 0.1f * pulse);
            }
        }

        private void OnChanged(int current, int max)
        {
            shownShield = Shield;
            if (healthLabel != null)
                healthLabel.text = FormatHealth(current, max, shownShield);
            if (fill != null)
                HudFactory.SetFill(fill, max > 0 ? (float)current / max : 0f, false);
        }
    }
}
