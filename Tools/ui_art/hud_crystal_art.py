# Menu ve pencerelerin dilimli kutusu (hud_slot), kristal temasi: ince gumus kabartma, lavanta ic cizgi, gomuk oyuk.
# Oyun ici HUD'un cizimleri hud_shard_art.py'de.
# Kullanim: python3 hud_crystal_art.py <cikti_klasoru>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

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

if __name__ == '__main__':
    write_png(os.path.join(sys.argv[1], 'hud_slot.png'), *slot())
