# Klasik zindan seti (bolum 1-24): PixelLab ciktilarini (source/dungeon) oyunun karo parcalarina cevirir. 32 piksel = 1 karo.
#   zemin              : dungeon_floor.py'nin kesintisiz tas dosemesi, 32x32 parcalara bolunur (floor_XX_YY: sutun, satir;
#                        satir 0 en ustte). Oyunda hucre (x, y) parcayi (x mod n, n-1 - y mod n) alir: karo siniri gorunmez.
#   wall/w0..w15.png   : 32x64 tuval, tugla yuz 10-53. satirlarda (44 px, ustte acik kenar). Oyunda yuz 2 karo (64 px):
#                        ustteki 20 satir duvar ustu dolgusuyla doldurulur, sonra ust/alt yarilara bolunur.
#   props/*.png        : susler, oldugu gibi kopyalanir.
# Duvar ustu burada cizilir (wall_top_MM_O_V: M kenar maskesi, O acik kenarlar (1 kuzey, 2 dogu, 4 bati), V cesit):
# koyu tas; komsusu duvar ustu olmayan kenarlar acik cizgili. Zemine bakan (acik) kenarlar duz degil, kirik tas gibi
# girintili cikintili (girintide saydam: oyunda alttaki zemin gorunur, MapTileSet.floorUnderWalls); kayaya bakanlar duz. Girinti derinligi karo koselerinde hep EDGE_END: komsu karolar kesintisiz birlesir. Iki kenarin
# bulustugu dis koseler yuvarlatilir. Derindeki kaya (rock_fill) ve zeminin ic koselerine kaya dolgusu (corner_trim) da
# buradan. Guney kenar duz kalir: duvar ustunun altinda ya tugla yuz ya da kaya vardir.
# Tugla yuzun alt kenari da hafif kirik (alt satirlarda birkac piksellik saydam oyuklar).
# Kullanim: python3 dungeon_tiles.py <cikti klasoru>
import math, os, sys, random
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import read_png, write_png
import dungeon_floor
import dungeon_rock

SRC = os.path.join(HERE, 'source', 'dungeon')
T = 32
FACE_TOP, FACE_BOTTOM = 10, 54   # kaynak tuvalde tugla yuzun satirlari (54 haric)
FILL_ROWS = 2 * T - (FACE_BOTTOM - FACE_TOP)

# Duvar ustu, derin kaya, yuzun ust dolgusu ve kose dolgulari bu anahtar renkle cizilir: oyunda RockFill shader'i bu
# pikselleri dunya konumuna gore rock.png'den (dungeon_rock.py) boyar, karo siniri gorunmez.
KEY = (255, 0, 255, 255)
ROCK_SEED = 11
FACE_LIP_MIN, FACE_LIP_MAX, FACE_LIP_END = 0, 7, 2   # tugla yuzun ustune sarkan kaya sacagi (piksel)
RIM = (150, 148, 156, 255)       # kenar cizgisi: duvarin zemine bakan ust kenari karanlikta da secilsin
RIM_INNER = (80, 78, 88, 255)    # cizginin ic yanindaki yumusak gecis
RIM_DARK = (12, 12, 16, 255)     # cizginin disindaki ince karanlik
FLOOR_SEED = 7
N, E, S, W = 1, 2, 4, 8
TOP_VARIANTS = 3
FACE_COUNT = 16                          # source/<biyom>/wall/w0..w{n-1}.png (temple_tiles.py degistirir)
FLOOR = dungeon_floor                    # zemin dokusunun modulu (build, SIZE)
ROCK = dungeon_rock
OPEN_N, OPEN_E, OPEN_W = 1, 2, 4
EDGE_MIN, EDGE_MAX, EDGE_END = 1, 7, 3   # kenar girintisinin derinligi (piksel)
CORNER_R = 11                            # dis kosenin yuvarlakligi (yaricap)
TRIM_R = 15                              # zemin ic kosesine konan kaya dolgusunun yaricapi
PEBBLE = (78, 80, 88, 255)               # girintiye dusmus kucuk tas
# Biyom suslemesi (temple_tiles.py): duvar ustune ve tugla yuze cizilen ekler (yosun, sarkan sarmasik). None: yok.
TOP_DECOR = None                         # f(px, mask, open_, variant) -> None
FACE_DECOR = None                        # f(rows, index) -> None; rows 64 satir (ust dolgu + yuz)


