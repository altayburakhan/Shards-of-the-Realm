using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Canlının hasar tiplerine karşı dirençleri (Health her vuruşta ve süreli hasarda uygular). Değer oran: 0.25 = %25 az
    /// hasar, -0.5 = %50 fazla hasar (zayıflık), 1 = bağışık. Fiziksel direnç zırh sayılır: zırhı yoksayan vuruşlar
    /// (Kristal Kılıç) onu atlar. Değerleri sahibi yazar (oyuncuda yükseltmeler ve eşyalar, düşmanda tür tablosu).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DamageResistances : MonoBehaviour
    {
        public const float MinValue = -1f;
        public const float MaxValue = 1f;
        /// <summary>Bağışıklık dışında direnç en fazla bu kadar olur (hasar hiç sıfırlanmasın).</summary>
        public const float MaxResistance = 0.9f;

        [SerializeField] private float[] values = new float[DamageTypes.Count];

        public float Get(DamageType type)
        {
            var index = (int)type;
            var value = values != null && index >= 0 && index < values.Length ? values[index] : 0f;
            // Bağışıklık (1) azaltmayla delinmez.
            return value >= MaxValue ? MaxValue : Mathf.Clamp(value - ShredOf(type), MinValue, MaxValue);
        }

        private struct Shred
        {
            public DamageType type;
            public float amount;
            public float until;
        }

        private readonly System.Collections.Generic.Dictionary<string, Shred> shreds =
            new System.Collections.Generic.Dictionary<string, Shred>();

        /// <summary>Zaman (testler elle verebilir).</summary>
        public static System.Func<float> Clock = () => Time.time;

        /// <summary>
        /// Direnci seconds boyunca amount kadar düşürür (ör. Çivili takımın Delik'i ve Zırh Delme'si). Aynı anahtar
        /// birikmez: yenisi değeri ve süreyi yeniler.
        /// </summary>
        public void ShredFor(string key, DamageType type, float amount, float seconds)
        {
            if (amount <= 0f || seconds <= 0f)
                return;
            shreds[key] = new Shred { type = type, amount = amount, until = Clock() + seconds };
        }

        /// <summary>Anahtarın azaltmasını / artırmasını hemen bitirir.</summary>
        public void ClearFor(string key) => shreds.Remove(key);

        /// <summary>Direnci seconds boyunca amount kadar artırır (ör. Pul Uyumu). Anahtarı ShredFor'la ortaktır.</summary>
        public void GrantFor(string key, DamageType type, float amount, float seconds)
        {
            if (amount <= 0f || seconds <= 0f)
                return;
            shreds[key] = new Shred { type = type, amount = -amount, until = Clock() + seconds };
        }

        /// <summary>Şu an süren azaltmaların toplamı (artırmalar eksi).</summary>
        public float ShredOf(DamageType type)
        {
            if (shreds.Count == 0)
                return 0f;
            var now = Clock();
            var total = 0f;
            foreach (var shred in shreds.Values)
            {
                if (shred.type == type && now < shred.until)
                    total += shred.amount;
            }
            return total;
        }

        public void Set(DamageType type, float value)
        {
            if (values == null || values.Length != DamageTypes.Count)
            {
                var old = values;
                values = new float[DamageTypes.Count];
                if (old != null)
                    System.Array.Copy(old, values, Mathf.Min(old.Length, values.Length));
            }
            values[(int)type] = Mathf.Clamp(value, MinValue, MaxValue);
        }

        public void Clear()
        {
            for (var i = 0; values != null && i < values.Length; i++)
                values[i] = 0f;
        }

        /// <summary>
        /// Dirençten sonra kalan hasar: bağışıklıkta (1) 0, dirençte en az 1 (en fazla %90 azalır), zayıflıkta artar.
        /// </summary>
        public static int Apply(int amount, float resistance)
        {
            if (amount <= 0 || Mathf.Approximately(resistance, 0f))
                return amount;
            if (resistance >= MaxValue)
                return 0;
            var factor = 1f - Mathf.Clamp(resistance, MinValue, MaxResistance);
            var result = Mathf.RoundToInt(amount * factor);
            return resistance > 0f ? Mathf.Max(1, result) : Mathf.Max(amount, result);
        }

        /// <summary>Bu canlıya bu tipte gelen hasar (zırhı yoksayan vuruşta fiziksel direnç işlemez).</summary>
        public int Resist(int amount, DamageType type, bool ignoresArmor = false) =>
            ignoresArmor && type == DamageType.Physical ? amount : Apply(amount, Get(type));

        /// <summary>Hedefin bu tipe karşı direnci (bileşeni yoksa 0).</summary>
        public static float Of(Component target, DamageType type) =>
            target != null && target.TryGetComponent(out DamageResistances resistances) ? resistances.Get(type) : 0f;

        /// <summary>Bileşeni getirir, yoksa ekler.</summary>
        public static DamageResistances On(GameObject target) =>
            target.TryGetComponent(out DamageResistances existing) ? existing : target.AddComponent<DamageResistances>();
    }
}
