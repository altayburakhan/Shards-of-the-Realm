using System;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Gerilim (savaşçı): kalkanla bloklanan vuruşun kesilen hasarı bara dolar; vuruştan hemen önce kaldırılan kalkan
    /// (kusursuz blok) PerfectMultiplier katı doldurur. Sınır azami canın CapFraction'ı (CapBonus ile büyür). Son dolmadan
    /// DecayDelay saniye sonra her saniye kalanın DecayPerSecond'ı kadar erir. Kalkan Darbesi (ShieldBash) hepsini harcar.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat), typeof(Health))]
    public class PlayerGrit : MonoBehaviour
    {
        [Tooltip("Gerilim sınırı: azami canın bu oranı (0.5 = %50).")]
        [SerializeField, Range(0.05f, 2f)] private float capFraction = 0.5f;
        [Tooltip("Son dolmadan bu kadar saniye sonra erimeye başlar.")]
        [SerializeField, Min(0f)] private float decayDelay = 4f;
        [Tooltip("Erirken her saniye kalanın bu oranı gider (0.3 = %30).")]
        [SerializeField, Range(0f, 1f)] private float decayPerSecond = 0.3f;
        [Tooltip("Kusursuz blokta (kalkan vuruştan hemen önce kalktıysa) kesilen hasarın bu katı dolar.")]
        [SerializeField, Min(1f)] private float perfectMultiplier = 2f;

        private PlayerCombat combat;
        private Health health;
        private float lastGainAt = float.NegativeInfinity;

        /// <summary>Şu anki Gerilim.</summary>
        public float Current { get; private set; }

        /// <summary>Sınırı büyüten oran (Sağlam Kalkan 3. kademe: 0.25 = sınır %25 büyük).</summary>
        public float CapBonus { get; set; }

        /// <summary>Bloktan dolan Gerilimi büyüten oran (Sağlam Kalkan: 0.2 = %20 fazla).</summary>
        public float GainBonus { get; set; }

        public float CapFraction => capFraction;
        public float DecayDelay => decayDelay;
        public float DecayPerSecond => decayPerSecond;
        public float PerfectMultiplier => perfectMultiplier;

        /// <summary>Sınır: azami canın CapFraction'ı × (1 + CapBonus).</summary>
        public float Max => (health != null ? health.Max : 100) * capFraction * (1f + Mathf.Max(0f, CapBonus));

        /// <summary>Barın dolu oranı (0..1).</summary>
        public float Fraction => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;

        /// <summary>Gerilim değişti (HUD).</summary>
        public event Action Changed;

        /// <summary>Gerilim ekler (sınırı geçmez) ve erimeyi yeniden geciktirir.</summary>
        public void Add(float amount)
        {
            if (amount <= 0f)
                return;
            Current = Mathf.Min(Max, Current + amount);
            lastGainAt = Time.time;
            Changed?.Invoke();
        }

        /// <summary>Barı doldurur (Kusursuz Blok 3. kademe).</summary>
        public void Fill() => Add(Max);

        /// <summary>Hepsini harcar; harcanan miktarı döner.</summary>
        public float Spend()
        {
            var spent = Current;
            if (spent <= 0f)
                return 0f;
            Current = 0f;
            Changed?.Invoke();
            return spent;
        }

        /// <summary>Kesilen hasardan dolan miktar (kusursuz blokta katı; GainBonus kadar fazla).</summary>
        public float GainFor(int prevented, bool perfect) =>
            Mathf.Max(0, prevented) * (perfect ? perfectMultiplier : 1f) * (1f + Mathf.Max(0f, GainBonus));

        /// <summary>Erime (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime, float now)
        {
            if (Current <= 0f || now - lastGainAt < decayDelay)
                return;
            Current *= Mathf.Max(0f, 1f - decayPerSecond * deltaTime);
            if (Current < 0.5f)
                Current = 0f;
            Changed?.Invoke();
        }

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (combat == null)
                Awake();
            combat.BlockAbsorbed += OnBlockAbsorbed;
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.BlockAbsorbed -= OnBlockAbsorbed;
        }

        private void OnBlockAbsorbed(int prevented, bool perfect) => Add(GainFor(prevented, perfect));

        private void Update() => Tick(Time.deltaTime, Time.time);
    }
}
