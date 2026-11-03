# HUD parcalari, kristal temasi (1 piksel = 1 canvas birimi): koyu civit tas zemin, gumus kabartma cerceve, ince lavanta
# ic cizgi, koselerde parlayan mor kristal taslar ve kenar boyunca kristal kirigi bicimli kucuk sus cikintilari.
# Eski ahsap/altin cizimin (hud_art.py) yerine; dosya adlari ve olculeri ayni (sahneler yeniden kurulmadan degisir).
# Kullanim: python3 hud_crystal_art.py <cikti_klasoru> [kristal_ornament.png]
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def hx(s): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), 255)
T = (0, 0, 0, 0)
OUT = hx('#07050d')
# Tas zemin (koyu civit / mor).
ST_DD, ST_D, ST_M, ST_L = hx('#120d22'), hx('#1a1430'), hx('#221a3d'), hx('#2b2149')
# Gumus kabartma (isik sol ustten).
SV_W, SV_H, SV_L, SV_M, SV_D, SV_S = hx('#dcd8ea'), hx('#b7b2cc'), hx('#8f89a8'), hx('#6c6688'), hx('#4a4464'), hx('#322c46')
# Lavanta ic cizgi ve kristal.
LAV = hx('#8c7bb0')
CR_W, CR_L, CR, CR_D, CR_DD = hx('#e6dcf8'), hx('#b19ad6'), hx('#8a6dbd'), hx('#5f4792'), hx('#3a2a60')
IN_D, IN = hx('#0c0918'), hx('#171128')

LIT = [SV_H, SV_L, SV_M, SV_D]
SHADE = [SV_S, SV_D, SV_M, SV_L]

def canvas(w, h, c=T): return [[c] * w for _ in range(h)]

