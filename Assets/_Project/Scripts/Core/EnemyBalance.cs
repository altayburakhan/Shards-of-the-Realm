using UnityEngine;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Düşmanların ortak dengesi, Unity'den düzenlenir: bölümle can artışı ve elitlerin değerleri. Asset
    /// Assets/_Project/Resources/EnemyBalance.asset'te durur (oyun Resources'tan yükler); yoksa buradaki varsayılanlar
    /// geçerlidir. Tek tek düşmanların değerleri Data/Enemies altındaki EnemyDefinition asset'lerinde, bossların değerleri
    /// Data/Bosses altındaki BossDefinition asset'lerindedir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Enemy Balance", fileName = "EnemyBalance")]
    public class EnemyBalance : ScriptableObject
    {
        public const string ResourcePath = "EnemyBalance";

        [Header("Bölümle güçlenme")]
        [Tooltip("Can: kendi ilk bölümünden sonraki her bölümde taban canın bu oranı kadar artış (0.2 = %20). " +
                 "çarpan = 1 + bu × (bölüm - ilk bölüm)")]
        [Min(0f)] public float healthGrowthPerRoom = 0.25f;
        [Tooltip("Can: ilk bölümlerde (EarlyGrowthRooms'a kadar) bölüm başına daha yavaş artış (SHA-237). Oyuncu henüz " +
                 "güçlenmemişken %25 artış 2-6. bölümleri oyunun en zor yeri yapıyordu.")]
        [Min(0f)] public float earlyHealthGrowthPerRoom = 0.12f;
        [Tooltip("Yavaş can artışının sürdüğü son bölüm (bu bölüme kadarki geçişler earlyHealthGrowthPerRoom ile).")]
        [Min(1)] public int earlyGrowthRooms = 6;
        [Tooltip("Hasar: kendi ilk bölümünden sonraki her bölümde taban hasarın bu oranı kadar artış (0.05 = %5).")]
        [Min(0f)] public float damageGrowthPerRoom = 0.05f;

        [Header("Elit")]
        [Tooltip("Bir düşmanın elit olma olasılığı (0.03 = %3).")]
        [Range(0f, 1f)] public float eliteChance = 0.03f;
        [Tooltip("Elitin boyu (Toprak hariç).")]
        [Min(0.1f)] public float eliteScale = 1.3f;
        [Tooltip("Toprak elitinin boyu.")]
        [Min(0.1f)] public float earthScale = 1.6f;
        [Tooltip("Elitin canı, normal canın bu katı (Toprak hariç).")]
        [Min(0.1f)] public float eliteHealthMultiplier = 2f;
        [Tooltip("Toprak elitinin canı, normal canın bu katı.")]
        [Min(0.1f)] public float earthHealthMultiplier = 2.8f;

        [Header("Ateş eliti")]
        [Tooltip("Bloklanmayan vuruşu oyuncuyu bu kadar saniye yakar.")]
        [Min(0f)] public float burnSeconds = 2f;
        [Min(0)] public int burnDamage = 1;
        [Min(0.05f)] public float burnTickSeconds = 0.3f;

        [Header("Su eliti")]
        [Tooltip("Her tikte azami canın bu oranını yeniler (0.04 = %4).")]
        [Min(0f)] public float regenFraction = 0.04f;
        [Min(0.05f)] public float regenTickSeconds = 0.5f;

        [Header("Hava eliti")]
        [Tooltip("Yürüme hızı çarpanı.")]
        [Min(0.1f)] public float airSpeedMultiplier = 1.45f;
        [Tooltip("Hızı oyuncunun temel hızının bu katını geçmez.")]
        [Min(0.1f)] public float airSpeedCap = 1.15f;
        [Tooltip("Bekleme ve toparlanma sürelerinin çarpanı (0.6 = %40 kısa; hazırlık aynı).")]
        [Min(0.05f)] public float airAttackTimeMultiplier = 0.6f;

        [Header("Toprak eliti")]
        [Tooltip("Vuruşlardan aldığı hasarın oranı (0.7 = %30 az; süreli hasar azalmaz).")]
        [Range(0f, 1f)] public float earthDamageTaken = 0.7f;

        [Header("Savaş gürültüsü")]
        [Tooltip("Vurulan bir düşmanın çevresinde bu kadar birim (karo) içindeki düşmanlar, görmeseler de duvarların " +
                 "arkasından bile gelip dövüşe katılır.")]
        [Min(0f)] public float noiseRadius = 10f;
        [Tooltip("Gürültüyü duyan düşman bu kadar saniye, uzakta olsa da oyuncuyu bırakmadan gelir; sonra normal davranır.")]
        [Min(0f)] public float noiseAlertSeconds = 6f;

        private static EnemyBalance current;

        /// <summary>Oyunun kullandığı denge: Resources'taki asset, yoksa varsayılanlar.</summary>
        public static EnemyBalance Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<EnemyBalance>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<EnemyBalance>();
                        current.hideFlags = HideFlags.DontSave;
                    }
                }
                return current;
            }
        }

        /// <summary>Testler ve editör: başka bir dengeyi geçerli yapar (null: yeniden yükle).</summary>
        public static void Override(EnemyBalance balance) => current = balance;
    }
}
