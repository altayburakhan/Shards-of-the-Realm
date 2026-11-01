# Kristal tabletini (PixelLab, tam hali) uc parcaya boler ve bos yuva (oyuk) gorselini uretir.
# Parcalar tabletin bir kosesini icerir: 0 sol alt, 1 sag alt, 2 tepe. Kesikler merkezden kenar ortalarina, hafif zikzak.
# Her cikti tuvalin tamami (parcalar ust uste konunca tablet birlesir).
# Kullanim: python3 shard_tablet.py <tablet.png> <cikis_klasoru> <ad>   -> <ad>_base.png, <ad>_piece_0..2.png, <ad>_full.png
import os, sys, math
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def main(src, out, name):
    w, h, px = read_png(src)
    solid = [(x, y) for y in range(h) for x in range(w) if px[y][x][3] > 0]
    xs = [p[0] for p in solid]; ys = [p[1] for p in solid]
    top = (sum(x for x, y in solid if y == min(ys)) / max(1, sum(1 for x, y in solid if y == min(ys))), min(ys))
    left, right = (min(xs), max(ys)), (max(xs), max(ys))
    cx, cy = (top[0] + left[0] + right[0]) / 3, (top[1] + left[1] + right[1]) / 3
    mid = lambda a, b: ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    cuts = [mid(top, left), mid(left, right), mid(right, top)]  # sol, alt, sag kenar ortasi
    ang = lambda p: math.atan2(p[1] - cy, p[0] - cx)
    a_left, a_bottom, a_right = (ang(c) for c in cuts)

    def between(a, lo, hi):
        # lo'dan hi'ye saat yonunde (atan2 ekseninde artan) aralik
        d = (a - lo) % (2 * math.pi); span = (hi - lo) % (2 * math.pi)
        return d < span

    def region(x, y):
        r = math.hypot(x - cx, y - cy)
        jag = 0.05 * (1 if (int(r) // 3) % 2 else -1)  # zikzak kesik
        a = math.atan2(y - cy, x - cx) + jag
        # Goruntude y asagi: aci sol kenar ortasindan tepeye, sag kenara, alta dogru artar.
        if between(a, a_left, a_right):
            return 2      # tepe
        if between(a, a_right, a_bottom):
            return 1      # sag alt kose
        return 0          # sol alt kose

    regions = [[region(x, y) if px[y][x][3] > 0 else -1 for x in range(w)] for y in range(h)]
    def seam(x, y):
        r = regions[y][x]
        return any(0 <= x + dx < w and 0 <= y + dy < h and regions[y + dy][x + dx] not in (-1, r)
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))

    os.makedirs(out, exist_ok=True)
    for i in range(3):
        img = [[(0, 0, 0, 0)] * w for _ in range(h)]
        for y in range(h):
            for x in range(w):
                if regions[y][x] == i:
                    r, g, b, a = px[y][x]
                    if seam(x, y):  # kenar: koyu cizgi, parcalar ayri okunur
                        r, g, b = int(r * 0.55), int(g * 0.55), int(b * 0.6)
                    img[y][x] = (r, g, b, a)
        write_png(os.path.join(out, f'{name}_piece_{i}.png'), w, h, img)
    # Bos yuva: soluk, koyu tas; kesikler daha koyu oyuk.
    base = [[(0, 0, 0, 0)] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if regions[y][x] >= 0:
                r, g, b, a = px[y][x]
                l = int((0.3 * r + 0.59 * g + 0.11 * b) * 0.32) + 14
                if seam(x, y):
                    l = 8
                base[y][x] = (l, l - 2 if l > 2 else 0, l + 6, a)
    write_png(os.path.join(out, f'{name}_base.png'), w, h, base)
    write_png(os.path.join(out, f'{name}_full.png'), w, h, px)
    print('merkez', round(cx, 1), round(cy, 1), 'parca pikselleri', [sum(row.count(i) for row in regions) for i in range(3)])

if __name__ == '__main__':
    main(*sys.argv[1:4])
