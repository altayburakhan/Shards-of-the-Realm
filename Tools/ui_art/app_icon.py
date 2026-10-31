# Android uygulama simgesi: ana menunun kristal amblemi koyu mor zemin uzerinde, piksel buyutmeyle (yakin komsu).
# icon_full: PC (Windows) simgesi, koyu kare zemin; icon_foreground + icon_background: Android uyarlanir simge katmanlari
# (on katman ortadaki ~%60'lik alanda kalir, telefon kenarlari kirpar).
# Kullanim: python3 app_icon.py <menu_emblem.png> <cikti_klasoru>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

BG = (28, 20, 44, 255)
CLEAR = (0, 0, 0, 0)

def crop(px):
    ys = [y for y, row in enumerate(px) if any(p[3] for p in row)]
    xs = [x for x in range(len(px[0])) if any(row[x][3] for row in px)]
    return [row[xs[0]:xs[-1] + 1] for row in px[ys[0]:ys[-1] + 1]]

def place(emblem, size, fraction, background):
    h, w = len(emblem), len(emblem[0])
    scale = max(1, int(size * fraction / max(w, h)))
    ox, oy = (size - w * scale) // 2, (size - h * scale) // 2
    out = [[background] * size for _ in range(size)]
    for y in range(h * scale):
        for x in range(w * scale):
            p = emblem[y // scale][x // scale]
            if p[3] == 0:
                continue
            a = p[3] / 255
            b = out[oy + y][ox + x]
            out[oy + y][ox + x] = tuple(round(p[i] * a + b[i] * (1 - a)) for i in range(3)) + (max(p[3], b[3]),)
    return out

emblem = crop(read_png(sys.argv[1])[2])
out = sys.argv[2]
write_png(os.path.join(out, 'icon_full.png'), 512, 512, place(emblem, 512, 0.82, BG))
write_png(os.path.join(out, 'icon_foreground.png'), 432, 432, place(emblem, 432, 0.56, CLEAR))
write_png(os.path.join(out, 'icon_background.png'), 432, 432, [[BG] * 432 for _ in range(432)])
