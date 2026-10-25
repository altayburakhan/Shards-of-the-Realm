# Klasik zindan seti (bolum 1-24): PixelLab ciktilarini (source/dungeon) oyunun karo parcalarina cevirir. 32 piksel = 1 karo.
#   zemin              : dungeon_floor.py'nin kesintisiz tas dosemesi, 32x32 parcalara bolunur (floor_XX_YY: sutun, satir;
#                        satir 0 en ustte). Oyunda hucre (x, y) parcayi (x mod n, n-1 - y mod n) alir: karo siniri gorunmez.
#   wall/w0..w15.png   : 32x64 tuval, tugla yuz 10-53. satirlarda (44 px, ustte acik kenar). Oyunda yuz 2 karo (64 px):
#                        ustteki 20 satir duvar ustu dolgusuyla doldurulur, sonra ust/alt yarilara bolunur.
#   props/*.png        : susler, oldugu gibi kopyalanir.
# Duvar ustu burada cizilir (wall_top_MM_O_V: M kenar maskesi, O acik kenarlar (1 kuzey, 2 dogu, 4 bati), V cesit):
# koyu tas; komsusu duvar ustu olmayan kenarlar acik cizgili. Zemine bakan (acik) kenarlar duz degil, kirik tas gibi
# girintili cikintili (girintide saydam: oyunda alttaki zemin gorunur, MapTileSet.floorUnderWalls); kayaya bakanlar duz. Girinti derinligi karo koselerinde hep EDGE_END: komsu karolar kesintisiz birlesir. Iki kenarin
# bulustugu dis koseler yuvarlatilir. Guney kenar duz kalir: duvar ustunun altinda ya tugla yuz ya da kaya vardir.
# Tugla yuzun alt kenari da hafif kirik (alt satirlarda birkac piksellik saydam oyuklar).
# Kullanim: python3 dungeon_tiles.py <cikti klasoru>
import os, sys, random
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import read_png, write_png
import dungeon_floor

SRC = os.path.join(HERE, 'source', 'dungeon')
T = 32
FACE_TOP, FACE_BOTTOM = 10, 54   # kaynak tuvalde tugla yuzun satirlari (54 haric)
FILL_ROWS = 2 * T - (FACE_BOTTOM - FACE_TOP)

TOP = (24, 25, 31, 255)          # duvar ustu
TOP_SPECK = (31, 32, 39, 255)    # ustteki ufak tas lekeleri
RIM = (104, 108, 118, 255)       # kenar cizgisi
RIM_INNER = (58, 60, 69, 255)    # cizginin ic yanindaki yumusak gecis
RIM_DARK = (12, 12, 16, 255)     # cizginin disindaki ince karanlik
FLOOR_SEED = 7
N, E, S, W = 1, 2, 4, 8
TOP_VARIANTS = 3
OPEN_N, OPEN_E, OPEN_W = 1, 2, 4
EDGE_MIN, EDGE_MAX, EDGE_END = 1, 7, 3   # kenar girintisinin derinligi (piksel)
CORNER_CUT = 9                           # dis kosenin yuvarlakligi
PEBBLE = (78, 80, 88, 255)               # girintiye dusmus kucuk tas


