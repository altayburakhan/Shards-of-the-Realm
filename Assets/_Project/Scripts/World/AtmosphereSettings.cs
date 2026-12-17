using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Zindan atmosferinin ayarları (SHA-190; Resources/Atmosphere). Play modunda değiştirilince hemen uygulanır.
    /// Ölçüler dünya birimi (1 birim = 16 piksel); renkler ölçülü, mor taş zindanla uyumlu.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Atmosphere", fileName = "Atmosphere")]
    public class AtmosphereSettings : ScriptableObject
    {
        public const string ResourcePath = "Atmosphere";

        [Header("Derindeki kaya")]
        [Tooltip("Harita dışındaki kaya dokusunun tonu (beyaz: değişmez). Koyu: aydınlık oda öne çıkar.")]
        public Color rockTint = new Color(0.5f, 0.46f, 0.62f, 1f);

        [Header("Toz zerreleri (oyuncunun meşale ışığında)")]
        public bool dust = true;
        [Tooltip("Ekranda aynı anda en çok kaç zerre.")]
        public int dustCount = 46;
        [Tooltip("Zerre boyu, piksel.")]
        public float dustPixels = 1f;
        [Tooltip("Zerrelerin doğduğu alanın kenarı (oyuncunun çevresinde, birim).")]
        public float dustArea = 9f;
        public Color dustColor = new Color(1f, 0.92f, 0.8f, 0.75f);
        [Tooltip("Süzülme hızı (birim/sn).")]
        public float dustDrift = 0.12f;

        [Header("Meşale kıvılcımları")]
        public bool embers = true;
        [Tooltip("Meşale başına saniyede kıvılcım.")]
        public float emberRate = 2.5f;
        public Color emberColor = new Color(1f, 0.62f, 0.25f, 1f);
        [Tooltip("Kıvılcımın söndüğü renk (başlangıç rengiyle çarpılır).")]
        public Color emberFade = new Color(0.85f, 0.25f, 0.12f, 1f);
        [Tooltip("Yükselme hızı (birim/sn).")]
        public float emberRise = 0.7f;

        [Header("Zemin sisi")]
        public bool fog = true;
        [Tooltip("Ekranda aynı anda kaç sis bulutu.")]
        public int fogCount = 7;
        [Tooltip("Bulut boyu (birim).")]
        public float fogSize = 6f;
        public Color fogColor = new Color(0.55f, 0.45f, 0.85f, 0.07f);
        [Tooltip("Sürüklenme hızı (birim/sn).")]
        public float fogDrift = 0.18f;

        /// <summary>Inspector'da her değişiklikte artar; atmosfer farkı görünce kendini yeniden kurar.</summary>
        public static int Version { get; private set; }

        /// <summary>
        /// Bölgenin atmosferi (SHA-280; RegionContent.atmosphere, DungeonRun koşu başında ayarlar). Boşsa
        /// Resources/Atmosphere (Sessiz Zindan).
        /// </summary>
        public static AtmosphereSettings RegionOverride { get; private set; }

        public static void SetRegionOverride(AtmosphereSettings settings)
        {
            if (RegionOverride == settings)
                return;
            RegionOverride = settings;
            Version++;
        }

        private void OnValidate()
        {
            dustCount = Mathf.Clamp(dustCount, 0, 300);
            fogCount = Mathf.Clamp(fogCount, 0, 40);
            Version++;
        }
    }
}
