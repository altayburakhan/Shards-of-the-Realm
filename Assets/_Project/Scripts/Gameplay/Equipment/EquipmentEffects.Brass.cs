using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Pirinç takımı: Pirinç Kılıç'ın her vuruşu düşmanda 2 sn'lik Yankı izi bırakır; iz sürerken aynı düşmana tekrar vurulursa
    /// önceki vuruşun bir oranı kadar ek hasar verir ve vuruşun etkileri yeniden uygulanır (turuncuda yakındakilere de hasar).
    /// Mordan itibaren Z ile önüne geniş bir ses dalgası gönderir (hasar ve sersemletme). Pirinç Kalkan'la başarılı bloktan
    /// sonraki 2 sn içindeki ilk saldırı ana hedefe ek ses hasarı verir (maviden itibaren yakındakilere yarısı, mordan itibaren
    /// o savurmada vurulan herkese). Takımda yankı tetiklenince düşman bir süre saldıramaz.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float EchoSeconds = 2f;
        public const float EchoNearbyRadius = 1.5f;
        public const float CounterSeconds = 2f;
        public const float CounterSplashRadius = 1.5f;
        /// <summary>Ses dalgası (Z): menzil (birim), açı (derece), bekleme (sn).</summary>
        public const float SoundWaveRange = 3f;
        public const float SoundWaveArc = 140f;
        public const float SoundWaveCooldown = 8f;
        public const float SoundWaveFps = 16f;

        [Tooltip("Ses dalgasının (Z) kareleri (sağa doğru, çapa ortada).")]
        [SerializeField] private Sprite[] soundWaveFrames = new Sprite[0];

        private readonly Dictionary<Health, (float until, int dealt)> echoes = new Dictionary<Health, (float, int)>();
        private float counterUntil = float.NegativeInfinity;
        private int counterSwing = -1;
        private bool counterMainDone;
        private bool echoing;

        public Sprite[] SoundWaveFrames => soundWaveFrames;

        public void SetBrassFrames(Sprite[] wave) => soundWaveFrames = wave ?? new Sprite[0];

        /// <summary>Düşmanda yankı izi var mı?</summary>
        public bool HasEcho(Health target) => echoes.TryGetValue(target, out var echo) && Time.time < echo.until;

        /// <summary>Kalkanın karşı saldırısı bekliyor mu (bloktan sonra, henüz saldırılmadı)?</summary>
        public bool HasCounterReady => Time.time < counterUntil;

        private void BrassOnHit(Health target, int dealt)
        {
            CounterOnHit(target, dealt);
            var percent = Equipment.Effect(EquipmentEffect.EchoPercent);
            if (percent <= 0f || echoing)
                return;
            if (echoes.TryGetValue(target, out var echo) && Time.time < echo.until)
                TriggerEcho(target, echo.dealt, percent);
            echoes[target] = (Time.time + EchoSeconds, dealt);
        }

        /// <summary>Yankı: önceki vuruşun oranı kadar ek hasar, vuruşun etkileri yeniden; turuncuda yakındakilere hasar; takımda saldıramaz.</summary>
        private void TriggerEcho(Health target, int previous, float percent)
        {
            echoing = true;
            try
            {
                var extra = Mathf.Max(1, Mathf.RoundToInt(previous * percent));
                if (!target.IsDead)
                    target.TakeDamageOverTime(extra, gameObject);
                // Vuruşun etkileri (çürüme, yakma, yavaşlatma...) yeniden.
                OnSwordHit(target, extra);
                var nearby = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.EchoNearbyDamage));
                if (nearby > 0)
                {
                    MeleeHitScanner.FindTargets(target.transform.position, Vector2.right, EchoNearbyRadius, 360f, Faction.Enemy, targets);
                    foreach (var other in targets.ToArray())
                        if (other != target)
                            other.TakeDamageOverTime(nearby, gameObject);
                }
                var disarm = Equipment.SetEffect(EquipmentEffect.SetEchoDisarmSeconds);
                if (disarm > 0f && target.TryGetComponent(out EnemyController enemy))
                    enemy.Disarm(disarm);
                SfxPlayer.Play(SfxId.Echo, target.transform.position);
            }
            finally
            {
                echoing = false;
            }
        }

        /// <summary>Pirinç Kalkan: başarılı blok karşı saldırıyı hazırlar.</summary>
        private void BrassOnBlock()
        {
            if (Equipment.Effect(EquipmentEffect.CounterSoundPercent) > 0f)
                counterUntil = Time.time + CounterSeconds;
        }

        /// <summary>Yeni savurma: karşı saldırı hazırsa bu savurma onu kullanır.</summary>
        private void BrassOnAttack()
        {
            if (!HasCounterReady)
                return;
            counterUntil = float.NegativeInfinity;
            counterSwing = swingCount;
            counterMainDone = false;
        }

        private void CounterOnHit(Health target, int dealt)
        {
            if (counterSwing != swingCount || echoing)
                return;
            var percent = Equipment.Effect(EquipmentEffect.CounterSoundPercent);
            if (percent <= 0f)
                return;
            var spread = Equipment.Effect(EquipmentEffect.CounterSoundSpread) > 0f;
            if (counterMainDone && !spread)
                return;
            var extra = Mathf.Max(1, Mathf.RoundToInt(dealt * percent));
            if (!target.IsDead)
                target.TakeDamageOverTime(extra, gameObject);
            if (!counterMainDone && Equipment.Effect(EquipmentEffect.CounterSoundSplash) > 0f)
            {
                MeleeHitScanner.FindTargets(target.transform.position, Vector2.right, CounterSplashRadius, 360f, Faction.Enemy, targets);
                foreach (var other in targets.ToArray())
                    if (other != target)
                        other.TakeDamageOverTime(Mathf.Max(1, extra / 2), gameObject);
            }
            if (!counterMainDone)
                SfxPlayer.Play(SfxId.Echo, target.transform.position);
            counterMainDone = true;
        }

        /// <summary>Ses dalgası (Z): önündeki geniş konide hasar ve sersemletme. Vurulan sayısını döner.</summary>
        public int SoundWave(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.SoundWaveDamage));
            if (damage <= 0)
                return 0;
            var stun = Equipment.Effect(EquipmentEffect.SoundWaveStun);
            MeleeHitScanner.FindTargets(origin, aim, SoundWaveRange, SoundWaveArc, Faction.Enemy, targets);
            foreach (var target in targets.ToArray())
            {
                var direction = (Vector2)target.transform.position - origin;
                target.TakeDamage(new DamageInfo(damage, direction, 2f, gameObject).WithType(DamageType.Sound));
                if (stun > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                    stagger.Apply(direction.normalized * 2f, 0.15f, stun);
            }
            SfxPlayer.Play(SfxId.SoundWave, origin);
            if (soundWaveFrames.Length > 0)
                EffectFlipbook.Play(soundWaveFrames, origin, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, SoundWaveFps,
                    EffectMaterial, EquipmentVfx.SortingOrder);
            return targets.Count;
        }
    }
}
