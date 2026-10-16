using System;
using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Üretilen MapData'yı Tilemap'lere çizer: yürünebilir hücreler zemin katmanına,
    /// yürünebilir alana komşu duvarlar duvar katmanına (çarpışma bu katmandadır), çukurlar çukur katmanına.
    /// Duvarlar 3/4 bakışla çizilir (bkz. DungeonTiling): odanın üst duvarının tuğla yüzü 2 sıra görünür.
    /// Derindeki kaya çizilmez. Harita hücresi (x,y) = Tilemap hücresi (x,y).
    /// </summary>
    public class MapTilePainter : MonoBehaviour
    {
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private Tilemap wallTilemap;
        [SerializeField] private MapTileSet tileSet;
        [SerializeField] private Tilemap pitTilemap;

        public Tilemap FloorTilemap => floorTilemap;
        public Tilemap PitTilemap => pitTilemap;
        public Tilemap WallTilemap => wallTilemap;
        public MapTileSet TileSet => tileSet;

        public void Configure(Tilemap floor, Tilemap walls, MapTileSet set)
        {
            floorTilemap = floor;
            wallTilemap = walls;
            tileSet = set;
        }

        public void SetPitTilemap(Tilemap pits) => pitTilemap = pits;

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

            // Bir sıra fazlası: en üst odanın tuğla yüzünün üst sırası haritanın dışına taşabilir.
            var rows = map.Height + 1;
            var count = map.Width * rows;
            var positions = new Vector3Int[count];
            var floorTiles = new TileBase[count];
            var wallTiles = new TileBase[count];
            var pitTiles = new TileBase[count];

            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var i = y * map.Width + x;
                    var cell = new Vector2Int(x, y);
                    var type = map.Get(cell);
                    positions[i] = new Vector3Int(x, y, 0);

                    if (type != CellType.Wall)
                    {
                        floorTiles[i] = tileSet.FloorAt(type, cell);
                    }
                    else
                    {
                        var piece = DungeonTiling.PieceAt(map, cell);
                        var mask = piece == WallPiece.Top ? DungeonTiling.TopMask(map, cell) : 0;
                        wallTiles[i] = tileSet.WallFor(piece, mask, cell, map.IsEdgeWall(cell));
                    }
                    if (type == CellType.Pit)
                        pitTiles[i] = tileSet.pit;
                }
            }

            // Toplu çizim tek tek SetTile'dan çok daha hızlıdır; null girişler boş bırakılır.
            floorTilemap.SetTiles(positions, floorTiles);
            wallTilemap.SetTiles(positions, wallTiles);
            floorTilemap.CompressBounds();
            wallTilemap.CompressBounds();
            if (pitTilemap != null)
            {
                pitTilemap.SetTiles(positions, pitTiles);
                pitTilemap.CompressBounds();
            }
        }

        public void Clear()
        {
            if (floorTilemap != null)
                floorTilemap.ClearAllTiles();
            if (wallTilemap != null)
                wallTilemap.ClearAllTiles();
            if (pitTilemap != null)
                pitTilemap.ClearAllTiles();
        }

        /// <summary>Harita hücresinin dünya koordinatındaki merkezi (oyuncu/düşman yerleştirmek için).</summary>
        public Vector3 CellCenter(Vector2Int cell) =>
            floorTilemap.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }
}
