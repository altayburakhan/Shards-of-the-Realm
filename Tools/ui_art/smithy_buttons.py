# Demirci dugmeleri ve istasyon simgeleri (smithy_panel ile ayni dil: perçinli demir kenar, pirinc koseler, bakir ic cizgi).
# Dugme 9 dilimli (kenarlar sol/sag 7, ust/alt 6 piksel); oyunda 1 piksel = 2 tuval birimi (1280x720).
# Durumlar: normal, hover (bakir cizgi koz gibi yanar, yuz isinir), press (yuz coker), active (secili: pirinc cizgi),
# disabled (soguk demir). Simgeler 16x16: pota, ors, raf.
# Kullanim: python3 smithy_buttons.py <cikti_klasoru>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

def hx(s, a=255): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), a)
T = (0, 0, 0, 0)
OUT = hx('#0b090b')
IRON_H, IRON_L, IRON_M, IRON_D, IRON_DD = hx('#8d8b96'), hx('#64636c'), hx('#46454c'), hx('#2c2b31'), hx('#1c1b20')
BRASS_W, BRASS_H, BRASS_L, BRASS_M, BRASS_D = hx('#fff0b8'), hx('#f0cf86'), hx('#cf9f55'), hx('#9c6d33'), hx('#5e3f1c')
COPPER_L, COPPER, COPPER_D = hx('#b0552e'), hx('#843a22'), hx('#4f2214')
EMBER_W, EMBER_H, EMBER, EMBER_D = hx('#fff2b0'), hx('#ffc75e'), hx('#ee8428'), hx('#a8441a')

def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3)) + (255,)

FACES = {
    'normal':   (hx('#33282a'), hx('#1c1516')),
    'hover':    (hx('#4a2e22'), hx('#2a1810')),
    'press':    (hx('#1d1617'), hx('#140f10')),
    'active':   (hx('#3d2c22'), hx('#21160f')),
    'disabled': (hx('#25232a'), hx('#18171b')),
}
LINES = {  # ic cizgi: ust/sol, alt/sag
    'normal':   (COPPER_L, COPPER_D),
    'hover':    (EMBER_H, EMBER),
    'press':    (COPPER, COPPER_D),
    'active':   (BRASS_H, BRASS_M),
    'disabled': (IRON_M, IRON_D),
}

W, H = 32, 20

def button(state):
    px = [[T] * W for _ in range(H)]
    top_face, bottom_face = FACES[state]
    line_lit, line_shade = LINES[state]
    for y in range(H):
        for x in range(W):
            dist = {'t': y, 'l': x, 'b': H - 1 - y, 'r': W - 1 - x}
            side = min('tlbr', key=lambda k: dist[k])
            d = dist[side]
            lit = side in 'tl'
            if d == 0:
                corner = (x in (0, W - 1)) and (y in (0, H - 1))
                px[y][x] = T if corner else OUT
            elif d == 1:
                px[y][x] = IRON_H if lit else IRON_D
                if state == 'press':
                    px[y][x] = IRON_D if lit else IRON_L
            elif d == 2:
                px[y][x] = IRON_L if lit else IRON_DD
                if state == 'press':
                    px[y][x] = IRON_DD if lit else IRON_M
            elif d == 3:
                px[y][x] = line_lit if lit else line_shade
            else:
                t = (y - 4) / max(1, H - 9)
                c = mix(top_face, bottom_face, min(1, max(0, t)))
                if y == 4:
                    # ic cizginin altinda ince isik (basiliyken golge)
                    c = mix(c, hx('#000000'), 0.5) if state == 'press' else mix(c, hx('#ffffff'), 0.07)
                if state == 'hover' and y >= H - 7:
                    # ocagin isigi alttan vurur
                    c = mix(c, EMBER_D, 0.22 * (y - (H - 7) + 1) / 3)
                if state == 'active' and y >= H - 6:
                    c = mix(c, BRASS_D, 0.18 * (y - (H - 6) + 1) / 2)
                px[y][x] = c
    # Pirinc kose basliklari (L), isik sol ustten; ortasinda percin.
    for cx, cy in ((0, 0), (W - 1, 0), (0, H - 1), (W - 1, H - 1)):
        sx = 1 if cx == 0 else -1
        sy = 1 if cy == 0 else -1
        for i in range(1, 5):
            for j in range(1, 5):
                if not (i <= 2 or j <= 2):
                    continue
                x, y = cx + sx * i, cy + sy * j
                edge_lit = (sx > 0 and i == 1) or (sy > 0 and j == 1)
                edge_shade = (sx < 0 and i == 1) or (sy < 0 and j == 1)
                c = BRASS_L
                if edge_lit: c = BRASS_H
                elif edge_shade: c = BRASS_M
                if (i == 4 or j == 4):
                    c = BRASS_D if (i == 4 and j > 2) or (j == 4 and i > 2) else c
                if state == 'disabled':
                    c = mix(c, IRON_M, 0.6)
                px[y][x] = c
        # percin: pirincin kosesinde parlak nokta
        rx, ry = cx + sx * 2, cy + sy * 2
        px[ry][rx] = mix(BRASS_W, IRON_L, 0.6) if state == 'disabled' else BRASS_W
    return px

