using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Çukura düşüş: karakter kontrolü kesilir. Önce kenarda tutunamayıp hafifçe sallanır ve çukurun ortasına kayar
    /// (SlipPart), sonra hızlanarak aşağı düşer: küçülür, biraz dönerek aşağı kayar ve karanlığa karışır (kararır,
    /// saydamlaşır). Düşerken rüzgâr sesi. Sonunda ölür.
    /// </summary>
    public class PitFall : MonoBehaviour
    {
        public const float Duration = 0.8f;
        /// <summary>Sürenin ilk bu kadarı kenarda sallanıp ortaya kayma.</summary>
        public const float SlipPart = 0.3f;
        /// <summary>Düşerken yaptığı dönüş (derece).</summary>
        public const float FallSpin = 120f;
        /// <summary>Düşerken çukurun içinde aşağı kayma (birim): derine iniyormuş gibi.</summary>
        public const float FallDrop = 0.35f;
        private const float WobbleDegrees = 12f;
        private const float WobbleSpeed = 40f;

        private Vector3 pitCenter;
        private Vector3 from;
        private Vector3 startScale;
        private Quaternion startRotation;
        private float startTime;
        private Health health;
        private bool finished;
        private SpriteRenderer[] renderers;
        private Color[] startColors;

        /// <summary>Düşüşün t (0..1) anındaki boyut çarpanı: kayarken tam, düşerken hızlanarak 0'a.</summary>
        public static float ScaleAt(float t)
        {
            var fall = FallProgress(t);
            return 1f - fall * fall;
        }

        /// <summary>Düşüş kısmının ilerlemesi (kayarken 0, sonda 1).</summary>
        public static float FallProgress(float t) => Mathf.Clamp01((Mathf.Clamp01(t) - SlipPart) / (1f - SlipPart));

        /// <summary>Renk çarpanı: düşerken kararır ve sonda kaybolur.</summary>
        public static Color TintAt(float t)
        {
            var fall = FallProgress(t);
            var light = 1f - fall * 0.85f;
            return new Color(light, light, light, 1f - fall * fall);
        }

        /// <summary>Dönme açısı: kayarken kenarda sallanır, düşerken FallSpin'e kadar döner.</summary>
        public static float AngleAt(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < SlipPart)
                return Mathf.Sin(t * WobbleSpeed) * WobbleDegrees * (1f - t / SlipPart);
            var fall = FallProgress(t);
            return fall * fall * FallSpin;
        }

        public static PitFall Begin(GameObject target, Vector3 center)
        {
            var fall = target.AddComponent<PitFall>();
            fall.pitCenter = new Vector3(center.x, center.y, target.transform.position.z);
            return fall;
        }

        private void Start()
        {
            from = transform.position;
            startScale = transform.localScale;
            startRotation = transform.rotation;
            startTime = Time.time;
            health = GetComponent<Health>();
            health.GrantInvulnerability(Duration + 1f);
            renderers = GetComponentsInChildren<SpriteRenderer>();
            startColors = new Color[renderers.Length];
            for (var i = 0; i < renderers.Length; i++)
                startColors[i] = renderers[i].color;

            if (TryGetComponent(out Rigidbody2D body))
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            Disable<PlayerInputReader>();
            Disable<PlayerCombat>();
            Disable<PlayerDodge>();
            Disable<PlayerMovement>();
            Disable<EnemyController>();
            SfxPlayer.Play(SfxId.PitFall, transform.position);
        }

        private void Disable<T>() where T : Behaviour
        {
            if (TryGetComponent(out T behaviour))
                behaviour.enabled = false;
        }

        private void Update()
        {
            if (finished)
                return;

            var t = (Time.time - startTime) / Duration;
            var slip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / SlipPart));
            var fall = FallProgress(t);
            transform.position = Vector3.Lerp(from, pitCenter, slip) + Vector3.down * (fall * fall * FallDrop);
            transform.localScale = startScale * ScaleAt(t);
            transform.rotation = startRotation * Quaternion.Euler(0f, 0f, AngleAt(t));
            var tint = TintAt(t);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].color = startColors[i] * tint;
            }
            if (t < 1f)
                return;

            finished = true;
            // Ölünce düşen parşömen çukurun içine değil, kenarına düşsün.
            transform.position = from;
            transform.rotation = startRotation;
            health.Kill();
        }
    }
}
