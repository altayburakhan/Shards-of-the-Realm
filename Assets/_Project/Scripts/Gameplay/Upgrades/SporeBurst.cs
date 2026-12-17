using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Spor Patlaması (Tapınak Kristali'nin açtığı yetenek, SHA-286): bir düşman ölünce Chance olasılıkla yerinde
    /// altın-yeşil bir spor bulutu patlar (SporeCloud.SpawnFriendly). Bulut içindeki düşmanları her 0.5 sn saldırı
    /// hasarının Damage oranı kadar zehirler. Bulutta ölen düşman da zar atar: sürüde zincirleme patlar. İki sınıfta da
    /// aynı (kılıç, büyü, zehir: ölümün kaynağı fark etmez). Değerleri PlayerUpgrades yazar.
    /// </summary>
    public class SporeBurst : MonoBehaviour
    {
        /// <summary>Puf kareleri (Resources; CrystalShardsBuilder hayalet pufu kopyalar).</summary>
        public const string PuffFramesPath = "Effects/SporeBurst";
        /// <summary>Aynı anda en çok bu kadar bulut: büyük sürüde ekran dolmasın.</summary>
        public const int MaxClouds = 6;

        private static Sprite[] puffFrames;
        private static Material puffMaterial;

        public float Chance { get; private set; }
        public float Damage { get; private set; }
        public float Radius { get; private set; } = SporeCloud.Radius;
        private float attackDamage;

        public void Configure(float chance, float damage, float extraRadius, float playerAttackDamage)
        {
            Chance = Mathf.Clamp01(chance);
            Damage = Mathf.Max(0f, damage);
            Radius = SporeCloud.Radius + Mathf.Max(0f, extraRadius);
            attackDamage = Mathf.Max(1f, playerAttackDamage);
        }

        /// <summary>Bulutun tık hasarı (en az 1).</summary>
        public int TickDamage => Mathf.Max(1, Mathf.RoundToInt(attackDamage * Damage));

        private void OnEnable() => Health.AnyDied += OnAnyDied;

        private void OnDisable() => Health.AnyDied -= OnAnyDied;

        private void OnAnyDied(Health victim)
        {
            if (victim == null || victim.Faction != Faction.Enemy || !victim.CountsAsKill || Chance <= 0f || Damage <= 0f)
                return;
            if (Random.value >= Chance || SporeCloud.LiveFriendly >= MaxClouds)
                return;
            SporeCloud.SpawnFriendly(victim.transform.position, TickDamage, gameObject, PuffFrames(), PuffMaterial(), Radius);
        }

        private static Sprite[] PuffFrames()
        {
            if (puffFrames == null || puffFrames.Length == 0)
            {
                puffFrames = Resources.LoadAll<Sprite>(PuffFramesPath);
                System.Array.Sort(puffFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            return puffFrames;
        }

        /// <summary>Işıktan etkilenmeyen malzeme: bulut karanlıkta da okunsun.</summary>
        private static Material PuffMaterial()
        {
            if (puffMaterial != null)
                return puffMaterial;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return puffMaterial = shader != null ? new Material(shader) : null;
        }
    }
}
