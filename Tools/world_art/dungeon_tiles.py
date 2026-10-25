# Klasik zindan seti (bolum 1-24): PixelLab ciktilarini (source/dungeon) oyunun karo parcalarina cevirir. 32 piksel = 1 karo.
#   floor/f0..f15.png  : 32x32 zemin (create_tiles_pro, top-down). Hafifce koyulastirilir.
#   wall/w0..w15.png   : 32x64 tuval, tugla yuz 10-53. satirlarda (44 px, ustte acik kenar). Oyunda yuz 2 karo (64 px):
#                        ustteki 20 satir duvar ustu dolgusuyla doldurulur, sonra ust/alt yarilara bolunur.
#   props/*.png        : susler, oldugu gibi kopyalanir.
# Duvar ustu (16 cesit) burada cizilir: koyu tas, komsusu duvar ustu olmayan kenarlarda acik cizgi. Guney kenara cizgi
# cekilmez: duvar ustunun altinda ya tugla yuz (dolgusu ayni koyu tas) ya da kaya vardir.
# Kullanim: python3 dungeon_tiles.py <cikti klasoru>
import os, sys, random
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
from png import read_png, write_png

SRC = os.path.join(HERE, 'source', 'dungeon')
T = 32
FACE_TOP, FACE_BOTTOM = 10, 54   # kaynak tuvalde tugla yuzun satirlari (54 haric)
FILL_ROWS = 2 * T - (FACE_BOTTOM - FACE_TOP)

TOP = (24, 25, 31, 255)          # duvar ustu
TOP_SPECK = (31, 32, 39, 255)    # ustteki ufak tas lekeleri
RIM = (104, 108, 118, 255)       # kenar cizgisi
RIM_INNER = (58, 60, 69, 255)    # cizginin ic yanindaki yumusak gecis
RIM_DARK = (12, 12, 16, 255)     # cizginin disindaki ince karanlik
FLOOR_SHADE = 0.72               # zemin koyulasir (duvarla ayni tonda kalsin, isik zaten az)
FLOOR_GREY = 0.35                # zeminin mavimsi tonu bu oranda griye cekilir
N, E, S, W = 1, 2, 4, 8


def shade(px, k, grey=0.0):
    def one(r, g, b, a):
        l = (r + g + b) / 3
        r, g, b = (c + (l - c) * grey for c in (r, g, b))
        return (int(r * k), int(g * k), int(b * k), a)
    return [[one(*c) for c in row] for row in px]


def top_fill(rows, seed):
    rnd = random.Random(seed)
    px = [[TOP] * T for _ in range(rows)]
    for _ in range(rows * T // 40):
        x, y = rnd.randrange(T), rnd.randrange(rows)
        px[y][x] = TOP_SPECK
    return px


def wall_top(mask):
    px = top_fill(T, 1000 + mask)
    def line(points, color):
        for x, y in points:
            px[y][x] = color
    if mask & N:
        line([(x, 2) for x in range(T)], RIM_INNER)
    if mask & W:
        line([(2, y) for y in range(T)], RIM_INNER)
    if mask & E:
        line([(T - 3, y) for y in range(T)], RIM_INNER)
    if mask & N:
        line([(x, 0) for x in range(T)], RIM_DARK)
        line([(x, 1) for x in range(T)], RIM)
    if mask & W:
        line([(0, y) for y in range(T)], RIM_DARK)
        line([(1, y) for y in range(T)], RIM)
    if mask & E:
        line([(T - 1, y) for y in range(T)], RIM_DARK)
        line([(T - 2, y) for y in range(T)], RIM)
    return px


def face(index):
    w, h, src = read_png(os.path.join(SRC, 'wall', f'w{index}.png'))
    assert (w, h) == (T, 2 * T), (index, w, h)
    rows = top_fill(FILL_ROWS, 2000 + index) + [list(r) for r in src[FACE_TOP:FACE_BOTTOM]]
    return rows[:T], rows[T:]


def single_face():
    # Tek siralik ince duvar: acik kenar + tuglanin alt 30 satiri.
    _, _, src = read_png(os.path.join(SRC, 'wall', 'w0.png'))
    return [list(r) for r in src[FACE_TOP:FACE_TOP + 2]] + [list(r) for r in src[FACE_BOTTOM - (T - 2):FACE_BOTTOM]]


def main(out):
    os.makedirs(out, exist_ok=True)
    for i in range(16):
        w, h, px = read_png(os.path.join(SRC, 'floor', f'f{i}.png'))
        write_png(os.path.join(out, f'floor_{i:02}.png'), w, h, shade(px, FLOOR_SHADE, FLOOR_GREY))
    for i in range(16):
        upper, lower = face(i)
        write_png(os.path.join(out, f'face_{i:02}_upper.png'), T, T, upper)
        write_png(os.path.join(out, f'face_{i:02}_lower.png'), T, T, lower)
    write_png(os.path.join(out, 'face_single.png'), T, T, single_face())
    for mask in range(16):
        write_png(os.path.join(out, f'wall_top_{mask:02}.png'), T, T, wall_top(mask))
    for name in sorted(os.listdir(os.path.join(SRC, 'props'))):
        w, h, px = read_png(os.path.join(SRC, 'props', name))
        write_png(os.path.join(out, 'prop_' + name), w, h, px)


if __name__ == '__main__':
    main(sys.argv[1])
