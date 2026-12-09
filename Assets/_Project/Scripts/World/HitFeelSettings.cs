using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Vuruş hissinin ayarları (SHA-191; Resources/HitFeel). Play modunda değiştirilince hemen geçerli.</summary>
    [CreateAssetMenu(menuName = "Shards/Hit Feel", fileName = "HitFeel")]
    public class HitFeelSettings : ScriptableObject
    {
        public const string ResourcePath = "HitFeel";

        [Header("Vuruş kıvılcımları")]
        [Tooltip("Normal vuruşta kıvılcım sayısı.")]
        public int sparks = 6;
        [Tooltip("Kritik vuruşta kıvılcım sayısı.")]
        public int criticalSparks = 11;
        [Tooltip("Kıvılcım hızı (birim/sn).")]
        public float sparkSpeed = 4.5f;
        [Tooltip("Vuruş yönünün iki yanına saçılma açısı (derece).")]
        public float sparkSpread = 55f;
        public Color sparkColor = new Color(1f, 0.93f, 0.7f, 1f);
        public Color criticalSparkColor = new Color(1f, 0.72f, 0.3f, 1f);
        [Tooltip("Vuruş noktasında bir anlık beyaz parlama boyu (birim; 0: yok).")]
        public float impactFlashSize = 0.9f;

        [Header("Ölüm")]
        [Tooltip("Düşman ölünce dağılan parça sayısı.")]
        public int deathBurst = 16;
        public Color deathColor = new Color(0.78f, 0.62f, 1f, 1f);

        [Header("Kamera tepmesi")]
        [Tooltip("Oyuncu düşmana vurunca.")]
        public float hitKick = 0.05f;
        [Tooltip("Kritik vuruşta.")]
        public float criticalKick = 0.1f;
        [Tooltip("Düşman ölünce.")]
        public float killKick = 0.09f;
        [Tooltip("Oyuncu hasar alınca.")]
        public float hurtKick = 0.14f;
    }
}
