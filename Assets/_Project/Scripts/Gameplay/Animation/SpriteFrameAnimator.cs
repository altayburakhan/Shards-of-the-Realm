using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Kare kare sprite animasyonu: gövde hareket ediyorsa koşma, duruyorsa bekleme kareleri oynar.
    /// Koşma hızı gerçek hıza göre değişir (yavaşlayınca adımlar yavaşlar, hız yükseltmesinde hızlanır).
    /// Kareler 8 yönlü olabilir (Facing8 sırasıyla, yön başına eşit sayıda): Direction hangi yönün gösterileceğini seçer.
    /// Bunların üstüne geçici bir klip oynatılabilir: PlayOnce (ör. kılıç savurma, bir kez) veya Hold
    /// (ör. kalkan tutma; bırakılana kadar sürer, istenirse son karede donar). Klip sürerken yön değişirse
    /// SetClipFrames ile aynı karede yeni yönün resmine geçilir.
    /// Tek seferlik klibe "koşarken" kareleri de verilebilir: gövde koşarken klip karesi o anki koşu adımıyla eşleşen
    /// birleşik kareden seçilir (üst gövde saldırır, bacaklar koşar); koşu adımı klip boyunca ilerlemeye devam eder.
    /// Tek seferlik klibin kareleri kendi sürelerinde de akabilir (ör. balta yavaşlayarak kalkar, iniş karesi bir an
    /// ekranda kalır, toparlanış yavaşlar).
    /// </summary>
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [Tooltip("Bekleme kareleri; 8 yönlüyse Facing8 sırasıyla art arda.")]
        [SerializeField] private Sprite[] idleFrames = new Sprite[0];
        [SerializeField] private Sprite[] runFrames = new Sprite[0];
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float runFps = 10f;
        [Tooltip("Bu hızda koşu tam runFps ile oynar.")]
        [SerializeField] private float referenceSpeed = 5f;
        [Tooltip("Bundan yavaşken duruyor sayılır.")]
        [SerializeField] private float runThreshold = 0.1f;

        /// <summary>Tek seferlik klibin son karesinin fazladan ekranda kaldığı süre (kare cinsinden).</summary>
        public const float OnceTailFrames = 0.5f;

        private Rigidbody2D body;
        private float phase;
        private Sprite[][] idleByDirection;
        private Sprite[][] runByDirection;
        private Sprite[] clip;
        private Sprite[] clipMoving;
        private float clipFps;
        private float[] clipFrameSeconds;
        private bool clipLoops;
        private bool clipFreezes;
        private float clipPhase;
        private float clipDelay;
        private int clipHoldFrame;

        private float frozenUntil = float.NegativeInfinity;

        /// <summary>
        /// Vuruş duraklaması (hit-stop): animasyon seconds boyunca o karede durur, sonra kaldığı yerden sürer. Darbenin
        /// "oturduğu" hissini verir; oyunun geri kalanı durmaz.
        /// </summary>
        public void Freeze(float seconds)
        {
            frozenUntil = Mathf.Max(frozenUntil, Time.time + Mathf.Max(0f, seconds));
        }

        public bool IsRunning { get; private set; }
        public int FrameIndex => Mathf.FloorToInt(phase);
        public bool IsPlayingClip => clip != null;
        public bool IsHolding => clip != null && clipLoops;
        public SpriteRenderer Target => target;
        public int IdleFrameCount => idleFrames.Length;

        /// <summary>Gösterilen yön (Facing8). Kareler yönsüzse etkisizdir.</summary>
        public int Direction { get; set; } = Facing8.South;

        public void Configure(SpriteRenderer renderer, Sprite[] idle, Sprite[] run)
        {
            target = renderer;
            idleFrames = idle ?? new Sprite[0];
            runFrames = run ?? new Sprite[0];
            idleByDirection = null;
            runByDirection = null;
            var first = Current(idleFrames, ref idleByDirection);
            if (target != null && first.Length > 0)
                target.sprite = first[0];
        }

        /// <summary>Koşu kare hızı ve bu hızın tam oynadığı yürüme hızı (ör. yavaş iskelet de adımlarını tam atsın).</summary>
        public void SetRunSpeed(float fps, float reference)
        {
            runFps = Mathf.Max(0f, fps);
            referenceSpeed = Mathf.Max(0f, reference);
        }

        /// <summary>
        /// Klibi baştan bir kez oynatır; bitince koşma/beklemeye döner. movingFrames verilirse (klip karesi x koşu karesi,
        /// sıra: klip karesi * koşu sayısı + koşu karesi) gövde koşarken bunlar gösterilir.
        /// </summary>
        public void PlayOnce(Sprite[] frames, float fps, Sprite[] movingFrames = null) => PlayOnce(frames, fps, 0f, movingFrames);

        /// <summary>
        /// Klibin ilk karesini holdSeconds boyunca tutar, sonra klibi fps ile bir kez oynatır (ör. düşman saldırısı:
        /// hazırlıkta silah kalkık bekler, savurma hızlı akar).
        /// </summary>
        public void PlayOnce(Sprite[] frames, float fps, float holdSeconds, Sprite[] movingFrames = null) =>
            PlayOnce(frames, fps, holdSeconds, 0, movingFrames);

        /// <summary>
        /// Klibi holdFrame'e kadar fps ile oynatır, o karede holdSeconds bekler, sonra devam eder (ör. boss kılıcı
        /// kaldırır, uyarı boyunca havada tutar, sonra indirir).
        /// </summary>
        public void PlayOnce(Sprite[] frames, float fps, float holdSeconds, int holdFrame, Sprite[] movingFrames = null) =>
            PlayOnce(frames, fps, null, holdSeconds, holdFrame, movingFrames);

        /// <summary>
        /// PlayOnce gibi, ama her kare frameSeconds'taki süresince görünür (eksik ya da boşsa 1/fps).
        /// </summary>
        public void PlayOnce(Sprite[] frames, float fps, float[] frameSeconds, float holdSeconds, int holdFrame,
            Sprite[] movingFrames = null)
        {
            if (frames == null || frames.Length == 0)
                return;
            clipFrameSeconds = frameSeconds != null && frameSeconds.Length > 0 ? frameSeconds : null;
            clipDelay = Mathf.Max(0f, holdSeconds);
            clipHoldFrame = Mathf.Clamp(holdFrame, 0, frames.Length - 1);
            clip = frames;
            clipMoving = MovingFor(frames, movingFrames);
            clipFps = fps;
            clipLoops = false;
            clipFreezes = false;
            clipPhase = 0f;
            Show(clip, 0);
        }

        /// <summary>
        /// StopHold çağrılana kadar klibi oynatır. freezeOnLast: bir kez oynayıp son karede durur (ör. kalkan kalkar ve öyle kalır);
        /// değilse döngüde döner. Aynı klip zaten tutuluyorsa baştan başlatmaz.
        /// movingFrames verilirse (bkz. PlayOnce) gövde koşarken bunlar gösterilir: üst gövde klipte, bacaklar koşuda.
        /// startOnLast: son kareden başlar (ör. kalkan vuruşundan sonra kalkan yeniden kalkmasın, kalkık kalsın).
        /// </summary>
        public void Hold(Sprite[] frames, float fps, bool freezeOnLast = false, Sprite[] movingFrames = null,
            bool startOnLast = false)
        {
            if (frames == null || frames.Length == 0 || (clip == frames && clipLoops))
                return;
            clipDelay = 0f;
            clipHoldFrame = 0;
            clipFrameSeconds = null;
            clip = frames;
            clipMoving = MovingFor(frames, movingFrames);
            clipFps = fps;
            clipLoops = true;
            clipFreezes = freezeOnLast;
            clipPhase = startOnLast ? frames.Length - 1 : 0f;
            Show(clip, ClipIndex());
        }

        /// <summary>Süren klibin karelerini (ör. başka yön) değiştirir; kaldığı kareden devam eder.</summary>
        public void SetClipFrames(Sprite[] frames, Sprite[] movingFrames = null)
        {
            if (clip == null || frames == null || frames.Length == 0 || (clip == frames && clipMoving == MovingFor(frames, movingFrames)))
                return;
            clip = frames;
            clipMoving = MovingFor(frames, movingFrames);
            Show(clip, ClipIndex());
        }

        /// <summary>Birleşik koşu kareleri klibe uyuyorsa (klip karesi başına eşit sayıda) onlar, değilse null.</summary>
        private static Sprite[] MovingFor(Sprite[] frames, Sprite[] movingFrames) =>
            movingFrames != null && movingFrames.Length > 0 && movingFrames.Length % frames.Length == 0 ? movingFrames : null;

        public void StopHold()
        {
            if (clipLoops)
                clip = null;
        }

        /// <summary>Koşu kare hızı: gerçek hız / referans hız oranında (0.5x - 2x arası).</summary>
        public static float RunFps(float baseFps, float speed, float reference) =>
            reference <= 0f ? baseFps : baseFps * Mathf.Clamp(speed / reference, 0.5f, 2f);

        /// <summary>Kare ilerletir; sayıyı karelere sardırır.</summary>
        public static float Advance(float phase, float fps, float deltaTime, int frameCount) =>
            frameCount <= 0 ? 0f : Mathf.Repeat(phase + fps * deltaTime, frameCount);

        /// <summary>
        /// Klip karesini deltaTime kadar ilerletir: kare süreleri verilmişse her kare kendi süresinde (eksik kareler
        /// için son süre), yoksa fps ile.
        /// </summary>
        public static float AdvanceTimed(float phase, float fps, float deltaTime, float[] frameSeconds)
        {
            if (frameSeconds == null || frameSeconds.Length == 0)
                return phase + fps * deltaTime;
            while (deltaTime > 0f)
            {
                var frame = Mathf.FloorToInt(phase);
                var seconds = Mathf.Max(0.0001f, frameSeconds[Mathf.Clamp(frame, 0, frameSeconds.Length - 1)]);
                var left = (frame + 1 - phase) * seconds;
                if (deltaTime < left)
                    return phase + deltaTime / seconds;
                phase = frame + 1;
                deltaTime -= left;
            }
            return phase;
        }

        /// <summary>Klip başından frame karesinin görünmesine kadar geçen süre (kare süreleri ya da fps ile).</summary>
        public static float SecondsUntilFrame(int frame, float fps, float[] frameSeconds)
        {
            if (frameSeconds == null || frameSeconds.Length == 0)
                return fps > 0f ? frame / fps : 0f;
            var total = 0f;
            for (var i = 0; i < frame; i++)
                total += frameSeconds[Mathf.Min(i, frameSeconds.Length - 1)];
            return total;
        }

        /// <summary>Birleşik "koşarken" karelerinde klip karesi ile koşu karesinin sırası.</summary>
        public static int MovingFrameIndex(int clipIndex, int runIndex, int runCount) => clipIndex * runCount + runIndex;

        /// <summary>Tutulan klibin karesi: döngüde sarar, donan klipte son karede kalır.</summary>
        public static int HoldFrameIndex(float clipPhase, int frameCount, bool freezeOnLast) =>
            frameCount <= 0 ? 0
            : freezeOnLast ? Mathf.Min(Mathf.FloorToInt(clipPhase), frameCount - 1)
            : Mathf.FloorToInt(Mathf.Repeat(clipPhase, frameCount));

        private void Awake()
        {
            body = GetComponentInParent<Rigidbody2D>();
            if (target == null)
                target = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            // Vuruş duraklaması: kare bir an yerinde kalır (SHA-106).
            if (Time.time < frozenUntil)
                return;
            var speed = body != null ? body.linearVelocity.magnitude : 0f;
            Tick(Time.deltaTime, speed);
        }

        /// <summary>Bir kare ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime, float speed)
        {
            if (target == null)
                return;

            // Koşu/bekleme adımı klip sırasında da ilerler: saldırı bitince koşu kaldığı yerden sürer.
            var frames = AdvanceBase(deltaTime, speed);
            if (clip != null && UpdateClip(deltaTime))
                return;

            if (frames.Length > 0)
                Show(frames, FrameIndex);
        }

        private Sprite[] AdvanceBase(float deltaTime, float speed)
        {
            var running = speed > runThreshold && runFrames.Length > 0;
            var frames = running ? Current(runFrames, ref runByDirection) : Current(idleFrames, ref idleByDirection);
            if (running != IsRunning)
            {
                IsRunning = running;
                // Koşuya geçince ilk adım hemen görünsün (0. kare duruşa benzer).
                phase = running && frames.Length > 0 ? 1f % frames.Length : 0f;
            }
            if (frames.Length == 0)
                return frames;

            var fps = running ? RunFps(runFps, speed, referenceSpeed) : idleFps;
            phase = Advance(phase, fps, deltaTime, frames.Length);
            return frames;
        }

        /// <summary>8 yönlüyse Direction'ın kareleri, değilse dizinin tamamı.</summary>
        private Sprite[] Current(Sprite[] all, ref Sprite[][] byDirection)
        {
            if (all.Length < Facing8.Count || all.Length % Facing8.Count != 0)
                return all;
            byDirection ??= Facing8.SliceAll(all);
            return byDirection[Mathf.Clamp(Direction, 0, Facing8.Count - 1)];
        }

        private int ClipIndex() =>
            clipLoops ? HoldFrameIndex(clipPhase, clip.Length, clipFreezes) : Mathf.FloorToInt(clipPhase);

        /// <summary>Klip sürüyorsa kareyi gösterir ve true döner; tek seferlik klip bitince false.</summary>
        private bool UpdateClip(float deltaTime)
        {
            if (clipDelay > 0f)
            {
                // Önce bekleme karesine kadar oynar, sonra orada bekler.
                if (clipPhase < clipHoldFrame)
                    clipPhase = Mathf.Min(AdvanceTimed(clipPhase, clipFps, deltaTime, clipFrameSeconds), clipHoldFrame);
                else
                    clipDelay -= deltaTime;
                Show(clip, Mathf.FloorToInt(clipPhase));
                return true;
            }
            clipPhase = clipLoops ? clipPhase + clipFps * deltaTime : AdvanceTimed(clipPhase, clipFps, deltaTime, clipFrameSeconds);
            // Son kare yarım kare daha ekranda kalır: art arda gelen klip (ör. kombo) zamanlaması bir kare
            // kaysa bile arada bekleme karesi görünmesin.
            if (!clipLoops && clipPhase >= clip.Length + OnceTailFrames)
            {
                clip = null;
                clipMoving = null;
                return false;
            }
            var index = Mathf.Clamp(ClipIndex(), 0, clip.Length - 1);
            if (clipMoving != null && IsRunning)
            {
                var runCount = clipMoving.Length / clip.Length;
                target.sprite = clipMoving[MovingFrameIndex(index, FrameIndex % runCount, runCount)];
                return true;
            }
            Show(clip, index);
            return true;
        }

        private void Show(Sprite[] frames, int index)
        {
            index = Mathf.Clamp(index, 0, frames.Length - 1);
            target.sprite = frames[index];
        }
    }
}