# ---- Simgeler (16x16): O kontur ----

ICON_PAL = {
    '.': T, 'O': OUT,
    'h': IRON_H, 'l': IRON_L, 'm': IRON_M, 'd': IRON_D, 'k': IRON_DD,
    'W': EMBER_W, 'Y': EMBER_H, 'E': EMBER, 'r': EMBER_D,
    'B': BRASS_H, 'b': BRASS_L, 'n': BRASS_M,
    'w': hx('#976848'), 'v': hx('#6a432c'), 'u': hx('#4d2a1d'),
    'c': hx('#bfe9ff'), 'C': hx('#6fb7e8'), 'q': hx('#3c6f9e'),
    'g': hx('#8fd06a'), 'G': hx('#4f8a3a'),
    'p': hx('#c06a8a'), 'P': hx('#7a3552'),
}

CRUCIBLE = [
    "................",
    "....W....Y......",
    "...Y.E..W.E.....",
    "..OOOOOOOOOOOO..",
    ".OhYWWYYYWWYYhO.",
    ".OlEYYEEYYEEElO.",
    "OOOrEErrrEErrOOO",
    "OhOmmlllllllmOhO",
    "OOOmlhhhllllmOOO",
    "..OmlllllllmdO..",
    "..OmmlllllmmdO..",
    "...OmmmmmmmddO..",
    "...OddmmmmddkO..",
    "....OOkddddkOO..",
    "...OddOOOOOOddO.",
    "...OOO......OOO.",
]

ANVIL = [
    "................",
    "................",
    "................",
    "..OOOOOOOOOOO...",
    ".OhhhhhhhhhhhOOO",
    "OhllllllllllllhO",
    "OOmmmmmmmmmmmOOO",
    "..OOdmmmmmmdOO..",
    "....OdmmmmdO....",
    "....OdmmlmdO....",
    "....OdmmlmdO....",
    "...OdmmmmmmdO...",
    "..OhllllllllhO..",
    "..OmmmmmmmmmmO..",
    "..OOOOOOOOOOOO..",
    "................",
]

SHELF = [
    ".OO..........OO.",
    ".Ov....c.....vO.",
    ".Ov...cCc.OO.vO.",
    ".Ov...CqC.OgO.vO",
    ".OvOOOOOOOOOOOvO",
    ".OwwwwwwwwwwwwwO",
    ".OuuuuuuuuuuuuuO",
    ".Ov.OO.....OO.vO",
    ".OvOpPO...ObbOvO",
    ".OvOppO..OBbbOvO",
    ".OvOPPO..ObnnOvO",
    ".OvOOOOOOOOOOOvO",
    ".OwwwwwwwwwwwwwO",
    ".OuuuuuuuuuuuuuO",
    ".Ov..........vO.",
    ".OO..........OO.",
]

def icon(rows):
    return [[ICON_PAL[ch] for ch in row.ljust(16, '.')[:16]] for row in rows]

def main(out):
    os.makedirs(out, exist_ok=True)
    for state in FACES:
        name = 'smithy_button.png' if state == 'normal' else 'smithy_button_%s.png' % state
        write_png(os.path.join(out, name), W, H, button(state))
    for name, rows in (('crucible', CRUCIBLE), ('anvil', ANVIL), ('shelf', SHELF)):
        write_png(os.path.join(out, 'smithy_icon_%s.png' % name), 16, 16, icon(rows))

if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else '.')
