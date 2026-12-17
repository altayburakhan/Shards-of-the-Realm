using System;
using System.Collections.Generic;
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
    /// Kırılmamış gizli odalar (kapısı dahil) kaya gibi çizilir: çevredeki duvarlar oda hiç yokmuş gibi görünür,
    /// kapı yerinde düz duvar durur. Reveal ile açılan oda gerçek haliyle yeniden çizilir.
    /// </summary>
    public class MapTilePainter : MonoBehaviour
    {
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private Tilemap wallTilemap;
        [SerializeField] private MapTileSet tileSet;
        [SerializeField] private Tilemap pitTilemap;
        [SerializeField] private Tilemap decorTilemap;
        [SerializeField] private Tilemap trimTilemap;

        public Tilemap FloorTilemap => floorTilemap;
        public Tilemap PitTilemap => pitTilemap;
        public Tilemap WallTilemap => wallTilemap;
        public Tilemap DecorTilemap => decorTilemap;
        public MapTileSet TileSet => tileSet;

        private MapData source;
        private readonly HashSet<Vector2Int> hidden = new HashSet<Vector2Int>();

        /// <summary>Hücre henüz açılmamış bir gizli odanın (ya da kapısının) parçası mı?</summary>
        public bool IsHidden(Vector2Int cell) => hidden.Contains(cell);

        public void Configure(Tilemap floor, Tilemap walls, MapTileSet set)
        {
            floorTilemap = floor;
            wallTilemap = walls;
            tileSet = set;
        }

        /// <summary>
        /// Bölgenin görünüşü (SHA-272): harita seti ve duvar / köşe katmanlarının kaya malzemesi. Boş olan değişmez.
        /// Sonraki Paint'ten itibaren geçerli.
        /// </summary>
        public void ApplyRegionLook(MapTileSet set, Material rockMaterial)
        {
            if (set != null && set.IsComplete)
                tileSet = set;
            if (rockMaterial == null)
                return;
            foreach (var map in new[] { wallTilemap, trimTilemap })
            {
                if (map != null && map.TryGetComponent(out TilemapRenderer renderer))
                    renderer.sharedMaterial = rockMaterial;
            }
        }

        public void SetPitTilemap(Tilemap pits) => pitTilemap = pits;

        /// <summary>Süs eşyaları katmanı (çarpışmasız; fıçı, kurukafa...). Boşsa süs çizilmez.</summary>
        public void SetDecorTilemap(Tilemap decor) => decorTilemap = decor;

        /// <summary>Zemin köşelerindeki kaya dolgusu katmanı (çarpışmasız, zeminin üstünde). Boşsa çizilmez.</summary>
        public void SetTrimTilemap(Tilemap trim) => trimTilemap = trim;

        /// <summary>Önceki haritayı siler ve yenisini çizer; gizli odalar kapalı (kaya) çizilir.</summary>
        public void Paint(MapData map)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            source = map;
            hidden.Clear();
            for (var i = 0; i < map.SecretDoors.Count && i < map.SecretRooms.Count; i++)
                hidden.UnionWith(map.SecretCells(i));
            Draw();
        }

        /// <summary>index'inci gizli odayı açar: oda ve kapısı gerçek haliyle (zemin) yeniden çizilir.</summary>
        public void Reveal(int index)
        {
            if (source == null || index < 0 || index >= source.SecretDoors.Count)
                return;
            var changed = false;
            foreach (var cell in source.SecretCells(index))
                changed |= hidden.Remove(cell);
            if (changed)
                Draw();
        }

        private static bool TouchesOpen(MapData map, Vector2Int cell)
        {
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && DungeonTiling.IsOpen(map, new Vector2Int(cell.x + dx, cell.y + dy)))
                        return true;
            return false;
        }

        private void Draw()
        {
            var map = hidden.Count == 0 ? source : source.WithWalls(hidden);
            if (floorTilemap == null || wallTilemap == null)
                throw new InvalidOperationException("MapTilePainter: zemin ve duvar Tilemap'leri atanmamış.");
            if (tileSet == null || !tileSet.IsComplete)
                throw new InvalidOperationException("MapTilePainter: tile seti eksik (en az zemin ve duvar gerekli).");

            Clear();

            // Bir sıra fazlası: en üst odanın tuğla yüzünün üst sırası haritanın dışına taşabilir. Derindeki kaya
            // çiziliyorsa harita dışına da kenar payı kadar kaya (kamera kenarda boşluk görmesin).
            var solidRock = tileSet.rockFill != null;
            var margin = solidRock ? MapTileSet.RockMargin : 0;
            var width = map.Width + 2 * margin;
            var rows = map.Height + 1 + 2 * margin;
            var count = width * rows;
            var positions = new Vector3Int[count];
            var floorTiles = new TileBase[count];
            var wallTiles = new TileBase[count];
            var pitTiles = new TileBase[count];
            var decorTiles = new TileBase[count];
            var trimTiles = new TileBase[count];

            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    var i = row * width + column;
                    var x = column - margin;
                    var y = row - margin;
                    var cell = new Vector2Int(x, y);
                    var type = map.Get(cell);
                    positions[i] = new Vector3Int(x, y, 0);

                    if (type != CellType.Wall)
                    {
                        floorTiles[i] = tileSet.FloorAt(type, cell);
                        decorTiles[i] = tileSet.PropFor(DungeonTiling.PropSpotAt(map, cell), cell);
                        trimTiles[i] = tileSet.CornerTrimFor(DungeonTiling.ConcaveCorners(map, cell), cell);
                    }
                    else
                    {
                        var piece = DungeonTiling.PieceAt(map, cell);
                        var mask = piece == WallPiece.Top ? DungeonTiling.TopMask(map, cell, solidRock) : 0;
                        var decorated = piece == WallPiece.FaceLower ? DungeonTiling.IsFaceDecorated(map, cell)
                            : piece == WallPiece.FaceUpper && DungeonTiling.IsFaceDecorated(map, cell + Vector2Int.down);
                        var open = piece == WallPiece.Top ? DungeonTiling.OpenEdges(map, cell) : 0;
                        wallTiles[i] = piece == WallPiece.None && solidRock
                            ? tileSet.rockFill
                            : tileSet.WallFor(piece, mask, cell, map.IsEdgeWall(cell), decorated, open);
                        if (tileSet.floorUnderWalls && wallTiles[i] != null && !hidden.Contains(cell) && TouchesOpen(map, cell))
                            floorTiles[i] = tileSet.UnderWallFloor(cell);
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
            if (decorTilemap != null)
            {
                decorTilemap.SetTiles(positions, decorTiles);
                decorTilemap.CompressBounds();
            }
            if (trimTilemap != null)
            {
                trimTilemap.SetTiles(positions, trimTiles);
                trimTilemap.CompressBounds();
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
            if (decorTilemap != null)
                decorTilemap.ClearAllTiles();
            if (trimTilemap != null)
                trimTilemap.ClearAllTiles();
        }

        /// <summary>Harita hücresinin dünya koordinatındaki merkezi (oyuncu/düşman yerleştirmek için).</summary>
        public Vector3 CellCenter(Vector2Int cell) =>
            floorTilemap.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));

        /// <summary>Dünya konumunun düştüğü harita hücresi.</summary>
        public Vector2Int WorldToCell(Vector3 position)
        {
            var cell = floorTilemap.WorldToCell(position);
            return new Vector2Int(cell.x, cell.y);
        }
    }
}
