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
        public enum Hint
        {
            Block, Grit, BashReady, NeedGrit, TrapDodge,
            // Büyücü (SHA-42): ilk element, ilk türetme, ilk tepkime, Yankı dolu, ilk dolu çubuk (tarif).
            MageElement, MageCombine, MageReaction, MageEcho, MageRecipe,
            // Büyücü rehberi (baştan, sırayla): element tuşları, sonra birleştirmeyi denemek.
            MageStart, MageTryCombine,
            // Telefonda büyücünün oyun başı dersi (oyunu durduran pencere; SHA-171).
            MageLesson,
            // Keşif (her sınıfta, ilk karşılaşmada bir kez): gizli şeyler kırılınca/canlanınca, ötekiler yaklaşınca.
            DiscoverSecretPassage, DiscoverHiddenChest, DiscoverMimic, DiscoverMysteryChest, DiscoverCursedChest,
            DiscoverOracle, DiscoverRuinPortal, DiscoverShadowHunter, DiscoverShrine, DiscoverCursedArena,
            DiscoverBloodAltar, DiscoverRelic, DiscoverMapFragment, DiscoverUpgradeOrb, DiscoverScroll, DiscoverBreakable,
        }

        /// <summary>Keşif ipucu mu (dünyadaki bir şeyle ilk karşılaşma)?</summary>
        public static bool IsDiscovery(Hint hint) => hint >= Hint.DiscoverSecretPassage;

        /// <summary>Keşif ipucunun dil anahtarı: hint.discover.secret_passage ...</summary>
        public static string DiscoveryKey(Hint hint)
        {
            var name = hint.ToString().Substring("Discover".Length);
            var snake = new System.Text.StringBuilder();
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                    snake.Append('_');
                snake.Append(char.ToLowerInvariant(name[i]));
            }
            return "hint.discover." + snake;
        }

        /// <summary>Her sınıfta çıkan ipucu (savaşçı mekaniği gerektirmez).</summary>
        public static bool IsGeneral(Hint hint) => hint == Hint.TrapDodge || IsDiscovery(hint);

        /// <summary>Büyücünün ipucu mu?</summary>
        public static bool IsMageHint(Hint hint) => hint >= Hint.MageElement && hint <= Hint.MageLesson;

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

        public static string PrefKey(Hint hint) =>
            PrefPrefix + (IsGeneral(hint) ? "general." : IsMageHint(hint) ? "mage." : "warrior.") + hint;
        public static bool Seen(Hint hint) => PlayerPrefs.GetInt(PrefKey(hint), 0) == 1;

        public static void ResetSeen()
        {
            foreach (Hint hint in System.Enum.GetValues(typeof(Hint)))
                PlayerPrefs.DeleteKey(PrefKey(hint));
        }

        /// <summary>İpucunun dil anahtarı (telefonda tuş adları farklı: ".touch").</summary>
        public static string TextKey(Hint hint, bool touch)
        {
            if (IsDiscovery(hint))
                return DiscoveryKey(hint);
            var key = hint switch
            {
                Hint.Block => "hint.warrior.block",
                Hint.Grit => "hint.warrior.grit",
                Hint.BashReady => "hint.warrior.bash_ready",
                Hint.TrapDodge => "hint.trap_dodge",
                Hint.MageElement => "hint.mage.element",
                Hint.MageCombine => "hint.mage.combine",
                Hint.MageReaction => "hint.mage.reaction",
                Hint.MageEcho => "hint.mage.echo",
                Hint.MageRecipe => "hint.mage.recipe",
                Hint.MageStart => "hint.mage.start",
                Hint.MageLesson => "hint.mage.start",
                Hint.MageTryCombine => "hint.mage.try_combine",
                _ => "hint.warrior.need_grit",
            };
            var hasTouchText = !IsDiscovery(hint) && hint != Hint.Grit && hint != Hint.NeedGrit && hint != Hint.MageCombine && hint != Hint.MageReaction;
            return touch && hasTouchText ? key + ".touch" : key;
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
            var allowed = IsGeneral(hint) || (IsMageHint(hint) ? caster != null : Applies);
            if (!allowed || Seen(hint) || (hasCurrent && current == hint) || queue.Contains(hint))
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

        /// <summary>Oyuncu kutuya tıkladı / dokundu: ipucu hemen söner (görülmüş sayılır, bir daha çıkmaz).</summary>
        public void Dismiss()
        {
            if (hasCurrent)
                hideAt = Mathf.Min(hideAt, lastNow);
        }

        /// <summary>Kutu HUD'dan küçük çizilir (yazı okunur kalır) ve bu genişlikte satır kaydırır.</summary>
        public const float BoxScale = 0.8f;
        public const float BoxWidth = 240f;
        /// <summary>Kutu üst ortada: ortada oyuncu, altta HUD (telefonda dokunmatik tuşlar) var.</summary>
        public static readonly Vector2 TopPosition = new Vector2(0f, -6f);

        private void Start() => ApplyLayout();

        /// <summary>
        /// Kutunun boyu ve yeri (sahnede kurulu kutuyu da çalışırken düzeltir): küçültülür, oyuncunun üstüne binmesin
        /// diye üst ortaya taşınır; tıklanınca / dokununca kapansın diye düğme ve köşede küçük bir çarpı eklenir.
        /// </summary>
        public void ApplyLayout()
        {
            var rect = (RectTransform)transform;
            rect.localScale = Vector3.one * BoxScale;
            rect.sizeDelta = new Vector2(BoxWidth, rect.sizeDelta.y);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = TopPosition;
            var frame = transform.Find("Frame");
            if (frame != null && frame.TryGetComponent(out Image image))
                image.raycastTarget = true;
            if (!TryGetComponent(out Button button))
            {
                button = gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(Dismiss);
            }
            if (label != null && transform.Find("Close") == null)
            {
                var close = new GameObject("Close", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
                close.GetComponent<LayoutElement>().ignoreLayout = true;
                var closeRect = (RectTransform)close.transform;
                closeRect.SetParent(transform, false);
                closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = Vector2.one;
                closeRect.anchoredPosition = new Vector2(-3f, -1f);
                closeRect.sizeDelta = new Vector2(10f, 10f);
                var text = close.GetComponent<Text>();
                text.font = label.font;
                text.fontSize = label.fontSize;
                text.alignment = TextAnchor.UpperRight;
                text.color = new Color(1f, 1f, 1f, 0.55f);
                text.raycastTarget = false;
                text.text = "x";
                PixelTextEffect.Apply(text);
            }
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (subscribed || combat == null)
                return;
            // Genel ipucu (diken ve takla) her sınıfta çıkar.
            World.Trap.PlayerHurt += OnTrapHurt;
            World.SecretWall.AnyRevealed += OnSecretRevealed;
            World.HiddenChest.AnyRevealed += OnHiddenChestRevealed;
            World.MimicChest.AnyRevealed += OnMimicRevealed;
            // Savaşçı ipuçları (blok, Gerilim, Kalkan Darbesi) büyücüde çıkmaz.
            if (combat.TryGetComponent(out PlayerClassLoadout loadout) && loadout.IsMage)
            {
                SubscribeMage();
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
            World.SecretWall.AnyRevealed -= OnSecretRevealed;
            World.HiddenChest.AnyRevealed -= OnHiddenChestRevealed;
            World.MimicChest.AnyRevealed -= OnMimicRevealed;
            UnsubscribeMage();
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
        private void OnSecretRevealed(World.SecretWall wall) => Request(Hint.DiscoverSecretPassage);
        private void OnHiddenChestRevealed(World.HiddenChest chest) => Request(Hint.DiscoverHiddenChest);
        private void OnMimicRevealed(World.MimicChest chest) => Request(Hint.DiscoverMimic);

        // ---- Keşif: yaklaşınca (görülmemiş türler için ara ara taranır) ----

        public const float ScanSeconds = 0.4f;
        public const float NearDistance = 4f;
        private float nextScan;

        /// <summary>Oyuncunun yakınındaki, ilk kez görülen dünya nesneleri için ipucu ister.</summary>
        private void ScanDiscoveries(float now)
        {
            if (combat == null || now < nextScan)
                return;
            nextScan = now + ScanSeconds;
            var at = (Vector2)combat.transform.position;
            Near<World.MysteryChest>(Hint.DiscoverMysteryChest, at, NearDistance);
            Near<World.CursedChest>(Hint.DiscoverCursedChest, at, NearDistance);
            Near<World.OracleStone>(Hint.DiscoverOracle, at, NearDistance);
            Near<World.RuinPortal>(Hint.DiscoverRuinPortal, at, NearDistance);
            Near<World.ShadowHunter>(Hint.DiscoverShadowHunter, at, 2f * NearDistance);
            Near<World.ChallengeShrine>(Hint.DiscoverShrine, at, NearDistance, shrine => !shrine.Cursed);
            Near<World.ChallengeShrine>(Hint.DiscoverCursedArena, at, NearDistance, shrine => shrine.Cursed);
            Near<World.BloodAltar>(Hint.DiscoverBloodAltar, at, NearDistance, altar => !altar.IsUsed);
            Near<World.RelicPickup>(Hint.DiscoverRelic, at, NearDistance, relic => !relic.IsFragment && !relic.IsCollected);
            Near<World.RelicPickup>(Hint.DiscoverMapFragment, at, NearDistance, relic => relic.IsFragment && !relic.IsCollected);
            Near<World.UpgradeOrbPickup>(Hint.DiscoverUpgradeOrb, at, NearDistance);
            Near<World.ScrollPickup>(Hint.DiscoverScroll, at, NearDistance);
            Near<World.BreakableProp>(Hint.DiscoverBreakable, at, 0.75f * NearDistance);
        }

        private void Near<T>(Hint hint, Vector2 at, float distance, System.Func<T, bool> filter = null) where T : Component
        {
            if (Seen(hint) || queue.Contains(hint) || (hasCurrent && current == hint))
                return;
            foreach (var item in FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if (item == null || !item.gameObject.activeInHierarchy || (filter != null && !filter(item)))
                    continue;
                if (((Vector2)item.transform.position - at).sqrMagnitude <= distance * distance)
                {
                    Request(hint);
                    return;
                }
            }
        }

        // ---- Büyücü ----

        private MageCasting caster;
        private MageEcho echo;

        private void SubscribeMage()
        {
            caster = combat.GetComponent<MageCasting>();
            echo = combat.GetComponent<MageEcho>();
            if (caster == null)
                return;
            caster.Queue.Changed += OnQueueChanged;
            caster.Queue.Combined += OnCombined;
            caster.SpellCast += OnSpellCast;
            ElementMarks.AnyReacted += OnReacted;
        }

        private void UnsubscribeMage()
        {
            if (caster == null)
                return;
            caster.Queue.Changed -= OnQueueChanged;
            caster.Queue.Combined -= OnCombined;
            caster.SpellCast -= OnSpellCast;
            ElementMarks.AnyReacted -= OnReacted;
        }

        private void OnQueueChanged()
        {
            if (caster == null || caster.Queue.IsEmpty)
                return;
            // Telefonda ders penceresi oyun başında çıkar; ilk ok onu atlatmasın.
            if (!BlockAsWindow)
                Learned(Hint.MageStart);
            Request(Hint.MageElement);
            if (caster.Queue.IsFull)
                Request(Hint.MageRecipe);
        }

        private void OnCombined(int slot, MagicElement result)
        {
            Learned(Hint.MageTryCombine);
            Request(Hint.MageCombine);
        }

        /// <summary>Elementli ilk büyü atıldı: atmayı öğrendi; birleştirmeyi henüz görmediyse onu denemesi istenir.</summary>
        private void OnSpellCast(ElementSpell? spell, bool around)
        {
            if (!spell.HasValue)
                return;
            Learned(Hint.MageElement);
            if (!Seen(Hint.MageCombine))
                Request(Hint.MageTryCombine);
        }

        private void OnReacted(Gameplay.Combat.Health target, MagicElement reaction) => Request(Hint.MageReaction);

        private void Update() => Tick(Time.time);

        /// <summary>Zamanı ilerletir: tetikleri yoklar, sıradakini gösterir, soldurur (Update'ten; testlerde elle).</summary>
        public void Tick(float now)
        {
            lastNow = now;
            if (echo != null && echo.IsFull)
                Request(Hint.MageEcho);
            if (Application.isPlaying)
                ScanDiscoveries(now);
            // Büyücü rehberi: bölüm başlayınca element tuşları (bir element koyana dek ekranda kalır).
            if (caster != null)
            {
                if (startedAt < 0f)
                    startedAt = now;
                if (now - startedAt >= firstDelay)
                {
                    if (BlockAsWindow)
                        OfferMageWindow();
                    else
                        Request(Hint.MageStart);
                }
            }
            if (Applies)
            {
                if (startedAt < 0f)
                    startedAt = now;
                if (BlockAsWindow)
                    OfferBlockWindow();
                else if (now - startedAt >= firstDelay)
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
            {
                group.alpha = hasCurrent ? Alpha(now - shownAt, hideAt - shownAt) : 0f;
                // Yalnızca görünürken tıklanır; sönerken ve kapalıyken altındakine dokunulur.
                group.blocksRaycasts = group.interactable = hasCurrent && now < hideAt;
            }
        }

        // ---- Telefonda blok tanıtımı (SHA-162) ----

        public const string BlockWindowId = "lesson:block";

        /// <summary>
        /// Telefonda blok ipucu küçük kutuda değil, düşman tanıtımı gibi oyunu durduran pencerede (oyun akarken gözden
        /// kaçıyordu): kalkan ilk kez kendiliğinden kalktığı an açılır, portrede takılı kalkan.
        /// </summary>
        private static bool BlockAsWindow => Application.isPlaying && PlatformInfo.IsMobile;

        private EncounterScreen encounters;
        public const int BlockPortraitScale = 3;

        private void OfferBlockWindow()
        {
            if (Seen(Hint.Block) || combat == null || !combat.IsBlocking)
                return;
            if (encounters == null && (encounters = FindFirstObjectByType<EncounterScreen>(FindObjectsInactive.Include)) == null)
            {
                Request(Hint.Block);
                return;
            }
            // Portre: takılı kalkanın simgesi (16 px, 3 kat). Karakterin kendi sprite'ı ekipmansız gövde, kullanılmaz.
            var bar = FindFirstObjectByType<SkillBar>(FindObjectsInactive.Include);
            var icon = bar != null ? bar.IconOf(SkillBar.Shield) : null;
            encounters.Offer(new EncounterScreen.Encounter(BlockWindowId, Loc.Get("lesson.block.title"),
                Loc.Get("encounter.kind.lesson"), Loc.Get("hint.warrior.block.touch"), Loc.Get("lesson.block.tip"),
                icon, Color.white, BlockPortraitScale));
            Learned(Hint.Block);
        }

        public const string MageWindowId = "lesson:mage";

        /// <summary>
        /// Telefonda büyücünün oyun başı dersi (SHA-171): küçük kutu yerine kalkan dersi gibi oyunu durduran pencere;
        /// okun kendiliğinden atıldığını, çubuğun dolunca kendiliğinden patladığını, Element Yolu kartlarını ve ışınlanma
        /// tuşunu anlatır. Portrede takılı asa.
        /// </summary>
        private void OfferMageWindow()
        {
            if (Seen(Hint.MageLesson))
                return;
            if (encounters == null && (encounters = FindFirstObjectByType<EncounterScreen>(FindObjectsInactive.Include)) == null)
            {
                Request(Hint.MageStart);
                return;
            }
            var bar = FindFirstObjectByType<SkillBar>(FindObjectsInactive.Include);
            var icon = bar != null ? bar.IconOf(SkillBar.Sword) : null;
            encounters.Offer(new EncounterScreen.Encounter(MageWindowId, Loc.Get("lesson.mage.title"),
                Loc.Get("encounter.kind.lesson_mage"), Loc.Get("hint.mage.start.touch"), Loc.Get("lesson.mage.tip"),
                icon, Color.white, BlockPortraitScale));
            Learned(Hint.MageLesson);
            // Ders bunları anlatıyor: aynı şeyi söyleyen küçük kutular sonra çıkmasın.
            Learned(Hint.MageStart);
            Learned(Hint.MageElement);
            Learned(Hint.MageRecipe);
            Learned(Hint.MageTryCombine);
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
            hideAt = now + (hint == Hint.Block || hint == Hint.MageStart ? 2f * holdSeconds : holdSeconds);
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
                Hint.DiscoverBloodAltar => Loc.Format(key, Loc.Percent(World.BloodAltar.CostFraction)),
                _ => Loc.Get(key),
            };
        }
    }
}
