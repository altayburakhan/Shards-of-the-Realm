# Yosunlu Tapinak zemini (SHA-273, SHA-280): kesintisiz (torus) tapinak dosemesi. Zindanin tugla sirali gri taslarinin
# aksine buyuk kare levhalar (64, 64x32, 32 px karisik dizilim), yesile calan kum tasi rengi; bazi buyuk levhalarda
# oyulmus yilan halkasi / gunes madalyonu. Uzerinde orman geri almis: genis yosun halilari (zeminin ~%40'i, organik
# kenarli, ustu acik alti koyu), derzlerden fiskiran ot tutamlari, levhalarin ustunden kivrila kivrila gecen yaprakli
# sarmasiklar, seyrek kucuk soluk ciceker ve kuru yapraklar. Kayadan (temple_rock) belirgin acik kalir.
# Kullanim: python3 temple_floor.py <cikti.png> [seed]
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import write_png
from dungeon_floor import smooth_noise, quantize

SIZE = 384
GRID = 32
# Yesile calan kum tasi (zindanin morumsu grisinden ayrilsin).
STONES = [(98, 100, 82), (92, 96, 78), (104, 104, 86), (88, 93, 78), (100, 98, 80), (94, 100, 84)]
MORTAR = (34, 40, 30)
MOSS_DARK = (42, 60, 36)
MOSS = (58, 82, 46)
MOSS_MID = (68, 94, 52)
MOSS_LIGHT = (88, 114, 62)
GRASS = (86, 126, 54)
GRASS_TIP = (120, 152, 70)
VINE = (28, 44, 26)
VINE_LIGHT = (62, 86, 44)
LEAF = (64, 104, 46)
LEAF_LIGHT = (96, 138, 62)
DRY_LEAF = (112, 96, 56)
FLOWER = (196, 190, 132)
CARVE = (62, 66, 54)
CARVE_LIGHT = (122, 124, 104)


def slabs(rnd):
    # 32'lik izgarayi levhalara boler: once 2x2 kareler, sonra 2x1 / 1x2, kalan 1x1. Torus: kenardan tasan levha
    # karsi kenardan devam eder. Donus: hucre -> (levha kimligi), levha kimligi -> (x0, y0, w, h).
    n = SIZE // GRID
    owner = {}
    rects = []
    cells = [(x, y) for y in range(n) for x in range(n)]
    rnd.shuffle(cells)
    for shape in ((2, 2), (2, 1), (1, 2), (1, 1)):
        for x, y in cells:
            if (x, y) in owner:
                continue
            w, h = shape
            if shape != (1, 1) and rnd.random() < 0.35:
                continue
            part = [((x + i) % n, (y + j) % n) for j in range(h) for i in range(w)]
            if any(p in owner for p in part):
                continue
            for p in part:
                owner[p] = len(rects)
            rects.append((x * GRID, y * GRID, w * GRID, h * GRID))
    return owner, rects


def carving(kind, u, v, w, h):
    # Levha icinde oyma: 0 yilan halkasi (basi icte), 1 gunes madalyonu, 2 cift cerceve.
    cx, cy = w / 2 - 0.5, h / 2 - 0.5
    dx, dy = u - cx, v - cy
    d = math.hypot(dx, dy)
    if kind == 0:
        ang = math.atan2(dy, dx)
        ring = 11 + 1.4 * math.sin(ang * 3)
        return abs(d - ring) < 1.0 or (abs(d - 5) < 0.9 and dx > -1) or d < 1.6
    if kind == 1:
        rays = abs(math.sin(math.atan2(dy, dx) * 6)) > 0.8 and 9 < d < 14
        return abs(d - 7) < 0.8 or d < 2.2 or rays
    return (u in (4, w - 5) and 4 <= v <= h - 5) or (v in (4, h - 5) and 4 <= u <= w - 5)


def wrapped(x, y):
    return x % SIZE, y % SIZE


def vines(rnd, count):
    # Her sarmasik: torusta kivrilan 2 px govde (koyu alt, acik ust), birkac pikselde bir sirayla iki yana yaprak.
    stem, leaves = {}, {}
    for _ in range(count):
        x, y = rnd.uniform(0, SIZE), rnd.uniform(0, SIZE)
        ang = rnd.uniform(0, 2 * math.pi)
        curl = rnd.uniform(0.04, 0.08) * rnd.choice((-1, 1))
        phase = rnd.uniform(0, 6.28)
        length = rnd.randint(80, 180)
        side = 1
        for t in range(length):
            ang += curl * math.sin(t * 0.05 + phase)
            x += math.cos(ang)
            y += math.sin(ang)
            stem[wrapped(int(x), int(y) + 1)] = VINE
            stem.setdefault(wrapped(int(x), int(y)), VINE_LIGHT)
            if t % 7 == 3:
                # Yaprak: govdeye dik yonde kalp gibi 3x3 kume, ucu acik, kenari koyu.
                nx, ny = -math.sin(ang) * side, math.cos(ang) * side
                cx, cy = x + nx * 3, y + ny * 3
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        if abs(dx) + abs(dy) == 2 and rnd.random() < 0.6:
                            continue
                        col = LEAF_LIGHT if dy < 0 or (dx == 0 and dy == 0 and rnd.random() < 0.5) else LEAF
                        leaves[wrapped(int(round(cx)) + dx, int(round(cy)) + dy)] = col
                leaves[wrapped(int(round(x + nx * 1.5)), int(round(y + ny * 1.5)))] = VINE
                leaves.setdefault(wrapped(int(round(cx)), int(round(cy)) + 2), VINE)
                side = -side
    return stem, leaves


