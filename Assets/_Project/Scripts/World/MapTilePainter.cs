using System;
using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Üretilen MapData'yı Tilemap'lere çizer: yürünebilir hücreler zemin katmanına,
    /// yürünebilir alana komşu duvarlar duvar katmanına (çarpışma bu katmandadır).
    /// Derindeki kaya çizilmez. Harita hücresi (x,y) = Tilemap hücresi (x,y).
    /// </summary>
    public class MapTilePainter : MonoBehaviour
    {
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private Tilemap wallTilemap;
        [SerializeField] private MapTileSet tileSet;

        public Tilemap FloorTilemap => floorTilemap;
        public Tilemap WallTilemap => wallTilemap;
        public MapTileSet TileSet => tileSet;

        public void Configure(Tilemap floor, Tilemap walls, MapTileSet set)
        {
            floorTilemap = floor;
            wallTilemap = walls;
            tileSet = set;
        }

        /// <summary>Önceki haritayı siler ve yenisini çizer.</summary>
        public void Paint(MapData map)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            if (floorTilemap == null || wallTilemap == null)
                throw new InvalidOperationException("MapTilePainter: zemin ve duvar Tilemap'leri atanmamış.");
            if (tileSet == null || !tileSet.IsComplete)
                throw new InvalidOperationException("MapTilePainter: tile seti eksik (en az zemin ve duvar gerekli).");

            Clear();

            var count = map.Width * map.Height;
            var positions = new Vector3Int[count];
            var floorTiles = new TileBase[count];
            var wallTiles = new TileBase[count];

            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var i = y * map.Width + x;
                    var type = map.Get(x, y);
                    positions[i] = new Vector3Int(x, y, 0);

                    if (MapData.IsWalkableType(type))
                        floorTiles[i] = tileSet.FloorFor(type);
                    else if (map.IsEdgeWall(new Vector2Int(x, y)))
                        wallTiles[i] = tileSet.wall;
                }
            }

            // Toplu çizim tek tek SetTile'dan çok daha hızlıdır; null girişler boş bırakılır.
            floorTilemap.SetTiles(positions, floorTiles);
            wallTilemap.SetTiles(positions, wallTiles);
            floorTilemap.CompressBounds();
            wallTilemap.CompressBounds();
        }

        public void Clear()
        {
            if (floorTilemap != null)
                floorTilemap.ClearAllTiles();
            if (wallTilemap != null)
                wallTilemap.ClearAllTiles();
        }

        /// <summary>Harita hücresinin dünya koordinatındaki merkezi (oyuncu/düşman yerleştirmek için).</summary>
        public Vector3 CellCenter(Vector2Int cell) =>
            floorTilemap.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }
}
