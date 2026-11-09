using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sınıf mekaniğini oyun içinde öğreten ipuçları (savaşçı: blok, Gerilim, Kalkan Darbesi). Her ipucu bir kez, ilgili an
    /// geldiğinde HUD'un üstünde kısa bir kutuda çıkar: ilk bölümde blok, ilk blokta Gerilim, darbe ilk hazır olunca
    /// Kalkan Darbesi, Gerilim yetmeden darbe istenince ne gerektiği. İstenen davranış yapılınca (blok, darbe) erken kapanır.
    /// Görülenler PlayerPrefs'te tutulur; Sandbox'ta sıfırlanabilir.
    /// Sınıftan bağımsız ipucu: ilk kez dikene basıp hasar alınca taklanın dikenlerden korumasını söyler (SHA-71).
    /// </summary>
    public class ClassHints : MonoBehaviour
    {
        public enum Hint { Block, Grit, BashReady, NeedGrit, TrapDodge }

        /// <summary>Her sınıfta çıkan ipucu (savaşçı mekaniği gerektirmez).</summary>
        public static bool IsGeneral(Hint hint) => hint == Hint.TrapDodge;

        public const string PrefPrefix = "hint.seen.";
        public const float FadeSeconds = 0.3f;

        [SerializeField] private PlayerCombat combat;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text label;
        [Tooltip("Bölüm başladıktan bu kadar saniye sonra ilk ipucu (blok).")]
        [SerializeField, Min(0f)] private float firstDelay = 2f;
        [Tooltip("İpucu bu kadar saniye ekranda kalır (blok ipucu, blok yapılana dek iki katı).")]
        [SerializeField, Min(1f)] private float holdSeconds = 7f;

        private readonly Queue<Hint> queue = new Queue<Hint>();
        private PlayerGrit grit;
        private ShieldBash bash;
        private bool subscribed;
        private bool hasCurrent;
        private Hint current;
        private float shownAt;
        private float hideAt;
        private float startedAt = -1f;
        private float lastNow;

        /// <summary>Ekranda olan ipucu (yoksa null).</summary>
        public Hint? Current => hasCurrent ? current : (Hint?)null;
        public string Text => label != null ? label.text : string.Empty;
        public int Pending => queue.Count;

        public static string PrefKey(Hint hint) => PrefPrefix + (IsGeneral(hint) ? "general." : "warrior.") + hint;
        public static bool Seen(Hint hint) => PlayerPrefs.GetInt(PrefKey(hint), 0) == 1;

        public static void ResetSeen()
        {
            foreach (Hint hint in System.Enum.GetValues(typeof(Hint)))
                PlayerPrefs.DeleteKey(PrefKey(hint));
        }

        /// <summary>İpucunun dil anahtarı (telefonda tuş adları farklı: ".touch").</summary>
        public static string TextKey(Hint hint, bool touch)
        {
            var key = hint switch
            {
                Hint.Block => "hint.warrior.block",
                Hint.Grit => "hint.warrior.grit",
                Hint.BashReady => "hint.warrior.bash_ready",
                Hint.TrapDodge => "hint.trap_dodge",
                _ => "hint.warrior.need_grit",
            };
            return touch && hint != Hint.Grit && hint != Hint.NeedGrit ? key + ".touch" : key;
        }

        /// <summary>Sınıfın mekaniği oyuncuda var mı (Gerilim ve Kalkan Darbesi: savaşçı).</summary>
        public bool Applies => grit != null && bash != null;

        public void Bind(PlayerCombat playerCombat, CanvasGroup canvasGroup, Text text)
        {
            Unsubscribe();
            combat = playerCombat;
            group = canvasGroup;
            label = text;
            if (group != null)
                group.alpha = 0f;
            if (isActiveAndEnabled)
                Subscribe();
        }

        /// <summary>İpucunu sıraya koyar (görüldüyse, sıradaysa ya da ekrandaysa koymaz).</summary>
        public bool Request(Hint hint)
        {
            if ((!Applies && !IsGeneral(hint)) || Seen(hint) || (hasCurrent && current == hint) || queue.Contains(hint))
                return false;
            queue.Enqueue(hint);
            return true;
        }

        /// <summary>Oyuncu ipucunun öğrettiğini yaptı: ekrandaysa hemen söner, sıradaysa hiç çıkmaz.</summary>
        public void Learned(Hint hint)
        {
            PlayerPrefs.SetInt(PrefKey(hint), 1);
            if (hasCurrent && current == hint)
                hideAt = Mathf.Min(hideAt, lastNow);
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (subscribed || combat == null)
                return;
            // Genel ipucu (diken ve takla) her sınıfta çıkar.
            World.Trap.PlayerHurt += OnTrapHurt;
            // Savaşçı ipuçları (blok, Gerilim, Kalkan Darbesi) büyücüde çıkmaz.
            if (combat.TryGetComponent(out PlayerClassLoadout loadout) && loadout.IsMage)
            {
                subscribed = true;
                return;
            }
            grit = combat.GetComponent<PlayerGrit>();
            bash = combat.GetComponent<ShieldBash>();
            combat.BlockAbsorbed += OnBlockAbsorbed;
            if (bash != null)
            {
                bash.Bashed += OnBashed;
                bash.NotEnoughGrit += OnNotEnoughGrit;
            }
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;
            World.Trap.PlayerHurt -= OnTrapHurt;
            if (combat != null)
                combat.BlockAbsorbed -= OnBlockAbsorbed;
            if (bash != null)
            {
                bash.Bashed -= OnBashed;
                bash.NotEnoughGrit -= OnNotEnoughGrit;
            }
            subscribed = false;
        }

        private void OnBlockAbsorbed(int prevented, bool perfect)
        {
            Learned(Hint.Block);
            if (prevented > 0)
                Request(Hint.Grit);
        }

        private void OnBashed(Vector2 direction) => Learned(Hint.BashReady);
        private void OnTrapHurt(World.Trap trap) => Request(Hint.TrapDodge);
        private void OnNotEnoughGrit() => Request(Hint.NeedGrit);

        private void Update() => Tick(Time.time);

        /// <summary>Zamanı ilerletir: tetikleri yoklar, sıradakini gösterir, soldurur (Update'ten; testlerde elle).</summary>
        public void Tick(float now)
        {
            lastNow = now;
            if (Applies)
            {
                if (startedAt < 0f)
                    startedAt = now;
                if (now - startedAt >= firstDelay)
                    Request(Hint.Block);
                if (PlayerHud.BashReady(grit.Current, bash.MinGrit, bash.IsAvailable, bash.CooldownRemaining))
                    Request(Hint.BashReady);
            }

            if (hasCurrent && now >= hideAt + FadeSeconds)
                hasCurrent = false;
            while (!hasCurrent && queue.Count > 0)
            {
                var next = queue.Dequeue();
                if (!Seen(next))
                    Show(next, now);
            }
            if (group != null)
                group.alpha = hasCurrent ? Alpha(now - shownAt, hideAt - shownAt) : 0f;
        }

        /// <summary>Saydamlık: önce belirir, bekler, sonra solar.</summary>
        public static float Alpha(float elapsed, float visible)
        {
            if (elapsed < 0f)
                return 0f;
            if (elapsed < FadeSeconds)
                return elapsed / FadeSeconds;
            if (elapsed <= visible)
                return 1f;
            return Mathf.Clamp01(1f - (elapsed - visible) / FadeSeconds);
        }

        private void Show(Hint hint, float now)
        {
            current = hint;
            hasCurrent = true;
            shownAt = now;
            hideAt = now + (hint == Hint.Block ? 2f * holdSeconds : holdSeconds);
            PlayerPrefs.SetInt(PrefKey(hint), 1);
            if (label != null)
                label.text = TextFor(hint);
        }

        private string TextFor(Hint hint)
        {
            var key = TextKey(hint, PlatformInfo.IsMobile);
            return hint switch
            {
                Hint.Grit => Loc.Format(key, Loc.Number(grit.PerfectMultiplier)),
                Hint.NeedGrit => Loc.Format(key, Loc.Number(bash.MinGrit)),
                _ => Loc.Get(key),
            };
        }
    }
}
