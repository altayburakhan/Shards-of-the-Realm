# HUD parcalari (ahsap + altin kabartma, 1 piksel = 1 canvas birimi). Ejderha basinin paletiyle.
# Kullanim: python3 hud_art.py <cikti_klasoru> [ejderha.png]
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def hx(s): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), 255)
T = (0, 0, 0, 0)
OUT = hx('#020103')
BR_D, BR, BR_L, BR_H, BR_W = hx('#3e1d18'), hx('#94774b'), hx('#bd9564'), hx('#dfbd84'), hx('#fef0ab')
W_DD, W_D, W_M, W_L = hx('#371e1d'), hx('#4d2a1d'), hx('#784b31'), hx('#976848')
IN_D, IN = hx('#170c1c'), hx('#2c2131')

def canvas(w, h, c=T): return [[c] * w for _ in range(h)]

G_W, G_H, G_L, G_M, G_D, G_S = hx('#fef0ab'), hx('#ecd493'), hx('#dfbd84'), hx('#bd9564'), hx('#94774b'), hx('#4f443d')
GEM_L, GEM, GEM_D = hx('#f2735a'), hx('#c8283a'), hx('#6e1228')
# Yuvarlak (dis bukey) altin kabartma, isik sol ustten: ust/sol kenarda distan ice acik -> koyu,
# alt/sag kenarda distan ice koyu -> acik (kabartmanin ust yuzu isik alir).
# Ejderhadaki gibi: govde kahve, isik alan yuzler altin.
LIT = [G_H, G_L, G_M, G_D, W_L, W_M]
SHADE = [BR_D, W_D, W_M, W_L, G_D, G_M]

def wood(px, n):
    for y in range(n):
        for x in range(n):
            plank = y % 8
            c = W_M
            if plank == 0: c = W_DD
            elif plank == 1: c = W_L
            elif plank == 5 and (x * 7 + y) % 11 < 6: c = W_D
            elif plank == 3 and (x * 5 + y * 3) % 13 < 3: c = W_D
            px[y][x] = c

