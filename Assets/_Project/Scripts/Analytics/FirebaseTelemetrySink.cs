using System.Collections.Generic;
using ShardsOfTheRealm.Core.Analytics;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

namespace ShardsOfTheRealm.Analytics
{
    /// <summary>
    /// Analiz olaylarını Firebase Analytics'e gönderir (SHA-127). Yalnızca Android cihazda çalışır; editörde ve PC'de
    /// Firebase'e hiçbir şey gitmez (bu derleme PC sürümüne hiç girmez). iOS, GoogleService-Info.plist eklenince açılacak.
    /// Firebase hazır olana kadar (oyun açılışında birkaç yüz ms) gelen olaylar düşer; ilk koşu olayı menüden sonradır.
    /// </summary>
    public sealed class FirebaseTelemetrySink : ITelemetrySink
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning($"[Telemetry] Firebase kullanılamıyor: {(task.IsFaulted ? task.Exception?.Message : task.Result.ToString())}");
                    return;
                }
                ApplyConsent(Telemetry.Consented);
                Telemetry.ConsentChanged += ApplyConsent;
                Telemetry.Sink = new FirebaseTelemetrySink();
            });
        }

        /// <summary>
        /// Onaya göre toplamayı açar / kapatır (SHA-128). Manifest'te toplama varsayılan kapalı (ShardsPrivacy.androidlib),
        /// onaydan önce first_open bile gitmez. Reklam yok: reklam izinleri her zaman reddedilmiş.
        /// </summary>
        private static void ApplyConsent(bool granted)
        {
            var status = granted ? ConsentStatus.Granted : ConsentStatus.Denied;
            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, status },
                { ConsentType.AdStorage, ConsentStatus.Denied },
                { ConsentType.AdUserData, ConsentStatus.Denied },
                { ConsentType.AdPersonalization, ConsentStatus.Denied },
            });
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(granted);
            // Onay geri çekilince cihazdaki analiz verisi ve kimliği silinir.
            if (!granted)
                FirebaseAnalytics.ResetAnalyticsData();
        }

        public void Log(string eventName, IReadOnlyList<TelemetryParam> parameters)
        {
            var list = new Parameter[parameters.Count];
            for (var i = 0; i < parameters.Count; i++)
            {
                var p = parameters[i];
                list[i] = p.Value switch
                {
                    long l => new Parameter(p.Name, l),
                    double d => new Parameter(p.Name, d),
                    _ => new Parameter(p.Name, p.Value?.ToString() ?? ""),
                };
            }
            FirebaseAnalytics.LogEvent(eventName, list);
        }

        public void SetUserProperty(string name, string value) => FirebaseAnalytics.SetUserProperty(name, value);
#else
        public void Log(string eventName, IReadOnlyList<TelemetryParam> parameters) { }

        public void SetUserProperty(string name, string value) { }
#endif
    }
}
