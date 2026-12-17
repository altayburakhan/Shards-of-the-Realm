# Kök Kral efektleri (SHA-278): Lanetli Şövalye'nin efekt karelerinden yeşile boyananlar (mühür, zincir ucu, lanet)
# ve elle çizilenler: tepeden düşen dikenli kök mızrağı (20x46, ucu aşağıda) ve sarmaşık zincir halkası (43x13).
# Kullanim: python3 root_king_vfx.py <CursedKnight/Effects klasörü> <RootKing/Effects klasörü>
import colorsys, glob, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

GREEN_HUE = 0.30


def recolor(img, hue=GREEN_HUE):
    w, h, px = img
    out = []
    for row in px:
        r2 = []
        for (r, g, b, a) in row:
            if a == 0:
                r2.append((r, g, b, a))
                continue
            hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            nr, ng, nb = colorsys.hsv_to_rgb(hue, s, v)
            r2.append((round(nr * 255), round(ng * 255), round(nb * 255), a))
        out.append(r2)
    return w, h, out


T = (0, 0, 0, 0)
O = (20, 16, 10, 255)
BARK = (92, 64, 38, 255)
BARKL = (132, 96, 56, 255)
BARKD = (62, 42, 26, 255)
THORN = (214, 204, 160, 255)
MOSS = (88, 140, 60, 255)
GLOW = (150, 240, 120, 255)


def root_spear():
    """Dikenli kök mızrağı: üstte yosunlu kalın gövde, aşağı doğru sivrilir; yanlarda diken, damarında yeşil öz."""
    w, h = 20, 46
    px = [[T] * w for _ in range(h)]
    for y in range(h):
        t = y / (h - 1)
        half = max(0.5, 5.5 * (1 - t) + 0.5)
        cx = 10 + (1 if (y // 7) % 2 else 0) * (1 - t)
        for x in range(w):
            d = abs(x + 0.5 - cx)
            if d <= half:
                c = BARK
                if x + 0.5 < cx - half * 0.4:
                    c = BARKL
                elif x + 0.5 > cx + half * 0.4:
                    c = BARKD
                if abs(x + 0.5 - cx) < 0.8 and y % 5 in (1, 2) and t < 0.8:
                    c = GLOW
                if y < 8 and (x + y) % 3 == 0:
                    c = MOSS
                px[y][x] = c
    # dış çizgi
    out = [row[:] for row in px]
    for y in range(h):
        for x in range(w):
            if px[y][x] == T and any(0 <= y + dy < h and 0 <= x + dx < w and px[y + dy][x + dx] != T
                                     for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                out[y][x] = O
    # yan dikenler
    for y, side in ((10, -1), (16, 1), (22, -1), (28, 1), (34, -1)):
        t = y / (h - 1)
        edge = int(10 + side * (5.5 * (1 - t) + 1.5))
        for k in range(3):
            x = edge + side * k
            if 0 <= x < w:
                out[y - k][x] = THORN if k < 2 else O
    return w, h, out


def vine_link():
    """Sarmaşık zincir halkası: iki iç içe burulmuş sarmaşık, arada yaprak."""
    import math
    w, h = 43, 13
    px = [[T] * w for _ in range(h)]
    for x in range(w):
        for phase, col, cold in ((0.0, (70, 120, 52, 255), (44, 82, 34, 255)), (math.pi, (98, 150, 66, 255), (60, 100, 42, 255))):
            y = 6 + 3.2 * math.sin(x / w * 2 * math.pi * 2 + phase)
            for dy in (-1, 0, 1):
                yy = int(round(y)) + dy
                if 0 <= yy < h:
                    px[yy][x] = col if dy <= 0 else cold
    for lx in (10, 31):
        for (dx, dy) in ((0, -4), (1, -4), (1, -5), (2, -5), (0, -3)):
            if 0 <= 6 + dy < h:
                px[6 + dy][lx + dx] = (120, 186, 80, 255)
    out = [row[:] for row in px]
    for y in range(h):
        for x in range(w):
            if px[y][x] == T and any(0 <= y + dy < h and 0 <= x + dx < w and px[y + dy][x + dx] != T
                                     for dx, dy in ((0, 1), (0, -1))):
                out[y][x] = O
    return w, h, out


if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    for name in ('blade_sigil', 'chain_head', 'hex_skulls'):
        for f in sorted(glob.glob(os.path.join(src, f'{name}_*.png'))):
            if f.endswith('.meta'):
                continue
            write_png(os.path.join(dst, os.path.basename(f)), *recolor(read_png(f)))
    write_png(os.path.join(dst, 'root_spear.png'), *root_spear())
    write_png(os.path.join(dst, 'vine_link.png'), *vine_link())
    print('ok')
