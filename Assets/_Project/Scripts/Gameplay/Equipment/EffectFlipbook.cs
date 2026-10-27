using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Bir kez oynayıp kendini silen kare efekti (ör. buz dalgası): kareler fps ile akar, son kareden sonra nesne silinir.
    /// Karelerin çapası (efektin çıktığı yer) karenin ortasındadır; efekt sağa (+x) bakacak çizilir, angle ile çevrilir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class EffectFlipbook : MonoBehaviour
    {
        private Sprite[] frames = new Sprite[0];
        private float fps = 16f;
        private float elapsed;
        // 0'dan büyükse kareler bu kadar sn döngüyle oynar.
        private float loopSeconds;
        private SpriteRenderer spriteRenderer;

        public int Frame => Mathf.FloorToInt(elapsed * fps);
        public bool IsDone => loopSeconds > 0f ? elapsed >= loopSeconds : Frame >= frames.Length;

        /// <summary>Efekti position'da angle derece (0 = sağ) dönük oynatır.</summary>
        public static EffectFlipbook Play(Sprite[] frames, Vector2 position, float angle, float fps, Material material,
            int sortingOrder)
        {
            if (frames == null || frames.Length == 0)
                return null;
            var go = new GameObject("Effect", typeof(SpriteRenderer));
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            var flipbook = go.AddComponent<EffectFlipbook>();
            flipbook.frames = frames;
            flipbook.fps = fps;
            flipbook.spriteRenderer = go.GetComponent<SpriteRenderer>();
            flipbook.spriteRenderer.sortingOrder = sortingOrder;
            if (material != null)
                flipbook.spriteRenderer.sharedMaterial = material;
            flipbook.spriteRenderer.sprite = frames[0];
            return flipbook;
        }

        /// <summary>Kareleri parent'ın üstünde (onu izleyerek) seconds boyunca döngüyle oynatır (ör. alev halkası).</summary>
        public static EffectFlipbook PlayLoop(Sprite[] frames, Transform parent, float fps, float seconds, Material material,
            int sortingOrder)
        {
            var flipbook = Play(frames, parent.position, 0f, fps, material, sortingOrder);
            if (flipbook == null)
                return null;
            flipbook.transform.SetParent(parent, true);
            flipbook.loopSeconds = Mathf.Max(0.01f, seconds);
            return flipbook;
        }

        /// <summary>Zamanı ilerletir; bitince nesneyi siler (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            if (IsDone)
            {
                if (Application.isPlaying)
                    Destroy(gameObject);
                else
                    spriteRenderer.enabled = false;
                return;
            }
            spriteRenderer.sprite = frames[Frame % frames.Length];
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
