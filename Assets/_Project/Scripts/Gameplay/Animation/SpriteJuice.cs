using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Sprite'a kare çizmeden canlılık katar (SHA-106):
    /// Punch: vuruşta yana basılıp sönümlü yayla toparlanır (HitFlash çağırır).
    /// Nefes: tek kareli bekleme çizimi olanlar (çoğu düşman) dururken yavaşça göğüs şişirip indirir; heykel gibi donmaz.
    /// İkisi de ayakları yerde tutar (sprite'ların pivotu ortada; ölçek alt kenara göre uygulanır). Başka bir betik
    /// ölçeği ya da konumu değiştirirse (elit kurulumu, hamle büyümesi) onun değeri taban alınır.
    /// HitFlash çalışma anında ekler; prefab gerekmez.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class SpriteJuice : MonoBehaviour
    {
        /// <summary>Vuruş anında genişlik/yükseklik çarpanı (yana basılma).</summary>
        public static readonly Vector2 PunchScale = new Vector2(1.18f, 0.84f);
        /// <summary>Basılmanın yaylanarak geçtiği süre (sn).</summary>
        public const float PunchSeconds = 0.16f;
        /// <summary>Nefesin boyu: yükseklik en çok bu kadar uzar (genişlik yarısı kadar daralır).</summary>
        public const float BreathAmount = 0.035f;
        /// <summary>Bir nefesin süresi (sn).</summary>
        public const float BreathSeconds = 1.6f;

        private SpriteRenderer target;
        private SpriteFrameAnimator animator;
        private float punchStart = float.NegativeInfinity;
        private float breathOffset;
        private bool applied;
        private Vector3 baseScale;
        private Vector3 basePosition;
        private Vector3 writtenScale;
        private Vector3 writtenPosition;

        public void Configure(SpriteRenderer renderer, SpriteFrameAnimator frames)
        {
            target = renderer;
            animator = frames;
        }

        public void Punch() => punchStart = Time.time;

        /// <summary>1'den başlayıp sönümlü salınımla 0'a inen eğri (bir kez karşı yöne taşar: yaylanma).</summary>
        public static float PunchCurve(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t) * (1f - t);
        }

        /// <summary>0..1 arası yumuşak nefes (0: boş, 1: dolu).</summary>
        public static float BreathCurve(float time) => 0.5f - 0.5f * Mathf.Cos(time / BreathSeconds * Mathf.PI * 2f);

        private void Awake() => breathOffset = Random.value * BreathSeconds;

        private bool Breathes =>
            animator != null && (animator.IdleFrameCount == 1 || animator.IdleFrameCount == Facing8.Count) &&
            !animator.IsRunning && !animator.IsPlayingClip;

        private void LateUpdate()
        {
            if (target == null)
                return;
            var sprite = target.transform;

            var sx = 1f;
            var sy = 1f;
            var t = (Time.time - punchStart) / PunchSeconds;
            if (t >= 0f && t < 1f)
            {
                var squash = PunchCurve(t);
                sx *= 1f + (PunchScale.x - 1f) * squash;
                sy *= 1f + (PunchScale.y - 1f) * squash;
            }
            if (Breathes)
            {
                var breath = BreathCurve(Time.time + breathOffset) * BreathAmount;
                sy *= 1f + breath;
                sx *= 1f - breath * 0.5f;
            }

            // Taban: son yazdığımız değer değiştiyse başkası yazmıştır; onunkini al.
            if (!applied || sprite.localScale != writtenScale)
                baseScale = sprite.localScale;
            if (!applied || sprite.localPosition != writtenPosition)
                basePosition = sprite.localPosition;

            if (Mathf.Approximately(sx, 1f) && Mathf.Approximately(sy, 1f))
            {
                if (applied)
                {
                    sprite.localScale = baseScale;
                    sprite.localPosition = basePosition;
                    applied = false;
                }
                return;
            }

            writtenScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);
            // Ayaklar yerinde: alt kenarın kayması kadar yukarı/aşağı kaydır.
            var bottom = target.sprite != null ? target.sprite.bounds.min.y : 0f;
            writtenPosition = basePosition + new Vector3(0f, bottom * baseScale.y * (1f - sy), 0f);
            sprite.localScale = writtenScale;
            sprite.localPosition = writtenPosition;
            applied = true;
        }

        private void OnDisable()
        {
            if (applied && target != null)
            {
                if (target.transform.localScale == writtenScale)
                    target.transform.localScale = baseScale;
                if (target.transform.localPosition == writtenPosition)
                    target.transform.localPosition = basePosition;
            }
            applied = false;
            punchStart = float.NegativeInfinity;
        }
    }
}
