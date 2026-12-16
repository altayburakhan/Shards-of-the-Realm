using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekranın üst ortasında bölüm kuralları: bölüm başlarken kuralların adı ve ne yaptığı ShowSeconds boyunca görünür,
    /// sonra solar. Altın Ateşi sürerken sayaç hep görünür (son 10 sn kırmızı), Kayıp Yadigârlar sürerken "Yadigârlar 1/3".
    /// Ödül, yadigâr ya da süre dolması kısa bir yazıyla.
    /// </summary>
    public class RoomRulesBanner : MonoBehaviour
    {
        public const float ShowSeconds = 4f;
        public const float FadeSeconds = 0.6f;
        public const float AnnounceSeconds = 3f;
        public const string RuleColor = "#FFC85A";
        public const string SynergyColor = "#E0A0FF";
        /// <summary>Sinerjili bölümde yazı daha uzun kalır (okunacak açıklama var).</summary>
        public const float SynergyShowSeconds = 8f;
        public const string UrgentColor = "#FF5C4A";

        // Telefonda (SHA-219) kurallar ve sinerjiler levha üstünde, iri konturlu yazıyla; levha yazının boyuna göre uzar.
        public const float MobileCardWidth = 300f;
        public const float MobileCardPadding = 10f;
        // SHA-255: 9 / 11 punto uzun sinerji açıklamasında ekranı kaplıyordu.
        public const int MobileFontSize = 7;
        /// <summary>Telefonda sinerjinin adı açıklamadan iri.</summary>
        public const int MobileNameSize = 8;
        /// <summary>Telefonda yazı okunurken oyun durur; en az bu kadar sonra dokunmak kapatır.</summary>
        public const float MobileHoldMinSeconds = 0.6f;

        [SerializeField] private RoomRuleDirector rules;
        [SerializeField] private Text title;
        [SerializeField] private Text timer;

        private float shownAt = float.NegativeInfinity;
        private string announcement = string.Empty;
        private float announcedAt = float.NegativeInfinity;
        private string rulesText = string.Empty;
        private float showSeconds = ShowSeconds;
        private Image card;
        private bool mobile;

        // Telefonda (SHA-255) bölüm kuralları / sinerjiler okunurken oyun durur: ekran açılınca başlar, süre dolunca ya da
        // dokununca biter, yazı sonra solar.
        private bool holdPending;
        private bool holding;
        private float holdStartedAt;
        private float timeScaleBefore = 1f;
        private Behaviour pausedInput;
        private ScreenFader fader;

        public bool IsHolding => holding;

        public string TitleText => title != null ? title.text : string.Empty;
        public string TimerText => timer != null ? timer.text : string.Empty;

        /// <summary>"Karanlık · Kan Ayı" ve altında her kuralın açıklaması.</summary>
        public static string Format(IReadOnlyList<RoomRule> active)
        {
            if (active == null || active.Count == 0)
                return string.Empty;
            var text = new StringBuilder();
            text.Append($"<color={RuleColor}>{RoomRules.Names(active)}</color>");
            foreach (var rule in active)
                text.Append('\n').Append(RoomRules.DescriptionOf(rule));
            return text.ToString();
        }

        /// <summary>Bölümün sinerjileri: "Sinerji: Korunan Hazine" ve altında ne yaptığı.</summary>
        public static string FormatSynergies(IReadOnlyList<ScrollSynergy> synergies, bool mobile = false)
        {
            if (synergies == null || synergies.Count == 0)
                return string.Empty;
            var text = new StringBuilder();
            foreach (var synergy in synergies)
            {
                if (synergy == null)
                    continue;
                if (text.Length > 0)
                    text.Append(mobile ? "\n\n" : "\n");
                var name = Core.Localization.Loc.Format("hud.synergy", synergy.Name);
                // Telefonda ad iri, açıklama altında ayrı paragraf.
                text.Append(mobile ? $"<size={MobileNameSize}><color={SynergyColor}>{name}</color></size>" : $"<color={SynergyColor}>{name}</color>");
                if (!string.IsNullOrEmpty(synergy.Description))
                    text.Append('\n').Append(synergy.Description);
            }
            return text.ToString();
        }

        /// <summary>"Altın Ateşi 0:42" (son 10 sn kırmızı).</summary>
        public static string FormatTimer(float seconds)
        {
            var whole = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            var clock = $"{whole / 60}:{whole % 60:00}";
            var name = RoomRules.NameOf(RoomRule.GoldRush);
            return whole <= 10 ? $"{name} <color={UrgentColor}>{clock}</color>" : $"{name} {clock}";
        }

        /// <summary>"Yadigârlar 1/3".</summary>
        public static string FormatRelics(int found, int total) => Core.Localization.Loc.Format("hud.relics", found, total);

        public void Bind(RoomRuleDirector director, Text titleText, Text timerText)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            rules = director;
            title = titleText;
            timer = timerText;
            card = null;
            if (isActiveAndEnabled)
                Subscribe();
            Refresh(Time.time);
        }

        private void OnEnable() => Subscribe();

        private void Start() => SetUpMobileCard();

        /// <summary>
        /// Telefonda (SHA-219): yazı levhanın içinde, konturlu ve iri; satırlar sarılır. Dar dik ekranda sabit 46 birimlik
        /// alana sığmayan sinerji açıklaması arka plansız taşıyordu.
        /// </summary>
        public void SetUpMobileCard()
        {
            mobile = Core.MobileTuning.Active;
            if (!mobile || title == null || card != null)
                return;
            var go = new GameObject("Card", typeof(RectTransform));
            go.transform.SetParent(title.transform.parent, false);
            go.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
            card = go.AddComponent<Image>();
            HudFactory.SetSliced(card, ChunkyArt.PlateSprite, false, 1.5f);
            card.raycastTarget = false;
            var cardRect = card.rectTransform;
            cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, title.rectTransform.anchoredPosition.y + MobileCardPadding);
            title.fontSize = MobileFontSize;
            title.lineSpacing = 1.15f;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.rectTransform.sizeDelta = new Vector2(MobileCardWidth - 2f * MobileCardPadding, title.rectTransform.sizeDelta.y);
            PixelTextEffect.Apply(title);
            if (timer != null)
            {
                timer.fontSize = MobileFontSize;
                PixelTextEffect.Apply(timer);
            }
            Refresh(Time.time);
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (rules == null)
                return;
            rules.RulesStarted += OnRulesStarted;
            rules.Announced += OnAnnounced;
        }

        private void Unsubscribe()
        {
            if (rules == null)
                return;
            rules.RulesStarted -= OnRulesStarted;
            rules.Announced -= OnAnnounced;
        }

        public void OnRulesStarted(IReadOnlyList<RoomRule> active)
        {
            mobile = Core.MobileTuning.Active;
            rulesText = Format(active);
            var run = FindAnyObjectByType<DungeonRun>();
            var synergies = FormatSynergies(run != null ? run.CurrentSynergies : null, mobile);
            if (synergies.Length > 0)
                rulesText = rulesText.Length > 0 ? rulesText + (mobile ? "\n\n" : "\n") + synergies : synergies;
            showSeconds = synergies.Length > 0 ? SynergyShowSeconds : ShowSeconds;
            shownAt = Time.time;
            announcement = string.Empty;
            holdPending = mobile && Application.isPlaying && rulesText.Length > 0;
            Refresh(Time.time);
        }

        /// <summary>Ekran açıldıysa ve oyun başka bir ekranla durmamışsa oyunu durdurur.</summary>
        private void TryBeginHold()
        {
            if (!holdPending || holding)
                return;
            if (fader == null)
                fader = FindFirstObjectByType<ScreenFader>();
            if ((fader != null && !fader.IsClear) || Time.timeScale <= 0f)
                return;
            holdPending = false;
            holding = true;
            holdStartedAt = Time.unscaledTime;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            var reader = FindFirstObjectByType<Gameplay.Player.PlayerInputReader>();
            pausedInput = reader != null && reader.enabled ? reader : null;
            if (pausedInput != null)
                pausedInput.enabled = false;
        }

        private void UpdateHold()
        {
            if (!holding)
                return;
            var since = Time.unscaledTime - holdStartedAt;
            var pressed = UnityEngine.InputSystem.Pointer.current != null &&
                          UnityEngine.InputSystem.Pointer.current.press.wasPressedThisFrame;
            if (since < showSeconds && !(pressed && since >= MobileHoldMinSeconds))
                return;
            EndHold();
            // Süre bittiği yerden solmaya başlar.
            shownAt = Time.time - Mathf.Max(0f, showSeconds - FadeSeconds);
        }

        private void EndHold()
        {
            if (!holding)
                return;
            holding = false;
            if (Time.timeScale <= 0f)
                Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
            if (pausedInput != null)
                pausedInput.enabled = true;
            pausedInput = null;
        }

        private void OnDestroy() => EndHold();

        public void OnAnnounced(string message)
        {
            announcement = message ?? string.Empty;
            announcedAt = Time.time;
            Refresh(Time.time);
        }

        private void Update()
        {
            TryBeginHold();
            UpdateHold();
            Refresh(Time.time);
        }

        /// <summary>Yazıları ve saydamlığı zamana göre günceller (testlerde elle).</summary>
        public void Refresh(float now)
        {
            // Oyun duraklatılmışken (güç seçimi, parşömen ekranı) yazılar o ekranların başlığına binmesin.
            // Kendi durdurması (telefonda okuma) sürerken yazı görünür; ekran açılmayı beklerken gizli.
            var paused = Application.isPlaying && Time.timeScale <= 0f && !holding;
            if (title != null)
            {
                var announcing = announcement.Length > 0 && now - announcedAt < AnnounceSeconds;
                var text = announcing ? $"<color={RuleColor}>{announcement}</color>" : rulesText;
                var since = announcing ? now - announcedAt : now - shownAt;
                var duration = announcing ? AnnounceSeconds : showSeconds;
                var alpha = text.Length == 0 ? 0f : Mathf.Clamp01((duration - since) / FadeSeconds);
                if (!announcing && holding)
                    alpha = 1f;
                else if (!announcing && holdPending)
                    alpha = 0f;
                title.text = text;
                var color = title.color;
                color.a = alpha;
                title.color = color;
                title.enabled = alpha > 0f && !paused;
                if (card != null)
                {
                    card.enabled = title.enabled;
                    var tint = card.color;
                    tint.a = alpha;
                    card.color = tint;
                    if (card.enabled)
                        card.rectTransform.sizeDelta = new Vector2(MobileCardWidth, title.preferredHeight + 2f * MobileCardPadding);
                }
            }
            if (timer != null)
            {
                var running = rules != null && rules.IsTimerRunning;
                var hunting = rules != null && rules.IsRelicHuntActive;
                timer.enabled = (running || hunting) && !paused;
                if (running)
                    timer.text = FormatTimer(rules.TimeLeft);
                else if (hunting)
                    timer.text = FormatRelics(rules.RelicsFound, rules.RelicsTotal);
            }
        }
    }
}
