using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bir bölgenin kendi içeriği (SHA-272): harita seti, düşman türleri ve üç bossu. DungeonRun koşu başında seçili
    /// bölgenin içeriğini uygular; boş alan sahnedeki varsayılanı (Sessiz Zindan) bırakır. Sahne kurucusu
    /// (DungeonSceneBuilder) Data/Regions altında kurar.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Region Content", fileName = "RegionContent")]
    public class RegionContent : ScriptableObject
    {
        [Tooltip("Regions kataloğundaki kimlik (ör. moss_temple).")]
        public string regionId;

        [Tooltip("Haritanın çizildiği set; boşsa sahnedeki set.")]
        public MapTileSet tileSet;

        [Tooltip("Duvar ve köşe katmanlarının kaya malzemesi (RockFill, bölgenin kaya dokusu); boşsa sahnedeki.")]
        public Material rockMaterial;

        [Tooltip("Atmosfer (kaya tonu, toz, kıvılcım, sis); boşsa Resources/Atmosphere.")]
        public AtmosphereSettings atmosphere;

        [Tooltip("Kırılabilir eşyalar (küp, sepet...); boşsa sahnedekiler.")]
        public GameObject[] breakables = new GameObject[0];

        [Tooltip("Duvar meşalesi (görsel ve ışık); boşsa sahnedeki.")]
        public GameObject wallTorch;

        [Tooltip("Bölgenin düşman türleri (çıkış bölümü EnemyDefinition.firstRoom); boşsa sahnedekiler.")]
        public GameObject[] enemies = new GameObject[0];

        [Tooltip("Ara bosslar sırayla (bölgenin ara boss bölümlerine); boş olan yerde sahnedeki kalır.")]
        public GameObject[] midBosses = new GameObject[0];

        [Tooltip("Son boss; boşsa sahnedeki.")]
        public GameObject finalBoss;

        /// <summary>Düşman listesi kullanılabilir mi (en az bir prefab, hiçbiri boş değil).</summary>
        public bool HasEnemies
        {
            get
            {
                if (enemies == null || enemies.Length == 0)
                    return false;
                foreach (var enemy in enemies)
                {
                    if (enemy == null)
                        return false;
                }
                return true;
            }
        }

        public static bool AllSet(GameObject[] prefabs)
        {
            if (prefabs == null || prefabs.Length == 0)
                return false;
            foreach (var prefab in prefabs)
            {
                if (prefab == null)
                    return false;
            }
            return true;
        }

        public GameObject MidBoss(int index) =>
            midBosses != null && index >= 0 && index < midBosses.Length ? midBosses[index] : null;
    }
}
