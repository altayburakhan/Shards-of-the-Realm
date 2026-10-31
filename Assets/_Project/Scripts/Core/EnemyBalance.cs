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
        [Tooltip("Düşmanın canı, kendi ilk bölümünden itibaren her bu kadar bölümde bir artar.")]
        [Min(1)] public int healthStepRooms = 3;
        [Tooltip("Her adımda taban canın bu oranı kadar artış (0.2 = %20).")]
        [Min(0f)] public float healthGrowthPerStep = 0.2f;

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
        [Tooltip("Her tikte azami canın bu oranını yeniler (0.05 = %5).")]
        [Min(0f)] public float regenFraction = 0.05f;
        [Min(0.05f)] public float regenTickSeconds = 0.3f;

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

        [Header("Tanıtım (ilk elit düşmanda çıkan pencere)")]
        public string eliteEncounterTitle = "Elit Düşmanlar";
        [TextArea(2, 6)] public string eliteEncounterText;
        [TextArea(1, 3)] public string eliteEncounterTip;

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
