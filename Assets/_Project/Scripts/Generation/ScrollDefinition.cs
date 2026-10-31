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
        public string displayName = "Parşömen";
        [TextArea] public string description;
        public Sprite icon;
        public List<GenerationModifier> modifiers = new List<GenerationModifier>();
        [Tooltip("Sonraki bölüme getirdiği gözle görülür kurallar (Karanlık, Dev Avı...).")]
        public List<RoomRule> rules = new List<RoomRule>();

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
