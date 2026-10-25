# Ana menunun ayarlar dugmesi: altin cark (8 dis, ortada delik), koyu kontur, isik sol ustten. HUD paletiyle.
# Kullanim: python3 gear_icon.py <cikti.png>
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png
from hud_art import T, OUT, G_W, G_H, G_L, G_M, G_D

S = 26
TEETH = 8
R_BODY, R_TOOTH, R_HOLE = 9.2, 12.6, 2.8

def inside(x, y):
    dx, dy = x + 0.5 - S / 2, y + 0.5 - S / 2
    r = math.hypot(dx, dy)
    if r < R_HOLE:
        return False
    # Disler yatay, dikey ve caprazlarda; her biri adimin ~ uctebiri genisliginde.
    a = (math.atan2(dy, dx) / (2 * math.pi) * TEETH) % 1.0
    tooth = min(a, 1.0 - a) < 0.27
    return r <= (R_TOOTH if tooth else R_BODY)

def gear():
    solid = [[inside(x, y) for x in range(S)] for y in range(S)]
    px = [[T] * S for _ in range(S)]
    for y in range(S):
        for x in range(S):
            if not solid[y][x]:
                continue
            edge = any(not (0 <= x + i < S and 0 <= y + j < S and solid[y + j][x + i])
                       for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                px[y][x] = OUT
                continue
            dx, dy = x + 0.5 - S / 2, y + 0.5 - S / 2
            r = math.hypot(dx, dy)
            # Isik sol ustten: sol ust yuz acik, sag alt koyu; deligin cevresi ice dogru gomuk (ters isik).
            light = -(dx + dy) / max(r, 0.001)
            if r < R_HOLE + 1.3:
                light = -light
            c = G_W if light > 0.75 else G_H if light > 0.3 else G_L if light > -0.3 else G_M if light > -0.75 else G_D
            px[y][x] = c
    return S, S, px

if __name__ == '__main__':
    write_png(sys.argv[1], *gear())
