# Buyucu sinif armasi (ana menu sinif karti, 64x64): koyu mor run diski, altin cerceve, ortada asa (eski armanin
# asasi, source/mage_crest_staff.png), capraz koselerde dort temel elementin kuresi (Ates, Su, Yildirim, Toprak).
# Savasci armasi gibi kalkan/rozet duruyor; isik sol ustten.
# Kullanim: python3 class_crest_mage.py <cikti.png>
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def hx(s, a=255): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), a)
T = (0, 0, 0, 0)
OUT = hx('#0a0712')
STONE = [hx(c) for c in ('#140e24', '#1d1533', '#271d44', '#332656', '#41306a')]
GOLD = [hx(c) for c in ('#4a3018', '#7a5424', '#b08436', '#dcb456', '#f6dc8c')]
RUNE = [hx(c) for c in ('#4a3a8a', '#7a62d0', '#b8a4ff')]
# Element kureleri: (koyu, ana, acik, parilti)
ORBS = {
    'fire': [hx('#5a1408'), hx('#c8401a'), hx('#ff8a2a'), hx('#ffe6a0')],
    'water': [hx('#0c2458'), hx('#2a62c8'), hx('#5aa8ff'), hx('#d8f0ff')],
    'lightning': [hx('#5a4a08'), hx('#c8a418'), hx('#ffe24a'), hx('#fffbe0')],
    'earth': [hx('#1c2a10'), hx('#4a6a22'), hx('#86a83a'), hx('#e8f0b0')],
}
# Kurenin icindeki element isareti (5x5, '#': parlak).
GLYPHS = {
    'fire': ['..#..', '.##..', '.###.', '#####', '.###.'],
    'water': ['..#..', '.###.', '#####', '#####', '.###.'],
    'lightning': ['..##.', '.##..', '####.', '.##..', '.#...'],
    'earth': ['.....', '..#..', '.###.', '#####', '#####'],
}
GLOW = {'fire': (255, 120, 40), 'water': (90, 170, 255), 'lightning': (255, 230, 80), 'earth': (150, 200, 80)}

S = 64
CX, CY = 31.5, 32.5
R = 27.0


def clamp(v, a=0.0, b=1.0): return a if v < a else b if v > b else v
def ramp(r, t): return r[int(clamp(t) * (len(r) - 1) + 0.5)]


def blend(dst, src):
    a = src[3] / 255
    if a <= 0:
        return dst
    da = dst[3] / 255
    oa = a + da * (1 - a)
    if oa <= 0:
        return T
    c = [int((src[i] * a + dst[i] * da * (1 - a)) / oa + 0.5) for i in range(3)]
    return (c[0], c[1], c[2], int(oa * 255 + 0.5))


def medallion(px):
    for y in range(S):
        for x in range(S):
            d = math.hypot(x - CX, y - CY)
            if d > R + 0.5:
                continue
            # Isik sol ustten: (-1,-1) yonu.
            lx, ly = (x - CX) / R, (y - CY) / R
            light = clamp(0.5 - 0.45 * (lx + ly) / 1.414)
            if d > R - 0.5:
                c = OUT
            elif d > R - 4:
                # Altin cerceve: kabartma, dista ve icte koyu cizgi.
                edge = (d - (R - 4)) / 3.5
                bevel = light + 0.25 * (0.5 - abs(edge - 0.5))
                c = ramp(GOLD, bevel) if R - 3.6 < d < R - 0.9 else GOLD[0]
            elif d > R - 5:
                c = OUT
            else:
                # Ic tas: merkezde biraz acik, kenarda koyu.
                t = 0.25 + 0.5 * light * (1 - 0.6 * d / R) + 0.2 * (1 - d / R)
                c = ramp(STONE, t)
                # Run halkasi: ince parlak cizgi ve sekiz run cizigi.
                ring = abs(d - (R - 9.5))
                ang = (math.degrees(math.atan2(y - CY, x - CX)) + 360) % 45
                if ring < 0.55:
                    c = RUNE[0]
                elif ring < 2.2 and 20 < ang < 25:
                    c = RUNE[1]
            px[y][x] = c


def orb(px, ox, oy, kind, r=6.3):
    pal = ORBS[kind]
    g = GLOW[kind]
    # Hale: yumusak parilti.
    for y in range(S):
        for x in range(S):
            d = math.hypot(x + 0.5 - ox, y + 0.5 - oy)
            if r < d < r + 2.6:
                a = int(110 * (1 - (d - r) / 2.6))
                px[y][x] = blend(px[y][x], (g[0], g[1], g[2], a))
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - ox, y + 0.5 - oy
            d = math.hypot(dx, dy)
            if d > r:
                continue
            if d > r - 1:
                c = OUT
            else:
                # Kure golgesi: isik sol ust.
                t = clamp(0.62 - 0.55 * (dx + dy) / (r * 1.414) - 0.25 * (d / r) ** 2)
                c = pal[0] if t < 0.2 else pal[1] if t < 0.5 else pal[2]
            px[y][x] = c
    # Element isareti ortada, parilti noktasi sol ustte.
    gx, gy = int(ox) - 2, int(oy) - 2
    for j, line in enumerate(GLYPHS[kind]):
        for i, ch in enumerate(line):
            if ch == '#':
                px[gy + j][gx + i] = pal[3]
    hx_, hy_ = int(ox - r * 0.55), int(oy - r * 0.55)
    px[hy_][hx_] = blend(px[hy_][hx_], (255, 255, 255, 200))


def staff(px, path):
    w, h, src = read_png(path)
    off_x, off_y = (S - w) // 2, (S - h) // 2
    for y in range(h):
        for x in range(w):
            c = src[y][x]
            if c[3] == 0:
                continue
            tx, ty = x + off_x, y + off_y
            if 0 <= tx < S and 0 <= ty < S:
                px[ty][tx] = blend(px[ty][tx], c)


def main(out):
    px = [[T] * S for _ in range(S)]
    medallion(px)
    # Asanin basi ustte: kureler run halkasinin iki yaninda, ust ikisi basin altinda.
    orb(px, CX - 14.5, CY - 3, 'fire')
    orb(px, CX + 15.5, CY - 3, 'water')
    orb(px, CX - 10.5, CY + 13, 'lightning')
    orb(px, CX + 11.5, CY + 13, 'earth')
    staff(px, os.path.join(os.path.dirname(__file__), 'source', 'mage_crest_staff.png'))
    write_png(out, S, S, px)


if __name__ == '__main__':
    main(sys.argv[1])