def top_fill(rows, seed):
    rnd = random.Random(seed)
    px = [[TOP] * T for _ in range(rows)]
    for _ in range(rows * T // 40):
        x, y = rnd.randrange(T), rnd.randrange(rows)
        px[y][x] = TOP_SPECK
    return px


def profile(rnd, lo, hi, end):
    # Kenar boyunca girinti derinligi: uclarda end, arada 1-2 piksellik adimlarla gezinen kirik cizgi.
    d = [end] * T
    v = end
    for t in range(2, T - 2):
        if rnd.random() < 0.45:
            v += rnd.choice((-2, -1, 1, 1, 2))
        v = max(lo, min(hi, v))
        d[t] = v
    # Uclara yumusak donus.
    for t in (1, T - 2):
        d[t] = (end + d[2 if t == 1 else T - 3]) // 2
    return d


def possible(mask, open_):
    return all(not open_ & o or mask & m for o, m in ((OPEN_N, N), (OPEN_E, E), (OPEN_W, W)))


def wall_top(mask, open_, variant):
    rnd = random.Random(5000 + 37 * mask + 7 * open_ + variant)
    px = top_fill(T, 1000 + mask + 16 * variant)
    straight = [0] * T

    def edge_profile(o):
        # Her kenar icin ayni sirada rastgele cekilir: acik olmasa da zar atilir, cesitler tutarli kalir.
        d = profile(rnd, EDGE_MIN, EDGE_MAX, EDGE_END)
        return d if open_ & o else straight

    edges = []
    if mask & N:
        edges.append((edge_profile(OPEN_N), lambda x, y: (y, x)))
    if mask & W:
        edges.append((edge_profile(OPEN_W), lambda x, y: (x, y)))
    if mask & E:
        edges.append((edge_profile(OPEN_E), lambda x, y: (T - 1 - x, y)))
    if not edges:
        return px
    for y in range(T):
        for x in range(T):
            s = 99
            for d, pos in edges:
                dist, t = pos(x, y)
                s = min(s, dist - d[t])
            # Iki kenarin bulustugu dis koseyi yuvarlat.
            for a, b, oa, ob in ((N, W, OPEN_N, OPEN_W), (N, E, OPEN_N, OPEN_E)):
                if mask & a and mask & b and open_ & oa and open_ & ob:
                    cx = x if b == W else T - 1 - x
                    s = min(s, y + cx - CORNER_CUT)
            if s < 0:
                px[y][x] = PEBBLE if s == -1 and rnd.random() < 0.08 else (0, 0, 0, 0)
            elif s == 0:
                px[y][x] = RIM_DARK
            elif s == 1:
                px[y][x] = RIM
            elif s == 2:
                px[y][x] = RIM_INNER
    return px


def broken_bottom(rows, seed):
    # Tugla yuzun alt kenari: birkac yerde 1-3 piksellik kirik oyuk, ustunde koyu golge. Karo uclarinda oyuk yok.
    rnd = random.Random(seed)
    d = [0] * T
    t = rnd.randint(2, 6)
    while t < T - 3:
        w = rnd.randint(2, 5)
        depth = rnd.randint(1, 3)
        for k in range(t, min(T - 2, t + w)):
            d[k] = depth if k not in (t, t + w - 1) else max(1, depth - 1)
        t += w + rnd.randint(3, 9)
    for x in range(T):
        for k in range(d[x]):
            rows[T - 1 - k][x] = (0, 0, 0, 0)
        if d[x]:
            rows[T - 1 - d[x]][x] = RIM_DARK
    return rows


def face(index):
    w, h, src = read_png(os.path.join(SRC, 'wall', f'w{index}.png'))
    assert (w, h) == (T, 2 * T), (index, w, h)
    rows = top_fill(FILL_ROWS, 2000 + index) + [list(r) for r in src[FACE_TOP:FACE_BOTTOM]]
    return rows[:T], broken_bottom(rows[T:], 3000 + index)


def single_face():
    # Tek siralik ince duvar: acik kenar + tuglanin alt 30 satiri.
    _, _, src = read_png(os.path.join(SRC, 'wall', 'w0.png'))
    rows = [list(r) for r in src[FACE_TOP:FACE_TOP + 2]] + [list(r) for r in src[FACE_BOTTOM - (T - 2):FACE_BOTTOM]]
    return broken_bottom(rows, 3999)


def main(out):
    os.makedirs(out, exist_ok=True)
    floor = dungeon_floor.build(FLOOR_SEED)
    n = dungeon_floor.SIZE // T
    for row in range(n):
        for col in range(n):
            part = [r[col * T:(col + 1) * T] for r in floor[row * T:(row + 1) * T]]
            write_png(os.path.join(out, f'floor_{col:02}_{row:02}.png'), T, T, part)
    for i in range(16):
        upper, lower = face(i)
        write_png(os.path.join(out, f'face_{i:02}_upper.png'), T, T, upper)
        write_png(os.path.join(out, f'face_{i:02}_lower.png'), T, T, lower)
    write_png(os.path.join(out, 'face_single.png'), T, T, single_face())
    for variant in range(TOP_VARIANTS):
        for open_ in range(8):
            for mask in range(16):
                if possible(mask, open_):
                    write_png(os.path.join(out, f'wall_top_{mask:02}_{open_}_{variant}.png'), T, T,
                              wall_top(mask, open_, variant))
    for name in sorted(os.listdir(os.path.join(SRC, 'props'))):
        w, h, px = read_png(os.path.join(SRC, 'props', name))
        write_png(os.path.join(out, 'prop_' + name), w, h, px)


if __name__ == '__main__':
    main(sys.argv[1])
