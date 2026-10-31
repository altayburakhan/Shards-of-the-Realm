using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Oyun içinde saçın ince ayarı (CharacterLook her karede okur). Asset olduğu için Play modunda yapılan değişiklikler
    /// de kalır ve sahneler yeniden kurulunca silinmez (bileşendeki alan değil, dosya değişir).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Hair Tuning", fileName = "HairTuning")]
    public class HairTuning : ScriptableObject
    {
        [Tooltip("Önden ve arkadan bakışta saçın kayması (piksel, x sağa, y yukarı).")]
        public Vector2 frontBackNudge = new Vector2(-1.23f, 1.69f);
        [Tooltip("Yanlar ve çaprazlarda saçın kayması (piksel).")]
        public Vector2 sideNudge;

        [Header("Karakter yaratma ekranı")]
        [Tooltip("Önizlemede önden ve arkadan bakışta saçın kayması (karakter pikseli; 1/3 = bir arayüz birimi).")]
        public Vector2 creationFrontBackNudge = new Vector2(-2f / 3f, 0f);
        [Tooltip("Önizlemede yanlar ve çaprazlarda saçın kayması (karakter pikseli).")]
        public Vector2 creationSideNudge = new Vector2(1f / 3f, 0f);

        public static bool IsFrontOrBack(int direction) =>
            direction == Animation.Facing8.South || direction == Animation.Facing8.North;

        /// <summary>Oyun içinde saçın bu yöndeki kayması (piksel).</summary>
        public Vector2 InGame(int direction) => IsFrontOrBack(direction) ? frontBackNudge : sideNudge;

        /// <summary>Karakter yaratma önizlemesinde saçın bu yöndeki kayması (karakter pikseli).</summary>
        public Vector2 Creation(int direction) => IsFrontOrBack(direction) ? creationFrontBackNudge : creationSideNudge;
    }
}
