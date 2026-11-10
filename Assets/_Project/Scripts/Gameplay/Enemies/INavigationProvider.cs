using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Düşmanlara "oyuncuya hangi yönden gidilir" bilgisini veren yol bulucu.
    /// Gameplay kodu haritayı bilmez; harita tarafı (World) bunu uygular.
    /// </summary>
    public interface INavigationProvider
    {
        /// <summary>Dünya konumundan oyuncuya giden yolun yönü (birim vektör). Yol yoksa false.</summary>
        bool TryGetDirection(Vector2 worldPosition, out Vector2 direction);

        /// <summary>Dünya konumundan oyuncuya kaç hücre yürünür (duvarları dolanarak). Yol yoksa false.</summary>
        bool TryGetSteps(Vector2 worldPosition, out int steps);
    }
}
