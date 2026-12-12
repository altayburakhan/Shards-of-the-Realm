using System;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Oyuncunun iksirleri: en fazla Capacity can iksiri taşır (varsayılan DefaultCapacity; ileride kalıcı gelişimlerle
    /// SetCapacity ile artar), run StartCount ile başlar. Q (PlayerInputReader) ile içilir:
    /// azami canın HealFraction'ı kadar iyileştirir (yukarı yuvarlanır); can doluyken içilmez (boşa gitmesin), iki iksir
    /// arasında CooldownSeconds. Yerden alınan iksir (PotionPickup) kemer doluysa yerde kalır.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PotionBelt : MonoBehaviour
    {
        public const int DefaultCapacity = 1;
        public const int StartCount = 1;
        public const float HealFraction = 0.15f;
        public const float CooldownSeconds = 1f;

        [SerializeField] private int count = StartCount;
        [SerializeField] private int capacity = DefaultCapacity;

        private float readyAt;
        private Health health;

        /// <summary>İksir sayısı değişti (yeni sayı).</summary>
        public event Action<int> Changed;

        public int Count => count;
        public int Capacity => capacity;
        public bool IsFull => count >= capacity;
        public float CooldownRemaining => Mathf.Max(0f, readyAt - Time.time);

        private Health Health => health != null ? health : health = GetComponent<Health>();

        /// <summary>
        /// Telefonda (SHA-233) iksir taşınmaz: yerdeki iksirin üstüne gelince hemen içilir; kemer boş başlar. PC'de kemer.
        /// </summary>
        public static bool DrinksOnPickup => Core.MobileTuning.Active;

        private void Awake()
        {
            if (DrinksOnPickup)
                count = 0;
        }

        /// <summary>Kemerden düşmeden hemen içer (beklemesiz); can doluysa içmez. İyileşen can (içilmediyse 0).</summary>
        public int DrinkNow()
        {
            if (Health == null || Health.IsDead || Health.Current >= Health.Max)
                return 0;
            var healed = Health.Heal(HealFor(Health.Max));
            SfxPlayer.Play(SfxId.Regen, transform.position);
            return healed;
        }

        /// <summary>İyileşen can: azami canın HealFraction'ı, yukarı yuvarlanır (100 × 0.15 kayan noktada 15.000001 olup 16'ya
        /// yuvarlanmasın diye önce binde birlere yuvarlanır).</summary>
        public static int HealFor(int maxHealth) =>
            Mathf.Max(1, Mathf.CeilToInt(Mathf.Round(maxHealth * HealFraction * 1000f) / 1000f));

        /// <summary>Kemer dolu değilse bir iksir ekler.</summary>
        public bool TryAdd()
        {
            if (IsFull)
                return false;
            count++;
            Changed?.Invoke(count);
            return true;
        }

        /// <summary>İksir varsa, can dolu değilse ve bekleme bittiyse içer; iyileşen can (içilmediyse 0).</summary>
        public int TryDrink()
        {
            if (count <= 0 || Health == null || Health.IsDead || Health.Current >= Health.Max || Time.time < readyAt)
                return 0;
            count--;
            readyAt = Time.time + CooldownSeconds;
            var healed = Health.Heal(HealFor(Health.Max));
            SfxPlayer.Play(SfxId.Regen, transform.position);
            Changed?.Invoke(count);
            return healed;
        }

        /// <summary>Kemerin taşıyabileceği iksir sayısını değiştirir (en az 1); fazlası atılır.</summary>
        public void SetCapacity(int value)
        {
            capacity = Mathf.Max(1, value);
            if (count > capacity)
            {
                count = capacity;
                Changed?.Invoke(count);
            }
        }

        /// <summary>Sandbox ve testler için: sayıyı doğrudan ayarlar (0..Capacity).</summary>
        public void SetCount(int value)
        {
            count = Mathf.Clamp(value, 0, Capacity);
            Changed?.Invoke(count);
        }
    }
}
