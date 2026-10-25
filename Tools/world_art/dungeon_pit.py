# Zindan cukuru (32x32, biyom karosu: 32 piksel = 1 hucre): tas dosemede kirik kenarli, hucreyi neredeyse dolduran delik.
# 3/4 bakista karsi (kuzey) ic duvarin tas orgusu gorunur ve asagi dogru kararip bosluga karisir; guney kenarda kirik
# taslarin isik alan dudagi, kenardan zemine sacilan catlaklar ve birkac tas kirintisi. Disi saydam: alttaki zemin
# dokusu (dungeon_floor.py) gorunur. Renkler zeminin paletinden.
# Kullanim: python3 dungeon_pit.py <cikti.png> [seed]
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import write_png
from dungeon_floor import STONES, MORTAR_COLOR, MOSS

S = 32
T = (0, 0, 0, 0)
CX, CY = 15.5, 15.5
RX, RY = 13.6, 13.0
VOID = (7, 7, 10)
WALL_ROWS = 11         # karsi ic duvarin gorunen yuksekligi (piksel)
LIP = (122, 122, 130)  # guney kenarin isik alan tas dudagi


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (255,)


def build(seed):
    rnd = random.Random(seed)
    # Kirik kenar: aciya gore degisen yaricap (kucuk adimli rastgele yuruyus, kapali dongu).
    steps = 48
    jag = [0.0] * steps
    for i in range(1, steps):
        jag[i] = max(-1.6, min(1.2, jag[i - 1] + rnd.uniform(-0.9, 0.9)))
    drift = jag[-1] / steps
    jag = [j - drift * i for i, j in enumerate(jag)]

    def edge(x, y):
        dx, dy = (x + 0.5 - CX) / RX, (y + 0.5 - CY) / RY
        a = (math.atan2(dy, dx) / (2 * math.pi)) % 1.0
        r = (abs(dx) ** 3 + abs(dy) ** 3) ** (1 / 3)  # yuvarlatilmis kare
        return r * (1 + jag[int(a * steps) % steps] / RX)

    hole = [[edge(x, y) <= 1.0 for x in range(S)] for y in range(S)]
    px = [[T] * S for _ in range(S)]

    # Deligin her sutununda en ust hucre: karsi ic duvar oradan baslar.
    top = [next((y for y in range(S) if hole[y][x]), None) for x in range(S)]
    brick = [rnd.choice(STONES) for _ in range(64)]
    for y in range(S):
        for x in range(S):
            if not hole[y][x]:
                continue
            d = y - top[x]
            if d < WALL_ROWS:
                # Tas orgu: 3 piksellik siralar, siralar yarim kaydirilmis 6 piksellik taslar; asagi dogru kararir.
                row, off = d // 3, (d // 3) * 3
                col = (x + off) // 6
                mortar = d % 3 == 2 or (x + off) % 6 == 0
                base = MORTAR_COLOR if mortar else brick[(row * 7 + col) % len(brick)]
                k = 1.1 - 0.09 * d
                px[y][x] = shade(base, k) if k > 0.12 else VOID + (255,)
            else:
                px[y][x] = VOID + (255,)

    def outside(x, y):
        return 0 <= x < S and 0 <= y < S and not hole[y][x]

    # Kenar: deligin hemen disi. Guney yarida isik alan kirik tas dudagi, kuzeyde golgede kalan koyu kenar.
    for y in range(S):
        for x in range(S):
            if hole[y][x]:
                continue
            near = [(x + i, y + j) for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))
                    if 0 <= x + i < S and 0 <= y + j < S and hole[y + j][x + i]]
            if not near:
                continue
            below = any(j > y for _, j in near)   # deligin kuzey kenari (delik asagida)
            above = any(j < y for _, j in near)   # deligin guney kenari (delik yukarida)
            if above and not below:
                px[y][x] = shade(LIP, rnd.uniform(0.9, 1.08))
            elif below:
                px[y][x] = shade(MORTAR_COLOR, 0.8)
            else:
                px[y][x] = shade(rnd.choice(STONES), 0.75)
    # Guney dudaginin altinda tasin kalinligi: bir sira koyu kenar.
    for y in range(S - 1, 0, -1):
        for x in range(S):
            if px[y][x] == T and px[y - 1][x][:3] != T[:3] and px[y - 1][x][0] >= LIP[0] * 0.85:
                px[y][x] = shade(MORTAR_COLOR, 1.0)

    # Kenardan zemine sacilan catlaklar (koyu zikzak) ve kirintilar.
    cracks = 0
    for _ in range(40):
        if cracks == 4:
            break
        a = rnd.uniform(0, 2 * math.pi)
        x, y = CX + math.cos(a) * (RX + 0.5), CY + math.sin(a) * (RY + 0.5)
        ix, iy = int(x), int(y)
        if not (1 <= ix < S - 1 and 1 <= iy < S - 1) or px[iy][ix] != T:
            continue
        cracks += 1
        for _ in range(rnd.randint(3, 5)):
            if not (0 <= ix < S and 0 <= iy < S) or px[iy][ix] != T:
                break
            px[iy][ix] = MORTAR_COLOR + (230,)
            ix += 1 if math.cos(a) > 0.35 else -1 if math.cos(a) < -0.35 else rnd.choice((-1, 0, 1))
            iy += 1 if math.sin(a) > 0.35 else -1 if math.sin(a) < -0.35 else rnd.choice((-1, 0, 1))
    pebbles = 0
    for _ in range(60):
        if pebbles == 3:
            break
        a = rnd.uniform(0, 2 * math.pi)
        x = int(CX + math.cos(a) * (RX + 2.5))
        y = int(CY + math.sin(a) * (RY + 2.5))
        if not (0 <= x < S - 1 and 0 <= y < S - 1) or any(px[y + j][x + i] != T for i in (0, 1) for j in (0, 1)):
            continue
        pebbles += 1
        stone = rnd.choice(STONES)
        px[y][x] = shade(stone, 1.25)
        px[y][x + 1] = shade(stone, 1.0)
        px[y + 1][x] = shade(stone, 0.85)
        px[y + 1][x + 1] = shade(MORTAR_COLOR, 1.0)
    # Kuzey ic duvarin ust kenarinda birkac yosun lekesi.
    for x in range(S):
        if top[x] is not None and rnd.random() < 0.2:
            px[top[x]][x] = shade(MOSS, 1.0)
    return S, S, px


if __name__ == '__main__':
    write_png(sys.argv[1], *build(int(sys.argv[2]) if len(sys.argv) > 2 else 7))