def top_fill(rows, seed=0):
    # Kaya: anahtar renk (doku oyunda shader'dan gelir).
    return [[KEY] * T for _ in range(rows)]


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
            # Iki acik kenarin bulustugu dis koseyi yuvarlat (ceyrek daire).
            for a, b, oa, ob in ((N, W, OPEN_N, OPEN_W), (N, E, OPEN_N, OPEN_E)):
                if mask & a and mask & b and open_ & oa and open_ & ob:
                    cx = x if b == W else T - 1 - x
                    if cx < CORNER_R and y < CORNER_R:
                        s = min(s, math.floor(CORNER_R - 0.5 - math.hypot(CORNER_R - cx, CORNER_R - y)))
            if s < 0:
                px[y][x] = PEBBLE if s == -1 and rnd.random() < 0.08 else (0, 0, 0, 0)
            elif s == 0:
                px[y][x] = RIM_DARK
            elif s == 1:
                px[y][x] = RIM
            elif s == 2:
                px[y][x] = RIM_INNER
    if TOP_DECOR is not None:
        TOP_DECOR(px, mask, open_, variant)
    return px


def corner_trim(corners, variant):
    # Zemin hucresinin alt kosesine (1 sol alt, 2 sag alt) yuvarlak kaya dolgusu: duvar ustuyle ayni tas ve kenar cizgisi,
    # yaricap biraz oynak. Kose noktasinin biraz disinda merkezli ceyrek daire: duvarlarin girintili kenarina yaslanir.
    rnd = random.Random(7000 + 10 * corners + variant)
    px = [[(0, 0, 0, 0)] * T for _ in range(T)]
    fill = top_fill(T, 7100 + 10 * corners + variant)
    phase = rnd.uniform(0, 2 * math.pi)
    for y in range(T):
        for x in range(T):
            best = -99
            for bit, cx in ((1, -2.5), (2, T + 1.5)):
                if not corners & bit:
                    continue
                cy = T + 1.5
                angle = math.atan2(cy - y, abs(x - cx))
                r = TRIM_R + 1.3 * math.sin(3 * angle + phase)
                best = max(best, math.floor(r - math.hypot(x - cx, y - cy)))
            if best < 0:
                continue
            px[y][x] = RIM_DARK if best == 0 else RIM if best == 1 else RIM_INNER if best == 2 else fill[y][x]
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
    rows = top_fill(FILL_ROWS) + [list(r) for r in src[FACE_TOP:FACE_BOTTOM]]
    rock_lip(rows, FILL_ROWS, 2000 + index)
    if FACE_DECOR is not None:
        FACE_DECOR(rows, index)
    return rows[:T], broken_bottom(rows[T:], 3000 + index)


def rock_lip(rows, top, seed):
    # Tugla yuzun ust kenari duz degil: kaya, duzensiz bir sacak gibi yuzun ustune sarkar; sacagin alt kenari acik
    # cizgili, altina yuze koyu golge duser. Karo uclarinda derinlik hep FACE_LIP_END: komsu yuzler kesintisiz.
    d = profile(random.Random(seed), FACE_LIP_MIN, FACE_LIP_MAX, FACE_LIP_END)
    for x in range(T):
        edge = top + d[x]
        for y in range(top, edge):
            rows[y][x] = KEY
        rows[edge][x] = RIM
        if edge + 1 < len(rows):
            rows[edge + 1][x] = RIM_DARK


def single_face():
    # Tek siralik ince duvar: acik kenar + tuglanin alt 30 satiri.
    _, _, src = read_png(os.path.join(SRC, 'wall', 'w0.png'))
    rows = [list(r) for r in src[FACE_TOP:FACE_TOP + 2]] + [list(r) for r in src[FACE_BOTTOM - (T - 2):FACE_BOTTOM]]
    rows[0] = list(KEY for _ in range(T))
    rock_lip(rows, 1, 2999)
    return broken_bottom(rows, 3999)


def main(out):
    os.makedirs(out, exist_ok=True)
    floor = FLOOR.build(FLOOR_SEED)
    n = FLOOR.SIZE // T
    for row in range(n):
        for col in range(n):
            part = [r[col * T:(col + 1) * T] for r in floor[row * T:(row + 1) * T]]
            write_png(os.path.join(out, f'floor_{col:02}_{row:02}.png'), T, T, part)
    for i in range(FACE_COUNT):
        upper, lower = face(i)
        write_png(os.path.join(out, f'face_{i:02}_upper.png'), T, T, upper)
        write_png(os.path.join(out, f'face_{i:02}_lower.png'), T, T, lower)
    write_png(os.path.join(out, 'face_single.png'), T, T, single_face())
    write_png(os.path.join(out, 'rock.png'), FLOOR.SIZE, FLOOR.SIZE, ROCK.build(ROCK_SEED))
    write_png(os.path.join(out, 'rock_fill.png'), T, T, top_fill(T))
    for variant in range(TOP_VARIANTS):
        for corners in (1, 2, 3):
            write_png(os.path.join(out, f'corner_trim_{corners}_{variant}.png'), T, T, corner_trim(corners, variant))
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