def build(seed):
    rnd = random.Random(seed)
    owner, rects = slabs(rnd)
    shade = [(rnd.choice(STONES), rnd.uniform(-6, 6)) for _ in rects]
    carved = {}
    for i, (_, _, w, h) in enumerate(rects):
        if w == h == 2 * GRID and rnd.random() < 0.3:
            carved[i] = rnd.randrange(3)
    big = smooth_noise(rnd, 6)
    moss = smooth_noise(rnd, 7)
    moss_fine = smooth_noise(rnd, 24)
    moss_tex = smooth_noise(rnd, 48)
    dry = smooth_noise(rnd, 12)
    grain = smooth_noise(rnd, 64)

    # Yosun maskesi: genis lekeler + ince kenar oynamasi; derzde esik dusuk (yosun derzden baslar).
    def moss_value(x, y):
        return moss(x, y) + 0.3 * (moss_fine(x, y) - 0.5)

    def slab_of(x, y):
        i = owner[(x // GRID, y // GRID)]
        x0, y0, w, h = rects[i]
        return i, (x - x0) % SIZE, (y - y0) % SIZE, w, h

    def is_mortar(x, y):
        _, u, v, w, h = slab_of(x, y)
        return u == 0 or v == 0

    mask = [[False] * SIZE for _ in range(SIZE)]
    for y in range(SIZE):
        for x in range(SIZE):
            th = 0.55 if is_mortar(x, y) else 0.61
            mask[y][x] = moss_value(x, y) + rnd.uniform(-0.012, 0.012) > th

    stem, leaves = vines(rnd, 13)
    cracks = set()
    for _ in range(30):
        x, y = rnd.randrange(SIZE), rnd.randrange(SIZE)
        for _ in range(rnd.randint(4, 10)):
            cracks.add(wrapped(x, y))
            x += rnd.choice((-1, 0, 1))
            y += rnd.choice((0, 1))

    # Ot tutamlari: derz uzerinde, yosun kenarina yakin; 2-4 piksel yukari bakan yapraklar.
    grass = {}
    for _ in range(140):
        x, y = rnd.randrange(SIZE), rnd.randrange(SIZE)
        for _ in range(12):
            if is_mortar(x, y):
                break
            y = (y + 1) % SIZE
        for blade in range(rnd.randint(2, 4)):
            bx = x + blade - 1
            hgt = rnd.randint(2, 4)
            for k in range(hgt):
                grass[wrapped(bx + (k // 2) * (blade - 1), y - k)] = GRASS_TIP if k == hgt - 1 else GRASS
    flowers = set()
    for _ in range(26):
        flowers.add((rnd.randrange(SIZE), rnd.randrange(SIZE)))

    out = []
    for y in range(SIZE):
        line = []
        for x in range(SIZE):
            i, u, v, w, h = slab_of(x, y)
            mortar = u == 0 or v == 0
            if mortar:
                c = MORTAR
            else:
                base, k = shade[i]
                # Levhanin ust ve sol kenari aydinlik, alt ve sag kenari golgeli (ustten isik).
                if v == 1 or u == 1:
                    k += 12
                elif v == h - 1 or u == w - 1:
                    k -= 12
                k += (big(x, y) - 0.5) * 18
                k += (grain(x, y) - 0.5) * 14
                roll = rnd.random()
                if roll < 0.07:
                    k -= 9
                elif roll < 0.1:
                    k += 7
                c = tuple(ch + k for ch in base)
                kind = carved.get(i)
                if kind is not None and carving(kind, u, v, w, h):
                    c = CARVE
                elif kind is not None and carving(kind, u, v - 1, w, h):
                    c = CARVE_LIGHT
                if (x, y) in cracks:
                    c = MORTAR
                if dry(x, y) > 0.78 and rnd.random() < 0.1:
                    c = DRY_LEAF
            if mask[y][x]:
                up = mask[(y - 1) % SIZE][x]
                down = mask[(y + 1) % SIZE][x]
                t = moss_tex(x, y) + rnd.uniform(-0.08, 0.08)
                c = MOSS_LIGHT if t > 0.68 else MOSS_MID if t > 0.45 else MOSS
                if mortar:
                    c = MOSS_DARK
                # Yosun halisinin ust kenari isik alir, alt kenari zemine golge birakir.
                if not up:
                    c = MOSS_LIGHT
                elif not down:
                    c = MOSS_DARK
                if (x, y) in flowers:
                    c = FLOWER
            elif mask[(y - 1) % SIZE][x] and not mortar:
                # Halinin hemen altinda tasa dusen ince golge.
                c = tuple(ch - 16 for ch in c)
            if (x, y) in grass and not mask[y][x]:
                c = grass[(x, y)]
            if (x, y) in leaves:
                c = leaves[(x, y)]
            elif (x, y) in stem:
                c = stem[(x, y)]
            if False:
                c = leaves[(x, y)]
            line.append(tuple(max(0, min(255, int(ch))) for ch in c) + (255,))
        out.append(line)
    return quantize(out)


if __name__ == '__main__':
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 7
    write_png(sys.argv[1], SIZE, SIZE, build(seed))
