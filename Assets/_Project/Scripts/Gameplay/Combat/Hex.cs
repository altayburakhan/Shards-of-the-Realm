using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Süreli lanet (Lanetli Şövalye'nin Lanetli Kılıç Yağmuru): süresince alınan vuruş hasarı Bonus kadar artar. Yeniden
    /// lanetlenince süre baştan başlar (birikmez). Süreli hasarlar (zehir, yanma...) etkilenmez.
    /// </summary>
    public class Hex : MonoBehaviour, IIncomingDamageFilter
    {
        private float remaining;

        public float Bonus { get; private set; }
        public float Remaining => remaining;
        public bool IsActive => remaining > 0f;

        /// <summary>target'ı seconds boyunca lanetler (bileşen yoksa eklenir).</summary>
        public static Hex Apply(GameObject target, float seconds, float bonus)
        {
            if (target == null || seconds <= 0f || bonus <= 0f)
                return null;
            if (!target.TryGetComponent(out Hex hex))
                hex = target.AddComponent<Hex>();
            hex.remaining = Mathf.Max(hex.remaining, seconds);
            hex.Bonus = bonus;
            return hex;
        }

        /// <summary>Lanetliyken vuruşun hasarı (yukarı yuvarlanır).</summary>
        public static int Amplify(int amount, float bonus) => Mathf.CeilToInt(amount * (1f + Mathf.Max(0f, bonus)) - 0.0001f);

        public DamageInfo Filter(DamageInfo hit)
        {
            if (!IsActive || hit.Kind != DamageKind.Hit || hit.Amount <= 0)
                return hit;
            return hit.With(Amplify(hit.Amount, Bonus), hit.Knockback);
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime) => remaining = Mathf.Max(0f, remaining - deltaTime);

        public void Clear() => remaining = 0f;

        private void Update() => Tick(Time.deltaTime);
    }
}
