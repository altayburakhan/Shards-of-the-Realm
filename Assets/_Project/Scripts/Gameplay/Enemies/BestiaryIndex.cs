using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Canavar Ansiklopedisi'nin içeriği (Resources/BestiaryIndex, SHA-212): tanıtımı olan düşmanlar ilk çıktıkları
    /// bölüme göre, sonra bosslar portreleriyle ve sayfa çizimi. Ana menüde de yüklenir (oyun sahnesi olmadan).
    /// Editörde BestiaryBuilder.Refresh doldurur (sahne kurucuları çağırır).
    /// </summary>
    public class BestiaryIndex : ScriptableObject
    {
        public const string ResourcePath = "BestiaryIndex";

        [Serializable]
        public class BossEntry
        {
            public BossDefinition boss;
            [Tooltip("Ansiklopedideki portresi (boss prefab'ının çizimi).")]
            public Sprite portrait;
        }

        public List<EnemyDefinition> enemies = new List<EnemyDefinition>();
        public List<BossEntry> bosses = new List<BossEntry>();
        [Tooltip("Sayfa çizimi (düşman tanıtım penceresiyle aynı).")]
        public Sprite page;

        private static BestiaryIndex loaded;

        /// <summary>Oyunun dizini (yüklenemezse null; sonraki çağrı yeniden dener).</summary>
        public static BestiaryIndex Current => loaded != null ? loaded : loaded = Resources.Load<BestiaryIndex>(ResourcePath);
    }
}
