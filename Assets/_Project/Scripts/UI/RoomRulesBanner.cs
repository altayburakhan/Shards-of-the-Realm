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

        [SerializeField] private RoomRuleDirector rules;
        [SerializeField] private Text title;
        [SerializeField] private Text timer;

        private float shownAt = float.NegativeInfinity;
        private string announcement = string.Empty;
        private float announcedAt = float.NegativeInfinity;
        private string rulesText = string.Empty;
        private float showSeconds = ShowSeconds;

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
        public static string FormatSynergies(IReadOnlyList<ScrollSynergy> synergies)
        {
            if (synergies == null || synergies.Count == 0)
                return string.Empty;
            var text = new StringBuilder();
            foreach (var synergy in synergies)
            {
                if (synergy == null)
                    continue;
                if (text.Length > 0)
                    text.Append('\n');
                text.Append($"<color={SynergyColor}>{Core.Localization.Loc.Format("hud.synergy", synergy.Name)}</color>");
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
            if (isActiveAndEnabled)
                Subscribe();
            Refresh(Time.time);
        }

        private void OnEnable() => Subscribe();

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
            rulesText = Format(active);
            var run = FindAnyObjectByType<DungeonRun>();
            var synergies = FormatSynergies(run != null ? run.CurrentSynergies : null);
            if (synergies.Length > 0)
                rulesText = rulesText.Length > 0 ? rulesText + "\n" + synergies : synergies;
            showSeconds = synergies.Length > 0 ? SynergyShowSeconds : ShowSeconds;
            shownAt = Time.time;
            announcement = string.Empty;
            Refresh(Time.time);
        }

        public void OnAnnounced(string message)
        {
            announcement = message ?? string.Empty;
            announcedAt = Time.time;
            Refresh(Time.time);
        }

        private void Update() => Refresh(Time.time);

        /// <summary>Yazıları ve saydamlığı zamana göre günceller (testlerde elle).</summary>
        public void Refresh(float now)
        {
            // Oyun duraklatılmışken (güç seçimi, parşömen ekranı) yazılar o ekranların başlığına binmesin.
            var paused = Application.isPlaying && Time.timeScale <= 0f;
            if (title != null)
            {
                var announcing = announcement.Length > 0 && now - announcedAt < AnnounceSeconds;
                var text = announcing ? $"<color={RuleColor}>{announcement}</color>" : rulesText;
                var since = announcing ? now - announcedAt : now - shownAt;
                var duration = announcing ? AnnounceSeconds : showSeconds;
                var alpha = text.Length == 0 ? 0f : Mathf.Clamp01((duration - since) / FadeSeconds);
                title.text = text;
                var color = title.color;
                color.a = alpha;
                title.color = color;
                title.enabled = alpha > 0f && !paused;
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
