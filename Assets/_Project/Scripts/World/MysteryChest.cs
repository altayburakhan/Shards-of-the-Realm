using ShardsOfTheRealm.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>Gizem Sandığı'ndan ne çıkar.</summary>
    public enum MysteryOutcome
    {
        /// <summary>Bir tier yüksek parça.</summary>
        Treasure,
        /// <summary>Altın yağmuru.</summary>
        GoldRain,
        /// <summary>Özellik küresi.</summary>
        Orb,
        /// <summary>Sandık mimik çıkar.</summary>
        Mimic,
        /// <summary>Lanet ve lanetli sandıktaki gibi güçlü bir silah.</summary>
        Curse,
    }

    /// <summary>
    /// Gizem Sandığı (Gizem Parşömeni, "Bilinmeyen" kuralı): üstünde süzülen mor bir "?" ve mor ışık; ne çıkacağı açılınca
    /// belli olur (MysteryOutcome; bölümün seed'ine bağlı). Normal sandığın ödülü (altın ve yükseltme seçimi) yerine sonucu
    /// verir; SpawnDirector bağlar. Mimik çıkacaksa sandık baştan mimiktir ama görünüşü aynıdır.
    /// </summary>
    public class MysteryChest : MonoBehaviour
    {
        public static readonly ulong MysteryStream = SeedHash.FromString("mystery-chest");
        /// <summary>Hazine, altın, küre, mimik, lanet ağırlıkları.</summary>
        public static readonly float[] Weights = { 25f, 25f, 20f, 15f, 15f };
        public const int GoldRainGold = 30;
        public static readonly Color MarkColor = new Color(0.78f, 0.45f, 1f);

        private TextMeshPro mark;

        public MysteryOutcome Outcome { get; private set; }

        /// <summary>index'inci gizem sandığının sonucu (aynı seed hep aynı).</summary>
        public static MysteryOutcome Roll(ulong mapSeed, int index)
        {
            var random = new SeededRandom(SeedHash.Combine(mapSeed, MysteryStream, (ulong)index));
            var total = 0f;
            foreach (var weight in Weights)
                total += weight;
            var roll = random.NextFloat() * total;
            for (var i = 0; i < Weights.Length; i++)
            {
                roll -= Weights[i];
                if (roll < 0f)
                    return (MysteryOutcome)i;
            }
            return MysteryOutcome.Treasure;
        }

        /// <summary>Açılınca ekranda yazan sonuç.</summary>
        public static string Describe(MysteryOutcome outcome)
        {
            switch (outcome)
            {
                case MysteryOutcome.Treasure: return Core.Localization.Loc.Get("mystery.treasure");
                case MysteryOutcome.GoldRain: return Core.Localization.Loc.Format("mystery.gold_rain", GoldRainGold);
                case MysteryOutcome.Orb: return Core.Localization.Loc.Get("mystery.orb");
                case MysteryOutcome.Mimic: return Core.Localization.Loc.Get("mystery.mimic");
                default: return Core.Localization.Loc.Get("mystery.curse");
            }
        }

        /// <summary>Sonucu atar ve üstüne mor "?" ile ışığı koyar.</summary>
        public void Setup(MysteryOutcome outcome)
        {
            Outcome = outcome;
            if (mark != null)
                return;
            var go = new GameObject("MysteryMark");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            mark = go.AddComponent<TextMeshPro>();
            mark.text = "?";
            mark.fontSize = 6f;
            mark.fontStyle = FontStyles.Bold;
            mark.alignment = TextAlignmentOptions.Center;
            mark.color = MarkColor;
            mark.outlineWidth = 0.25f;
            mark.outlineColor = new Color32(30, 10, 45, 255);
            mark.rectTransform.sizeDelta = new Vector2(2f, 2f);
            mark.sortingOrder = 10;

            var light = new GameObject("MysteryGlow").AddComponent<Light2D>();
            light.transform.SetParent(transform, false);
            light.lightType = Light2D.LightType.Point;
            light.color = MarkColor;
            light.intensity = 0.9f;
            light.pointLightOuterRadius = 1.8f;
            light.falloffIntensity = 0.7f;
        }

        /// <summary>Açıldı: "?" kalkar.</summary>
        public void Reveal()
        {
            if (mark != null)
                mark.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (mark != null && mark.gameObject.activeSelf)
                mark.transform.localPosition = new Vector3(0f, 0.95f + Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
        }
    }
}
