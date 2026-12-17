# Tapinak Kristali tableti: zindan tabletinin (PixelLab) tam halinden uretilir.
# Mor kristal zumrut-yesime doner, tas cerceve yosunlu-yesilimsi tasa kayar, cercevenin alt kenarina ve koselerine
# yosun yastiklari, sol kenara yaprakli bir sarmasik eklenir; altin runler oldugu gibi kalir.
# Sonra shard_tablet.py ayni sekilde uc parcaya boler.
# Kullanim: python3 temple_tablet.py  (cikti: Assets/_Project/Art/UI/Shards/tablet_temple_*.png)
import colorsys, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png
import shard_tablet

ROOT = os.path.join(os.path.dirname(__file__), '..', '..')
SHARDS = os.path.join(ROOT, 'Assets', '_Project', 'Art', 'UI', 'Shards')
MOSS = [(38, 70, 34), (56, 98, 42), (84, 134, 58), (122, 168, 74)]
LEAF = [(46, 92, 40), (90, 150, 62), (140, 190, 90)]


def hsv(p):
    return colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)


def rgb(h, s, v):
    r, g, b = colorsys.hsv_to_rgb(h, s, v)
    return int(r * 255), int(g * 255), int(b * 255)


def recolor(p):
    r, g, b, a = p
    if a == 0:
        return p
    h, s, v = hsv(p)
    if s > 0.25 and 0.68 < h < 0.95:          # mor kristal -> zumrut
        return rgb((h - 0.70) * 0.5 + 0.40, min(1, s * 0.95), v * 0.92) + (a,)
    if s < 0.3 and v > 0.12:                   # gri-sari tas -> yosunlu tas
        return rgb(0.22, min(1, s + 0.12), v * 0.94) + (a,)
    return p


def is_frame(p):
    h, s, v = hsv(p)
    return p[3] > 0 and s < 0.45 and 0.25 < v < 0.75 and not (0.08 < h < 0.17 and s > 0.35)


def main():
    w, h, px = read_png(os.path.join(SHARDS, 'tablet_dungeon_full.png'))
    out = [[recolor(p) for p in row] for row in px]
    rnd = random.Random(285)
    ys = [y for y in range(h) for x in range(w) if px[y][x][3] > 0]
    top, bottom = min(ys), max(ys)
    # Yosun yastiklari: cercevenin alt yarisinda, alta yaklastikca sik.
    for _ in range(26):
        y = rnd.randint(top + (bottom - top) // 2, bottom)
        row = [x for x in range(w) if is_frame(px[y][x])]
        if not row:
            continue
        x = rnd.choice(row)
        radius = rnd.choice((1, 2, 2, 3))
        for dy in range(-radius, radius + 1):
            for dx in range(-radius - 1, radius + 2):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < w and 0 <= ny < h) or not is_frame(px[ny][nx]):
                    continue
                if dx * dx + dy * dy * 2 > radius * radius + 2:
                    continue
                shade = 2 if dy < 0 else 1 if dy == 0 else 0
                if dy == -radius:
                    shade = 3
                out[ny][nx] = MOSS[shade] + (255,)
    # Sol kenarda sarmasik: cercevenin sol eginden asagi, iki pikselde bir yaprak.
    for y in range(top + (bottom - top) // 3, bottom - 1):
        xs = [x for x in range(w) if px[y][x][3] > 0]
        if not xs:
            continue
        x = xs[0] + 2 + (1 if (y // 4) % 2 else 0)
        out[y][x] = LEAF[0] + (255,)
        if y % 5 == 0:
            for lx, ly, c in ((x + 1, y, 1), (x + 2, y - 1, 2), (x + 1, y - 1, 1)):
                if 0 <= lx < w and px[ly][lx][3] > 0:
                    out[ly][lx] = LEAF[c] + (255,)
    full = os.path.join(SHARDS, 'tablet_temple_full.png')
    write_png(full, w, h, out)
    shard_tablet.main(full, SHARDS, 'tablet_temple')


if __name__ == '__main__':
    main()
