using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Kare kare sprite animasyonu: gövde hareket ediyorsa koşma, duruyorsa bekleme kareleri oynar.
    /// Koşma hızı gerçek hıza göre değişir (yavaşlayınca adımlar yavaşlar, hız yükseltmesinde hızlanır).
    /// Bunların üstüne geçici bir klip oynatılabilir: PlayOnce (ör. kılıç savurma, bir kez) veya Hold
    /// (ör. kalkan tutma, bırakılana kadar döner). Yönü (flipX) başka bileşenler belirler; burası yalnızca kareyi seçer.
    /// </summary>
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [Tooltip("İsteğe bağlı ikinci katman (ör. kılıç izi): klipte verilen kareleri gövdeyle aynı anda gösterir.")]
        [SerializeField] private SpriteRenderer overlay;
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
        private Sprite[] clip;
        private Sprite[] clipOverlay;
        private float clipFps;
        private bool clipLoops;
        private float clipPhase;

        public bool IsRunning { get; private set; }
        public int FrameIndex => Mathf.FloorToInt(phase);
        public bool IsPlayingClip => clip != null;
        public SpriteRenderer Overlay => overlay;

        public void SetOverlay(SpriteRenderer renderer)
        {
            overlay = renderer;
            if (overlay != null)
                overlay.sprite = null;
        }

        /// <summary>
        /// Klibi baştan bir kez oynatır; bitince koşma/beklemeye döner.
        /// overlayFrames verilirse ikinci katmanda aynı kare sırasıyla oynar (boş kare = o anda iz yok).
        /// </summary>
        public void PlayOnce(Sprite[] frames, float fps, Sprite[] overlayFrames = null)
        {
            if (frames == null || frames.Length == 0)
                return;
            clip = frames;
            clipOverlay = overlayFrames;
            clipFps = fps;
            clipLoops = false;
            clipPhase = 0f;
            Show(clip, 0);
        }

        /// <summary>StopHold çağrılana kadar klibi döngüde oynatır (zaten oynuyorsa baştan başlatmaz).</summary>
        public void Hold(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0 || (clip == frames && clipLoops))
                return;
            clip = frames;
            clipOverlay = null;
            clipFps = fps;
            clipLoops = true;
            clipPhase = 0f;
            Show(clip, 0);
        }

        public void StopHold()
        {
            if (clipLoops)
                clip = null;
        }

        public void Configure(SpriteRenderer renderer, Sprite[] idle, Sprite[] run)
        {
            target = renderer;
            idleFrames = idle ?? new Sprite[0];
            runFrames = run ?? new Sprite[0];
            if (target != null && idleFrames.Length > 0)
                target.sprite = idleFrames[0];
        }

        /// <summary>Koşu kare hızı: gerçek hız / referans hız oranında (0.5x - 2x arası).</summary>
        public static float RunFps(float baseFps, float speed, float reference) =>
            reference <= 0f ? baseFps : baseFps * Mathf.Clamp(speed / reference, 0.5f, 2f);

        /// <summary>Kare ilerletir; sayıyı karelere sardırır.</summary>
        public static float Advance(float phase, float fps, float deltaTime, int frameCount) =>
            frameCount <= 0 ? 0f : Mathf.Repeat(phase + fps * deltaTime, frameCount);

        private void Awake()
        {
            body = GetComponentInParent<Rigidbody2D>();
            if (target == null)
                target = GetComponentInChildren<SpriteRenderer>();
        }

        public SpriteRenderer Target => target;

        private void Update()
        {
            var speed = body != null ? body.linearVelocity.magnitude : 0f;
            Tick(Time.deltaTime, speed);
        }

        /// <summary>Bir kare ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime, float speed)
        {
            if (target == null)
                return;

            if (clip != null && UpdateClip(deltaTime))
                return;
            HideOverlay();

            var running = speed > runThreshold && runFrames.Length > 0;
            if (running != IsRunning)
            {
                IsRunning = running;
                // Koşuya geçince ilk adım hemen görünsün (0. kare duruşa benzer).
                phase = running ? 1f % runFrames.Length : 0f;
            }

            var frames = running ? runFrames : idleFrames;
            if (frames.Length == 0)
                return;

            var fps = running ? RunFps(runFps, speed, referenceSpeed) : idleFps;
            phase = Advance(phase, fps, deltaTime, frames.Length);
            Show(frames, FrameIndex);
        }

        /// <summary>Klip sürüyorsa kareyi gösterir ve true döner; tek seferlik klip bitince false.</summary>
        private bool UpdateClip(float deltaTime)
        {
            clipPhase += clipFps * deltaTime;
            if (!clipLoops)
            {
                // Son kare yarım kare daha ekranda kalır: art arda gelen klip (ör. kombo) zamanlaması bir kare
                // kaysa bile arada bekleme karesi görünmesin.
                if (clipPhase >= clip.Length + OnceTailFrames)
                {
                    clip = null;
                    clipOverlay = null;
                    return false;
                }
                Show(clip, Mathf.FloorToInt(clipPhase));
                return true;
            }

            clipPhase = Mathf.Repeat(clipPhase, clip.Length);
            Show(clip, Mathf.FloorToInt(clipPhase));
            return true;
        }

        private void Show(Sprite[] frames, int index)
        {
            index = Mathf.Clamp(index, 0, frames.Length - 1);
            target.sprite = frames[index];
            if (overlay == null)
                return;
            overlay.sprite = frames == clip && clipOverlay != null && index < clipOverlay.Length ? clipOverlay[index] : null;
        }

        private void HideOverlay()
        {
            if (overlay != null)
                overlay.sprite = null;
        }
    }
}
