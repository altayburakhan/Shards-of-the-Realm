using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Körlük (büyücünün Buhar'ı): süresince canlının doğrudan vuruşları (kılıç, ok) Chance olasılıkla ıskalar; ıskalanan
    /// vuruş hedefte kaçınma sayılır (Health.Evaded). Yenisi birikmez: güçlü olasılık ve geç biten süre tutulur.
    /// </summary>
    public class Blind : MonoBehaviour
    {
        private float chance;
        private float until = float.NegativeInfinity;

        /// <summary>Iskalama zarı (testler sabitleyebilir).</summary>
        public static System.Func<float> Roll = () => Random.value;

        public bool IsBlind => Time.time < until;
        public float Chance => IsBlind ? chance : 0f;

        /// <summary>Canlıyı seconds boyunca kör eder (bileşeni yoksa ekler).</summary>
        public static Blind Apply(Health target, float missChance, float seconds)
        {
            if (target == null || target.IsDead || missChance <= 0f || seconds <= 0f)
                return null;
            var blind = target.TryGetComponent(out Blind existing) ? existing : target.gameObject.AddComponent<Blind>();
            if (!blind.IsBlind)
                blind.chance = 0f;
            blind.chance = Mathf.Max(blind.chance, Mathf.Clamp01(missChance));
            blind.until = Mathf.Max(blind.until, Time.time + seconds);
            return blind;
        }

        /// <summary>Bu vuruş ıskalıyor mu: doğrudan vuruş ve saldıran kör.</summary>
        public static bool Misses(DamageInfo hit)
        {
            if (hit.Kind != DamageKind.Hit || hit.Source == null || !hit.Source.TryGetComponent(out Blind blind))
                return false;
            return blind.IsBlind && Roll() < blind.chance;
        }
    }
}