def frame(px, w, h, band, pulse=0):
    # band: kabartma kalinligi (dis ve ic cizgi haric). pulse>0: her pulse pikselde bir pul cikintisi.
    ramp = lambda r, d: r[min(len(r) - 1, (d - 1) * len(r) // band)]
    for y in range(h):
        for x in range(w):
            dist = {'t': y, 'l': x, 'b': h - 1 - y, 'r': w - 1 - x}
            side = min('tlbr', key=lambda k: dist[k])
            d = dist[side]
            if d > band + 1: continue
            if d == 0 or d == band + 1:
                px[y][x] = OUT; continue
            light = side in 'tl'
            px[y][x] = ramp(LIT if light else SHADE, d)
            along = x if side in 'tb' else y
            if pulse and 1 < d < band:
                # oyma halkalar (ejderha boynuzundaki gibi): koyu yiv, hemen yaninda isik
                if along % pulse == 0: px[y][x] = BR_D
                elif along % pulse == 1: px[y][x] = G_H if d < band - 1 else G_M
    return px

def boss(px, cx, cy, r=4.4):
    # Kose kabarasi: altin kubbe, ortasinda kirmizi tas.
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            if not (0 <= y < len(px) and 0 <= x < len(px[0])): continue
            dx, dy = x - cx, y - cy
            q = dx * dx + dy * dy
            if q > (r + 0.6) ** 2: continue
            if q > (r - 0.5) ** 2: px[y][x] = OUT; continue
            if q <= 1.7 ** 2:
                px[y][x] = GEM_L if dx + dy < -1.5 else (GEM_D if dx + dy > 1.2 else GEM)
                continue
            t = (dx + dy) / (2 * r)
            px[y][x] = G_H if t < -0.45 else G_L if t < -0.2 else G_M if t < 0.1 else G_D if t < 0.35 else G_S

def bar():
    # 40x40, 9-slice kenar 12; orta 16x16 dosenir (Tiled). Ahsap kalaslar, altin kabartma cerceve, koselerde tasli kabara.
    n = 40; px = canvas(n, n)
    wood(px, n)
    frame(px, n, n, 6, pulse=8)
    for i in range(8, n - 8):
        px[8][i] = W_DD; px[i][8] = W_DD
    for c in ((4.5, 4.5), (n - 5.5, 4.5), (4.5, n - 5.5), (n - 5.5, n - 5.5)):
        boss(px, *c)
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

def plaque():
    # 40x40, 9-slice kenar 12; bolum/altin levhasi. Seritle ayni ahsap ama cercevesi farkli: koyu demir bant, ince altin
    # ic cizgi, koselerde perçinli altin L kosebent (seritteki oymali kabartma ve tasli kabaralar yerine).
    n = 40; px = canvas(n, n)
    wood(px, n)
    arm = 11
    for y in range(n):
        for x in range(n):
            dist = {'t': y, 'l': x, 'b': n - 1 - y, 'r': n - 1 - x}
            side = min('tlbr', key=lambda k: dist[k])
            d = dist[side]
            light = side in 'tl'
            corner = min(x, n - 1 - x) < arm and min(y, n - 1 - y) < arm
            if d == 0 or d == 4: px[y][x] = OUT
            elif d <= 3:
                if corner:
                    px[y][x] = (G_H if light else G_M) if d == 1 else (G_L if light else G_D) if d == 2 else G_S
                else:
                    px[y][x] = IN if d == 1 and light else IN_D if d < 3 else OUT
            elif d == 5: px[y][x] = G_L if light else G_D
            elif d == 6: px[y][x] = W_DD
    # Kosebent uclari koyu cizgiyle biter; koselerde perçin.
    for c in range(1, 4):
        for (x, y) in ((arm, c), (c, arm), (n - 1 - arm, c), (n - 1 - c, arm),
                       (arm, n - 1 - c), (c, n - 1 - arm), (n - 1 - arm, n - 1 - c), (n - 1 - c, n - 1 - arm)):
            px[y][x] = OUT
    for (x, y) in ((2, 2), (n - 3, 2), (2, n - 3), (n - 3, n - 3)):
        px[y][x] = G_W
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

def slot():
    # 16x16, 9-slice kenar 4, ortasi duz (Sliced): ince altin kabartma, icerisi gomuk koyu oyuk.
    n = 16; px = canvas(n, n, IN)
    frame(px, n, n, 2)
    for i in range(3, n - 3):
        px[3][i] = OUT; px[i][3] = OUT
        px[n - 4][i] = IN if i > 3 else px[n - 4][i]
    for i in range(4, n - 4):
        px[4][i] = IN_D; px[i][4] = IN_D
    for i in range(3, n - 3):
        px[n - 4][i] = OUT; px[i][n - 4] = OUT
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

def health_fill():
    # 4x8: ust parlak satir, kirmizi govde, alt golge.
    rows = [hx('#f2735a'), hx('#d9363e'), hx('#c8283a'), hx('#c8283a'), hx('#c8283a'), hx('#b02236'), hx('#9a1b30'), hx('#6e1228')]
    return 4, 8, [[c] * 4 for c in rows]

def dragon(path, cut_x=9, cut_from_y=13):
    # Duz 2D ejderha basi (PixelLab, saga bakar). Ensesi dikey duz kesilir (boynuz haric): kesik kenar
    # seridin yan kenarina yaslanir. Sonra bos kenarlar kirpilir.
    w, h, px = read_png(path)
    px = [list(r) for r in px]
    for y in range(cut_from_y, h):
        for x in range(cut_x):
            px[y][x] = T
        if px[y][cut_x][3] > 0:
            px[y][cut_x] = OUT
    pts = [(x, y) for y in range(h) for x in range(w) if px[y][x][3] > 0]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    return x1 - x0 + 1, y1 - y0 + 1, [row[x0:x1 + 1] for row in px[y0:y1 + 1]]

if __name__ == '__main__':
    out = sys.argv[1]
    for name, fn in (('hud_bar', bar), ('hud_plaque', plaque), ('hud_slot', slot), ('hud_health_fill', health_fill)):
        write_png(os.path.join(out, name + '.png'), *fn())
    if len(sys.argv) > 2:
        write_png(os.path.join(out, 'hud_dragon.png'), *dragon(sys.argv[2]))
