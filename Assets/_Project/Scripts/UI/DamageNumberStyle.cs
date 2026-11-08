using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Hasar yazısının görünüşü ve hareketi (saf hesap). Renk hasara göre yeşil → sarı → kırmızı; kritik hep kırmızı;
    /// yanma turuncu, zehir yeşil (yanlarında simgeleri).
    /// Hareket: küçükten büyüyerek "pop" eder, yana kayarak yukarı sıçrar, yavaşlayıp düşer ve solar.
    /// </summary>
    public static class DamageNumberStyle
    {
        public const int GreenAt = 10;
        public const int RedAt = 40;
        public const float Lifetime = 0.8f;
        public const float CritScale = 1.5f;
        public const float CritShakeSeconds = 0.2f;

        public static readonly Color Green = new Color(0.4f, 1f, 0.35f);
        public static readonly Color Yellow = new Color(1f, 0.9f, 0.2f);
        public static readonly Color Red = new Color(1f, 0.25f, 0.2f);
        public static readonly Color CritColor = new Color(1f, 0.1f, 0.15f);
        public static readonly Color BurnColor = new Color(1f, 0.55f, 0.15f);
        public static readonly Color PoisonColor = new Color(0.45f, 0.95f, 0.35f);
        public static readonly Color LightningColor = new Color(0.65f, 0.85f, 1f);
        public static readonly Color RotColor = new Color(0.7f, 0.65f, 0.3f);
        public static readonly Color WaterColor = new Color(0.35f, 0.7f, 1f);
        public static readonly Color SoundColor = new Color(0.95f, 0.85f, 0.55f);
        public static readonly Color BloodColor = new Color(0.85f, 0.15f, 0.25f);
        /// <summary>Toprak: kahve-toprak sarısı.</summary>
        public static readonly Color EarthColor = new Color(0.8f, 0.6f, 0.3f);
        /// <summary>Can yenileme yazısı ("+2", yanında su damlası).</summary>
        public static readonly Color HealColor = new Color(0.4f, 1f, 0.55f);

        public static string HealText(int amount) => "+" + amount;

        /// <summary>Oyuncunun aldığı hasar: "-12", kırmızı.</summary>
        public static readonly Color PlayerHurtColor = new Color(1f, 0.3f, 0.3f);

        public static string PlayerHurtText(int amount) => "-" + amount;

        private const float JumpSpeed = 2.6f;
        private const float Gravity = 5f;
        private const float PopSeconds = 0.12f;
        private const float PopOvershoot = 1.35f;
        private const float FadeFrom = 0.6f;

        /// <summary>Süreli hasarlar (yanma, zehir) kendi renginde, simgeli yazılır.</summary>
        public static bool HasIcon(DamageKind kind) =>
            kind == DamageKind.Burn || kind == DamageKind.Poison || kind == DamageKind.Rot;

        public static Color ColorFor(int amount, bool critical, DamageKind kind)
        {
            switch (kind)
            {
                case DamageKind.Burn: return BurnColor;
                case DamageKind.Poison: return PoisonColor;
                case DamageKind.Lightning: return LightningColor;
                case DamageKind.Rot: return RotColor;
                default: return ColorFor(amount, critical);
            }
        }

        /// <summary>Fiziksel olmayan vuruş tipinin rengi (fizikselde null: hasara göre yeşil → kırmızı).</summary>
        public static Color? TypeColor(DamageType type)
        {
            switch (type)
            {
                case DamageType.Fire: return BurnColor;
                case DamageType.Water: return WaterColor;
                case DamageType.Lightning: return LightningColor;
                case DamageType.Sound: return SoundColor;
                case DamageType.Rot: return RotColor;
                case DamageType.Poison: return PoisonColor;
                case DamageType.Blood: return BloodColor;
                case DamageType.Earth: return EarthColor;
                default: return null;
            }
        }

        /// <summary>Vuruşun rengi: kritik hep kırmızı; fiziksel olmayan tip kendi renginde; fiziksel hasara göre.</summary>
        public static Color ColorFor(int amount, bool critical, DamageType type)
        {
            if (critical)
                return CritColor;
            var color = TypeColor(type);
            return color ?? ColorFor(amount, false);
        }

        public static Color ColorFor(int amount, bool critical)
        {
            if (critical)
                return CritColor;

            var t = Mathf.InverseLerp(GreenAt, RedAt, amount);
            return t < 0.5f ? Color.Lerp(Green, Yellow, t * 2f) : Color.Lerp(Yellow, Red, (t - 0.5f) * 2f);
        }

        /// <summary>
        /// Yazılan hasar: vuruşun tam hasarı. Can sınırına kırpılmış değer yazılmaz (15 canlı düşmana ikinci 10'luk vuruş
        /// "5" görünmesin); hiç can düşmediyse (ölü, dokunulmaz) 0.
        /// </summary>
        public static int ShownAmount(int hitAmount, int dealt) => dealt > 0 ? Mathf.Max(dealt, hitAmount) : 0;

        public static string TextFor(int amount, bool critical) => critical ? amount + "!" : amount.ToString();

        public static float BaseScale(bool critical) => critical ? CritScale : 1f;

        /// <summary>Başlangıç noktasına göre konum; drift yana kayma hızı (birim/sn).</summary>
        public static Vector2 Offset(float time, float drift) =>
            new Vector2(drift * time, JumpSpeed * time - 0.5f * Gravity * time * time);

        /// <summary>0'dan taşarak büyür, sonra 1'e oturur.</summary>
        public static float PopScale(float time)
        {
            if (time >= PopSeconds * 2f)
                return 1f;
            return time < PopSeconds
                ? Mathf.Lerp(0.3f, PopOvershoot, time / PopSeconds)
                : Mathf.Lerp(PopOvershoot, 1f, (time - PopSeconds) / PopSeconds);
        }

        public static float Alpha(float time)
        {
            var fadeStart = Lifetime * FadeFrom;
            return time <= fadeStart ? 1f : Mathf.Clamp01(1f - (time - fadeStart) / (Lifetime - fadeStart));
        }
    }
}
