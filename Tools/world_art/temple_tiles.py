# Yosunlu Tapinak seti (SHA-273): zindan setinin araclariyla (dungeon_tiles, dungeon_rock, dungeon_pit, wall_torch) ayni
# karo parcalari, tapinagin kaynak ve renkleriyle:
#   zemin        : temple_floor.py (kesme tas levhalar, oyma isaretler, yosun)
#   duvar yuzu   : source/temple/wall/w0..w13.png, zindan yuzlerinin PixelLab (edit_image_pro_flash) ile tapinaga
#                  cevrilmisi: w0-w1 duz, w2-w3 kok surmus catlak, w4-w5 yosun ve sarmasik, w6-w7 yilan oymasi,
#                  w8-w9 gozleri parlayan yilan totemi, w10-w11 koklerin yardigi cokuntu, w12-w13 sarkan yosun ve kok.
#   kaya         : dungeon_rock, yesile calan koyu tas
#   cukur        : dungeon_pit, tapinak taslariyla
#   isik         : wall_torch, alev yerine soluk yesil ruh atesi
#   susler       : source/temple/props
# Kullanim: python3 temple_tiles.py <cikti klasoru>
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import write_png
import dungeon_tiles, dungeon_rock, dungeon_pit, wall_torch, temple_floor

dungeon_tiles.SRC = os.path.join(HERE, 'source', 'temple')
dungeon_tiles.FACE_COUNT = 14
dungeon_tiles.FLOOR = temple_floor
# Kenar cizgisi yesile calan acik tas: duvarin zemine bakan kenari karanlikta da secilsin.
dungeon_tiles.RIM = (128, 146, 120, 255)
dungeon_tiles.RIM_INNER = (66, 80, 62, 255)
dungeon_tiles.RIM_DARK = (10, 14, 10, 255)
dungeon_tiles.PEBBLE = (70, 82, 64, 255)

dungeon_rock.ROCKS = [(30, 36, 30), (33, 39, 32), (28, 33, 29), (32, 38, 34)]
dungeon_rock.CREVICE_COLOR = (10, 13, 10)

dungeon_pit.STONES = temple_floor.STONES
dungeon_pit.MORTAR_COLOR = temple_floor.MORTAR
dungeon_pit.MOSS = temple_floor.MOSS
dungeon_pit.LIP = (118, 132, 110)
dungeon_pit.VOID = (5, 8, 6)

MOSS_TOP = [(48, 70, 40, 255), (62, 88, 48, 255), (84, 112, 60, 255)]
VINE = (28, 44, 26, 255)
LEAF = (64, 104, 46, 255)
LEAF_LIGHT = (96, 138, 62, 255)


def moss_on_top(px, mask, open_, variant):
    # SHA-280: duvar ustunde zemine bakan kenarda yosun yastiklari; kenar cizgisinin ustune tasar.
    if not open_:
        return
    T = dungeon_tiles.T
    rnd = random.Random(8000 + 31 * mask + 5 * open_ + variant)
    rims = [(x, y) for y in range(T) for x in range(T) if px[y][x] == dungeon_tiles.RIM]
    if not rims:
        return
    for _ in range(rnd.choice((1, 1, 2, 2, 3))):
        cx, cy = rnd.choice(rims)
        r = rnd.uniform(3.0, 6.5)
        for y in range(T):
            for x in range(T):
                d = math.hypot(x - cx, (y - cy) * 1.3)
                if d > r + rnd.uniform(-0.6, 0.6) or px[y][x][3] == 0:
                    continue
                k = 2 if d < r * 0.45 and rnd.random() < 0.6 else 1 if d < r * 0.8 else 0
                px[y][x] = MOSS_TOP[k]


def hanging_vines(rows, index):
    # SHA-280: tugla yuze ustteki kaya sacagindan sarkan sarmasiklar (yuz basina 0-3 dal, yaprakli).
    T = dungeon_tiles.T
    rnd = random.Random(9000 + index)
    used = []
    for _ in range(rnd.choice((0, 1, 2, 2, 3))):
        x = rnd.randint(3, T - 4)
        if any(abs(x - u) < 6 for u in used):
            continue
        used.append(x)
        top = next((y for y in range(len(rows)) if rows[y][x] != dungeon_tiles.KEY), dungeon_tiles.FILL_ROWS)
        length = rnd.randint(10, 34)
        side = rnd.choice((-1, 1))
        wob = rnd.uniform(0, 6.28)
        for k in range(length):
            y = top + k
            if y >= len(rows) - 3:
                break
            sx = x + int(round(math.sin(k * 0.35 + wob) * 0.8))
            rows[y][sx] = VINE
            if k % 4 == 2 and k < length - 1:
                for dx, dy, col in ((side, 0, LEAF), (2 * side, 0, LEAF_LIGHT), (side, 1, LEAF), (2 * side, -1, LEAF_LIGHT)):
                    if 0 <= sx + dx < T and y + dy < len(rows) - 3:
                        rows[y + dy][sx + dx] = col
                side = -side
        # Dalin bittigi yerde sarkan yaprak.
        end = min(top + length, len(rows) - 4)
        rows[end][x] = LEAF_LIGHT
        # Basinda sacaga tutunan yosun.
        for dx in (-2, -1, 0, 1, 2):
            if 0 <= x + dx < T:
                rows[top][x + dx] = MOSS_TOP[1 if abs(dx) < 2 else 0]
                if abs(dx) < 2:
                    rows[top - 1][x + dx] = MOSS_TOP[2]


dungeon_tiles.TOP_DECOR = moss_on_top
dungeon_tiles.FACE_DECOR = hanging_vines

# Ruh atesi: koyu yesilden neredeyse beyaz acik yesile.
wall_torch.FLAME = [(24, 84, 40, 255), (46, 150, 70, 255), (96, 208, 110, 255), (170, 244, 170, 255), (232, 255, 228, 255)]


def main(out):
    dungeon_tiles.main(out)
    write_png(os.path.join(out, 'pit.png'), *dungeon_pit.build(7))
    wall_torch.main(out)


if __name__ == '__main__':
    main(sys.argv[1])
