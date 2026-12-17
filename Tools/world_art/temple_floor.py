# Yosunlu Tapinak zemini (SHA-273): kesintisiz (torus) kesme tas doseme. Zindanin duzensiz taslarinin aksine tapinak
# zemini sirali buyuk dikdortgen levhalar (her sirada kayik derz), bazi levhalarda oyulmus yilan / gunes isareti,
# derzlerden ve genis lekelerde levha ustune tasan yosun, yer yer kuru yaprak. Renkler yesile calan gri; okunurluk icin
# kayadan (temple_rock) belirgin acik. Kullanim: python3 temple_floor.py <cikti.png> [seed]
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import write_png
from dungeon_floor import smooth_noise, quantize

SIZE = 384
ROW_H = 32                      # levha sirasinin yuksekligi (384 / 32 = 12 sira)
WIDTHS = (32, 40, 48, 48, 64)   # levha genislikleri
STONES = [(86, 92, 84), (80, 87, 80), (92, 96, 88), (76, 82, 76), (88, 90, 82), (82, 90, 86)]
MORTAR = (30, 36, 30)
MOSS_DARK = (46, 62, 42)
MOSS = (62, 84, 52)
MOSS_LIGHT = (82, 106, 62)
LEAF = (104, 92, 56)
CARVE = (58, 64, 58)
CARVE_LIGHT = (108, 114, 104)


def rows_of_slabs(rnd):
    # Her sira icin levha sinirlari: toplam SIZE, ilk sinir rastgele kaydirilir (torus: son levha basa baglanir).
    rows = []
    for r in range(SIZE // ROW_H):
        cuts, x = [], rnd.randrange(0, 48)
        start = x
        while x < start + SIZE:
            cuts.append(x % SIZE)
            w = rnd.choice(WIDTHS)
            if start + SIZE - (x + w) < min(WIDTHS):
                w = start + SIZE - x
            x += w
        rows.append(sorted(cuts))
    return rows


def slab_at(cuts, x):
    # x'i iceren levhanin (baslangic, genislik) cifti.
    for i, c in enumerate(cuts):
        nxt = cuts[(i + 1) % len(cuts)]
        w = (nxt - c) % SIZE or SIZE
        if (x - c) % SIZE < w:
            return c, w
    return cuts[0], SIZE


def carving(kind, u, v, w, h):
    # Levha icinde oyma: 0 yilan halkasi, 1 gunes / goz, 2 capraz isaret. u, v levha icindeki piksel.
    cx, cy = w / 2 - 0.5, h / 2 - 0.5
    dx, dy = u - cx, v - cy
    d = math.hypot(dx, dy)
    if kind == 0:
        ang = math.atan2(dy, dx)
        ring = 6.5 + 1.2 * math.sin(ang * 1.0)
        return abs(d - ring) < 0.9 or (d < 2.2 and dx > 0)
    if kind == 1:
        return abs(d - 4.5) < 0.8 or d < 1.5 or (abs(abs(dx) - abs(dy)) < 0.7 and 6.5 < d < 8.5)
    return (abs(dx) < 0.8 and abs(dy) < 6) or (abs(dy) < 0.8 and abs(dx) < 6)


def build(seed):
    rnd = random.Random(seed)
    rows = rows_of_slabs(rnd)
    shade = {}
    carved = {}
    big = smooth_noise(rnd, 6)
    moss = smooth_noise(rnd, 7)
    moss_fine = smooth_noise(rnd, 24)
    leaves = smooth_noise(rnd, 12)
    grain = smooth_noise(rnd, 64)
    for r, cuts in enumerate(rows):
        for c in cuts:
            shade[(r, c)] = (rnd.choice(STONES), rnd.uniform(-6, 6))
            if rnd.random() < 0.04:
                carved[(r, c)] = rnd.randrange(3)
    cracks = set()
    for _ in range(40):
        x, y = rnd.randrange(SIZE), rnd.randrange(SIZE)
        for _ in range(rnd.randint(4, 10)):
            cracks.add((x % SIZE, y % SIZE))
            x += rnd.choice((-1, 0, 1))
            y += rnd.choice((0, 1))

    out = []
    for y in range(SIZE):
        r = y // ROW_H
        v = y % ROW_H
        line = []
        for x in range(SIZE):
            start, w = slab_at(rows[r], x)
            u = (x - start) % SIZE
            m = moss(x, y) + 0.25 * (moss_fine(x, y) - 0.5)
            mortar = v == 0 or u == 0
            if mortar:
                c = MOSS_DARK if m > 0.58 else MORTAR
                if m > 0.7:
                    c = MOSS
            else:
                base, k = shade[(r, start)]
                # Levhanin ust ve sol kenari aydinlik, alt ve sag kenari golgeli (ustten isik).
                if v == 1 or u == 1:
                    k += 12
                elif v == ROW_H - 1 or u == w - 1:
                    k -= 12
                k += (big(x, y) - 0.5) * 20
                # Tas dokusu: ince benekler ve seyrek koyu gozenekler.
                k += (grain(x, y) - 0.5) * 14
                roll = rnd.random()
                if roll < 0.08:
                    k -= 9
                elif roll < 0.12:
                    k += 7
                c = tuple(ch + k for ch in base)
                kind = carved.get((r, start))
                if kind is not None and carving(kind, u, v, w, ROW_H):
                    c = CARVE
                elif kind is not None and carving(kind, u, v - 1, w, ROW_H):
                    c = CARVE_LIGHT
                if (x, y) in cracks:
                    c = MORTAR
                # Yosun derzden levhaya tasar: derze yakin ve yosunlu bolgede.
                edge = min(v, u, ROW_H - 1 - v, w - 1 - u)
                lim = 0.73 + 0.03 * min(edge, 4) + rnd.uniform(-0.03, 0.03)
                if m > lim:
                    c = MOSS_LIGHT if (m > lim + 0.08 and rnd.random() < 0.25) else MOSS
                    if edge <= 1:
                        c = MOSS_DARK
                elif leaves(x, y) > 0.8 and rnd.random() < 0.08:
                    c = LEAF
            line.append(tuple(max(0, min(255, int(ch))) for ch in c) + (255,))
        out.append(line)
    return quantize(out)


if __name__ == '__main__':
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 7
    write_png(sys.argv[1], SIZE, SIZE, build(seed))
