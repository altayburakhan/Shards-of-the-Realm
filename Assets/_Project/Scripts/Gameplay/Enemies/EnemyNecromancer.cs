using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Nekromant: vurmaz, diriltir. Oyuncuyla arasını açık tutar (uzaktan saldıran gibi); saldırısı yerine çevresinde
    /// SummonCount iskelet diriltir (yerden kemik efektiyle), aynı anda en fazla MaxMinions yardımcısı olur. Kendisi
    /// ölünce dirilttikleri de dağılır. Dirilenler bölümün düşman sayısına katılmaz (çıkışı tutmaz).
    /// EnemyController saldırı anında Summon'u çağırır.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyNecromancer : MonoBehaviour
    {
        /// <summary>Çağrılan her iskelet (meydan okuma dalgası onları da sayar).</summary>
        public event System.Action<GameObject> Spawned;

        public const int SummonCount = 2;
        public const int MaxMinions = 3;
        public const float SummonDistance = 1.1f;
        private const float EffectFps = 14f;

        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private Sprite[] summonFrames = new Sprite[0];
        [SerializeField] private Material effectMaterial;

        private readonly List<Health> minions = new List<Health>();
        private Health health;
        private EnemyController controller;

        public int AliveMinions
        {
            get
            {
                minions.RemoveAll(m => m == null || m.IsDead);
                return minions.Count;
            }
        }

        public GameObject MinionPrefab => minionPrefab;

        public void Configure(GameObject minion, Sprite[] frames, Material material)
        {
            minionPrefab = minion;
            summonFrames = frames ?? new Sprite[0];
            effectMaterial = material;
        }

        private Health OwnHealth => health != null ? health : health = GetComponent<Health>();
        private EnemyController Controller => controller != null ? controller : controller = GetComponent<EnemyController>();

        private void OnEnable()
        {
            if (OwnHealth != null)
                OwnHealth.Died += OnDied;
        }

        private void OnDisable()
        {
            if (OwnHealth != null)
                OwnHealth.Died -= OnDied;
        }

        /// <summary>Çevresinde (en fazla MaxMinions'a kadar) iskelet diriltir; kaç tane dirildi?</summary>
        public int Summon()
        {
            if (minionPrefab == null)
                return 0;
            var count = Mathf.Min(SummonCount, MaxMinions - AliveMinions);
            var center = (Vector2)transform.position;
            var start = Random.value * 360f;
            for (var i = 0; i < count; i++)
            {
                var angle = (start + i * 360f / SummonCount) * Mathf.Deg2Rad;
                var at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SummonDistance;
                // Duvarın içine düşmesin: yer doluysa nekromantın yanına.
                if (Physics2D.OverlapCircle(at, 0.25f) != null)
                    at = center;
                var minion = Instantiate(minionPrefab, at, Quaternion.identity, transform.parent);
                minion.SetActive(true);
                if (minion.TryGetComponent(out EnemyController brain))
                {
                    brain.Navigation = Controller.Navigation;
                    brain.Hunt();
                }
                if (minion.TryGetComponent(out Health minionHealth))
                    minions.Add(minionHealth);
                Spawned?.Invoke(minion);
                if (summonFrames.Length > 0)
                    EffectFlipbook.Play(summonFrames, at, 0f, EffectFps, effectMaterial, EquipmentVfx.SortingOrder);
            }
            if (count > 0)
                SfxPlayer.Play(SfxId.SkeletonSummon, center);
            return count;
        }

        // Efendisi ölünce dirilenler dağılır.
        private void OnDied()
        {
            foreach (var minion in minions)
            {
                if (minion != null && !minion.IsDead)
                    minion.TakeDamage(new DamageInfo(minion.Max * 10, Vector2.zero, 0f, gameObject, ignoresArmor: true));
            }
            minions.Clear();
        }
    }
}
