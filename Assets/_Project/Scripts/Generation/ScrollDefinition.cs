using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Bir parşömen türü. Oda seçmez; harita üreticisinin ayarlarını değiştiren etkiler
    /// ve sonraki bölüme gözle görülür kurallar (RoomRule) taşır.
    /// Tarif kimliği (RecipeId) "id" alanından hesaplanır; yayınlandıktan sonra id değiştirilmemelidir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Scroll Definition", fileName = "Scroll")]
    public class ScrollDefinition : ScriptableObject
    {
        [Tooltip("Değişmez kimlik (ör. \"war\"). Seed hesabında kullanılır.")]
        public string id = "scroll";
        public string displayName = "Scroll";
        [TextArea] public string description;
        public Sprite icon;
        public List<GenerationModifier> modifiers = new List<GenerationModifier>();
        [Tooltip("Sonraki bölüme getirdiği gözle görülür kurallar (Karanlık, Dev Avı...).")]
        public List<RoomRule> rules = new List<RoomRule>();

        // Oyunda görünen yazılar tr.txt'den (scroll.<id>.name, .description); alanlar yedektir.
        public string Name => Core.Localization.Loc.GetOr($"scroll.{id}.name", displayName);
        public string Description => RuleValues.Text($"scroll.{id}.description", description ?? string.Empty);

        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"scroll.{id}.name", displayName);
            yield return ($"scroll.{id}.description", description);
        }

        /// <summary>Kod içinden (testler, varsayılan asset'ler) parşömen oluşturmak için.</summary>
        public static ScrollDefinition Create(string id, string displayName, params GenerationModifier[] modifiers)
        {
            var scroll = CreateInstance<ScrollDefinition>();
            scroll.id = id;
            scroll.displayName = displayName;
            scroll.name = id;
            scroll.modifiers.AddRange(modifiers);
            return scroll;
        }
    }
}
