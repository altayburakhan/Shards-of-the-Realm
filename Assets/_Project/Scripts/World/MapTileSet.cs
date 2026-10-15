using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Hücre türlerinin hangi tile ile çizileceği. Farklı biyomlar için farklı setler oluşturulabilir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Map Tile Set", fileName = "MapTileSet")]
    public class MapTileSet : ScriptableObject
    {
        [Tooltip("Oda zemini (zorunlu)")]
        public TileBase floor;

        [Tooltip("Koridor zemini; boşsa oda zemini kullanılır")]
        public TileBase corridor;

        [Tooltip("Kapı; boşsa oda zemini kullanılır")]
        public TileBase door;

        [Tooltip("Duvar (zorunlu)")]
        public TileBase wall;

        public bool IsComplete => floor != null && wall != null;

        /// <summary>Yürünebilir hücrenin zemin tile'ı. Duvar için null.</summary>
        public TileBase FloorFor(CellType type)
        {
            switch (type)
            {
                case CellType.Floor:
                    return floor;
                case CellType.Corridor:
                    return corridor != null ? corridor : floor;
                case CellType.Door:
                    return door != null ? door : floor;
                default:
                    return null;
            }
        }
    }
}
