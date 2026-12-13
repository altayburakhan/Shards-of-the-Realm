using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ShardsOfTheRealm.Core.Analytics
{
    /// <summary>Olayın gideceği yer (Firebase, konsol, test). Değerler yalnızca string, long ya da double gelir.</summary>
    public interface ITelemetrySink
    {
        void Log(string eventName, IReadOnlyList<TelemetryParam> parameters);
        void SetUserProperty(string name, string value);
    }

    /// <summary>Olay parametresi. Tuple'dan kendiliğinden oluşur: <c>("level", 3)</c>, <c>("class", "mage")</c>.</summary>
    public readonly struct TelemetryParam
    {
        public readonly string Name;
        /// <summary>string, long ya da double.</summary>
        public readonly object Value;

        public TelemetryParam(string name, object value)
        {
            Name = name;
            Value = value;
        }

        public static implicit operator TelemetryParam((string name, string value) p) => new TelemetryParam(p.name, p.value ?? "");
        public static implicit operator TelemetryParam((string name, int value) p) => new TelemetryParam(p.name, (long)p.value);
        public static implicit operator TelemetryParam((string name, long value) p) => new TelemetryParam(p.name, p.value);
        public static implicit operator TelemetryParam((string name, bool value) p) => new TelemetryParam(p.name, p.value ? 1L : 0L);
        // Süreler saniye; ondalığın ikinci basamağı analizde yeterli, olay boyutu küçük kalır.
        public static implicit operator TelemetryParam((string name, float value) p) =>
            new TelemetryParam(p.name, Math.Round((double)p.value, 2));

        public override string ToString() => $"{Name}={Value}";
    }

    /// <summary>
    /// Oyun içi analiz (SHA-126). Oyun kodu yalnızca <see cref="Log"/> çağırır; olayın nereye gideceğini
    /// <see cref="Sink"/> belirler. Telefonda Firebase Analytics (SHA-127), editörde isteğe bağlı konsol, PC sürümünde
    /// hiçbir yer: Sink yoksa çağrı bir şey yapmaz. Olay ve parametre adları Firebase kurallarına uyar
    /// (küçük harf, rakam, alt çizgi; en çok 40 karakter, en çok 25 parametre, metin değeri en çok 100 karakter).
    /// Olay sözlüğü: Docs/Analytics/olay_sozlugu.md
    /// </summary>
    public static class Telemetry
    {
        public const int MaxNameLength = 40;
        public const int MaxParams = 25;
        public const int MaxStringValue = 100;

        /// <summary>Editörde olayları konsola yazmak için (Tools/Shards/Analiz/Olayları Konsola Yaz).</summary>
        public const string EditorLogPrefKey = "Shards.TelemetryLog";

        private static readonly Regex ValidName = new Regex("^[a-z][a-z0-9_]{0,39}$", RegexOptions.Compiled);

        /// <summary>Firebase'in kendi topladığı, oyunun yazmaması gereken adlar.</summary>
        private static readonly HashSet<string> Reserved = new HashSet<string>
        {
            "ad_activeview", "ad_click", "ad_exposure", "ad_query", "ad_reward", "adunit_exposure", "app_background",
            "app_clear_data", "app_exception", "app_remove", "app_store_refund", "app_store_subscription_cancel",
            "app_store_subscription_convert", "app_store_subscription_renew", "app_uninstall", "app_update",
            "app_upgrade", "dynamic_link_app_open", "dynamic_link_app_update", "dynamic_link_first_open", "error",
            "first_open", "first_visit", "in_app_purchase", "notification_dismiss", "notification_foreground",
            "notification_open", "notification_receive", "os_update", "screen_view", "session_start",
            "user_engagement",
        };

        /// <summary>Olayların gideceği yer; null ise analiz kapalı.</summary>
        public static ITelemetrySink Sink { get; set; }

        /// <summary>Onay kaydı (SHA-128): yok = sorulmadı, 1 = onay, 0 = ret.</summary>
        public const string ConsentPrefKey = "Shards.AnalyticsConsent";

        /// <summary>Gizlilik politikası sayfası (Play Store'daki bağlantıyla aynı). Boşsa onay penceresinde bağlantı yok.</summary>
        public const string PrivacyPolicyUrl = "https://altayburakhan.github.io/shards-privacy/";

        /// <summary>Bu platformda analiz toplanır mı: yalnız telefonda (PC'de Firebase yok, onay da sorulmaz).</summary>
        public static bool Collects => PlatformInfo.IsMobile;

        /// <summary>Oyuncuya onay soruldu mu.</summary>
        public static bool ConsentAsked => PlayerPrefs.HasKey(ConsentPrefKey);

        /// <summary>
        /// Oyuncu veri toplamaya onay verdi mi (SHA-128). Varsayılan hayır: onay penceresi cevaplanana dek hiçbir olay gitmez.
        /// Değişince <see cref="ConsentChanged"/> haber verir (Firebase toplamayı açar / kapatır).
        /// </summary>
        public static bool Consented
        {
            get => PlayerPrefs.GetInt(ConsentPrefKey, 0) == 1;
            set
            {
                var changed = !ConsentAsked || Consented != value;
                PlayerPrefs.SetInt(ConsentPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (changed)
                    ConsentChanged?.Invoke(value);
            }
        }

        public static event Action<bool> ConsentChanged;

        public static bool Enabled => Sink != null && Consented;

        public static bool IsValidName(string name) =>
            !string.IsNullOrEmpty(name) && ValidName.IsMatch(name) && !name.StartsWith("firebase_") &&
            !name.StartsWith("google_") && !name.StartsWith("ga_");

        public static bool IsReserved(string name) => Reserved.Contains(name);

        public static void Log(string eventName, params TelemetryParam[] parameters)
        {
            if (!Enabled)
                return;
            if (!IsValidName(eventName) || IsReserved(eventName))
            {
                Debug.LogWarning($"[Telemetry] Geçersiz olay adı: {eventName}");
                return;
            }

            var clean = new List<TelemetryParam>(Math.Min(parameters?.Length ?? 0, MaxParams));
            if (parameters != null)
            {
                foreach (var p in parameters)
                {
                    if (clean.Count == MaxParams)
                        break;
                    if (!IsValidName(p.Name))
                    {
                        Debug.LogWarning($"[Telemetry] {eventName}: geçersiz parametre adı {p.Name}");
                        continue;
                    }
                    clean.Add(p.Value is string s && s.Length > MaxStringValue
                        ? new TelemetryParam(p.Name, s.Substring(0, MaxStringValue))
                        : p);
                }
            }

            try
            {
                Sink.Log(eventName, clean);
            }
            catch (Exception e)
            {
                // Analiz oyunu asla durdurmaz.
                Debug.LogWarning($"[Telemetry] {eventName} gönderilemedi: {e.Message}");
            }
        }

        public static void SetUserProperty(string name, string value)
        {
            if (!Enabled || !IsValidName(name) || name.Length > 24)
                return;
            try
            {
                Sink.SetUserProperty(name, value != null && value.Length > 36 ? value.Substring(0, 36) : value);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Telemetry] {name} yazılamadı: {e.Message}");
            }
        }

        /// <summary>Nesne adını kimliğe çevirir: "Skeleton Archer(Clone)" → "skeleton_archer".</summary>
        public static string ToId(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "unknown";
            var s = raw.Replace("(Clone)", "").Trim().ToLowerInvariant();
            s = Regex.Replace(s, "[^a-z0-9]+", "_").Trim('_');
            if (s.Length == 0)
                return "unknown";
            return s.Length > MaxStringValue ? s.Substring(0, MaxStringValue) : s;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ChooseSink()
        {
            Sink = null;
#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.GetBool(EditorLogPrefKey, false))
                Sink = new ConsoleTelemetrySink();
#endif
        }
    }

    /// <summary>Olayları konsola yazar (geliştirme için).</summary>
    public sealed class ConsoleTelemetrySink : ITelemetrySink
    {
        public void Log(string eventName, IReadOnlyList<TelemetryParam> parameters) =>
            Debug.Log($"[Telemetry] {eventName} {string.Join(" ", parameters)}");

        public void SetUserProperty(string name, string value) => Debug.Log($"[Telemetry] user.{name}={value}");
    }
}
