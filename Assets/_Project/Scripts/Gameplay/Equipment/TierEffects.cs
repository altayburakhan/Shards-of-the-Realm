using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Tier efektlerinin PixelLab kareleri (vfx_workbench; Art/Characters/Effects/TierGlow). Resources/TierEffects'ten
    /// yüklenir (TierGlow çalışma anında eklenir, alanı yok). Beyaz tonlu olanlar tier rengine boyanır.
    ///   glint    : mavide arada bir parlayan dört köşeli pırıltı (boyanır)
    ///   sparkles : morda (ve turuncuda altın) yıldız pırıltıları ve yükselen ışıklar (boyanır)
    ///   embers   : turuncuda yükselen ateş közleri (kendi renginde)
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Tier Effects", fileName = "TierEffects")]
    public class TierEffects : ScriptableObject
    {
        public const string ResourcePath = "TierEffects";
        public const float Fps = 12f;

        public Sprite[] glint = new Sprite[0];
        public Sprite[] sparkles = new Sprite[0];
        public Sprite[] embers = new Sprite[0];
        [Tooltip("Işıktan etkilenmeyen sprite malzemesi (karanlıkta da parlasın).")]
        public Material material;

        private static TierEffects current;

        /// <summary>Oyunun kullandığı kareler (yoksa null: yalnızca kenar ve parıltı çizilir).</summary>
        public static TierEffects Current
        {
            get
            {
                if (current == null)
                    current = Resources.Load<TierEffects>(ResourcePath);
                return current;
            }
        }
    }
}