def stone(px, n):
    # Faset dokulu tas: capraz cizgilerle bolunmus soluk yuzeyler (kristalin icinden bakilmis gibi), cok hafif.
    for y in range(n):
        for x in range(n):
            a = (x + y) % 16
            b = (x - y) % 16
            c = ST_M
            if a == 0 or b == 0: c = ST_D
            elif a == 1 and (x // 4) % 2 == 0: c = ST_L
            elif (x * 7 + y * 3) % 23 == 0: c = ST_DD
            px[y][x] = c

def frame(px, w, h, band, shards=0):
    # band: gumus kabartma kalinligi (dis ve ic cizgi haric). shards>0: her shards pikselde bir kristal kirigi cikintisi.
    ramp = lambda r, d: r[min(len(r) - 1, (d - 1) * len(r) // band)]
    for y in range(h):
        for x in range(w):
            dist = {'t': y, 'l': x, 'b': h - 1 - y, 'r': w - 1 - x}
            side = min('tlbr', key=lambda k: dist[k])
            d = dist[side]
            if d > band + 2: continue
            if d == 0 or d == band + 1:
                px[y][x] = OUT; continue
            if d == band + 2:
                px[y][x] = LAV if side in 'tl' else CR_DD; continue
            light = side in 'tl'
            px[y][x] = ramp(LIT if light else SHADE, d)
            along = x if side in 'tb' else y
            if shards and 1 < d < band:
                # Kenar boyunca kucuk kristal kirigi: ortada parlak, iki yaninda koyu yiv.
                k = along % shards
                if k == 0: px[y][x] = CR_L if light else CR
                elif k in (1, shards - 1): px[y][x] = CR_D
    return px

def gem(px, cx, cy, r=4.2):
    # Kose tasi: gumus yuvada elmas bicimli mor kristal, sol ustte parlak, sag altta koyu; ortasinda isik.
    for y in range(int(cy - r - 2), int(cy + r + 3)):
        for x in range(int(cx - r - 2), int(cx + r + 3)):
            if not (0 <= y < len(px) and 0 <= x < len(px[0])): continue
            dx, dy = x - cx, y - cy
            q = abs(dx) + abs(dy)  # elmas
            if q > r + 1.6: continue
            if q > r + 0.6: px[y][x] = OUT; continue
            if q > r - 0.4: px[y][x] = SV_L if dx + dy < 0 else SV_D; continue
            if abs(dx) + abs(dy) <= 1.0: px[y][x] = CR_W; continue
            t = (dx + dy) / (2 * r)
            px[y][x] = CR_L if t < -0.2 else CR if t < 0.1 else CR_D if t < 0.3 else CR_DD

def bar():
    # 40x40, 9-slice kenar 12; orta 16x16 dosenir (Tiled). Tas zemin, gumus cerceve, kirik suslu kenar, koselerde kristal.
    n = 40; px = canvas(n, n)
    stone(px, n)
    frame(px, n, n, 5, shards=8)
    for c in ((4.5, 4.5), (n - 5.5, 4.5), (4.5, n - 5.5), (n - 5.5, n - 5.5)):
        gem(px, *c)
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

def plaque():
    # 40x40, 9-slice kenar 12; bolum/altin levhasi: ayni tas, daha ince gumus cerceve, koselerde kirik bicimli
    # gumus kosebent ve kucuk kristal.
    n = 40; px = canvas(n, n)
    stone(px, n)
    frame(px, n, n, 3)
    arm = 10
    for i in range(arm):
        for (x, y) in ((i, 1), (1, i), (n - 1 - i, 1), (n - 2, i), (i, n - 2), (1, n - 1 - i), (n - 1 - i, n - 2), (n - 2, n - 1 - i)):
            if 0 < x < n - 1 and 0 < y < n - 1:
                px[y][x] = SV_W if i < 3 else SV_H
    for c in ((5, 5), (n - 6, 5), (5, n - 6), (n - 6, n - 6)):
        gem(px, c[0], c[1], r=2.2)
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

def slot():
    # 16x16, 9-slice kenar (sol 5, alt 4, sag 4, ust 5), ortasi duz: ince gumus kabartma, lavanta ic cizgi,
    # icerisi gomuk koyu civit oyuk.
    n = 16; px = canvas(n, n, IN)
    frame(px, n, n, 2)
    for i in range(4, n - 4):
        px[4][i] = IN_D; px[i][4] = IN_D
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    # Ust kenarin ortasinda kucuk kristal kivilcim.
    px[0][7] = OUT; px[0][8] = OUT; px[1][7] = CR_L; px[1][8] = CR
    return n, n, px

def health_fill():
    # 4x8: koyu kizil can (okunurluk icin kirmizi kalir, mora calar): ust parlak satir, govde, alt golge.
    rows = [hx('#f07a8c'), hx('#d2405a'), hx('#b8304e'), hx('#b8304e'), hx('#b8304e'), hx('#9a2546'), hx('#7c1c3e'), hx('#4e1230')]
    return 4, 8, [[c] * 4 for c in rows]

def muted(c, sat=0.62, val=0.9):
    # Rengi soldurur ve hafif koyulastirir (PixelLab'in doygun moru HUD'da goz yormasin).
    import colorsys
    r, g, b, a = c
    if a == 0: return c
    hh, ss, vv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    r2, g2, b2 = colorsys.hsv_to_rgb(hh, ss * sat, vv * val)
    return (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)

def ornament(path, flat_side_left=True):
    # PixelLab kristal kumesi: soldurulur, bos kenarlar kirpilir, eski ejderhayla ayni tuval (39x48) icine oturtulur.
    w, h, px = read_png(path)
    px = [[muted(c) for c in row] for row in px]
    pts = [(x, y) for y in range(h) for x in range(w) if px[y][x][3] > 0]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    cw, ch = x1 - x0 + 1, y1 - y0 + 1
    W, H = 39, 48
    out = canvas(W, H)
    ox = 0 if flat_side_left else W - cw
    oy = max(0, (H - ch) // 2)
    for y in range(min(ch, H)):
        for x in range(min(cw, W)):
            out[oy + y][ox + x] = px[y0 + y][x0 + x]
    return W, H, out

if __name__ == '__main__':
    out = sys.argv[1]
    for name, fn in (('hud_bar', bar), ('hud_plaque', plaque), ('hud_slot', slot), ('hud_health_fill', health_fill)):
        write_png(os.path.join(out, name + '.png'), *fn())
    if len(sys.argv) > 2:
        write_png(os.path.join(out, 'hud_dragon.png'), *ornament(sys.argv[2]))
