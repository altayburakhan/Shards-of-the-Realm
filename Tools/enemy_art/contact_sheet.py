# Kaynak karelerden kontrol sayfası: satırlar yön, sütunlar bekleme + animasyon kareleri (koyu zemin, 2x).
# Kullanım: python3 contact_sheet.py <kaynak_klasörü> <çıkış.png> <anim> [anim ...]
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import read_png, write_png
src, out, anims = sys.argv[1], sys.argv[2], sys.argv[3:]
dirs = ['south', 'south-west', 'west', 'north-west', 'north']
rows = []
for d in dirs:
    row = [read_png(os.path.join(src, f'rotation_{d}.png'))]
    for a in anims:
        i = 0
        while os.path.exists(p := os.path.join(src, f'{a}_{d}_{i}.png')):
            row.append(read_png(p)); i += 1
    rows.append(row)
cw = max(img[0] for r in rows for img in r); ch = max(img[1] for r in rows for img in r)
cols = max(len(r) for r in rows); bg = (40, 38, 46, 255)
W, H = cols * cw, len(rows) * ch
px = [[bg] * W for _ in range(H)]
for ri, r in enumerate(rows):
    for ci, (w, h, p) in enumerate(r):
        ox, oy = ci * cw + (cw - w) // 2, ri * ch + (ch - h) // 2
        for y in range(h):
            for x in range(w):
                c = p[y][x]
                if c[3] > 0:
                    px[oy + y][ox + x] = c
write_png(out, W, H, px)
print(W, H)
