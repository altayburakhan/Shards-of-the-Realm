# Kesintisiz zindan zemini: duzensiz tas doseme (Voronoi), kenarlardan kendine baglanir (torus), karo siniri gorunmez.
# SIZE x SIZE piksel cizer; oyunda 32x32'lik parcalara bolunur ve hucreye (x mod n, y mod n) ile dizilir, desen n karoda
# bir tekrarlar. Renkler PixelLab kaldirim tasi karosundan secildi, ustune az toprak ve yosun. Okunurluk icin kayadan
# (dungeon_rock.py) belirgin acik ve hafif sicak gri: zemin ile duvar karanlikta da ayrilsin.
# Kullanim: python3 dungeon_floor.py <cikti.png> [seed]
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import write_png

SIZE = 384
STONE = 26            # ortalama tas araligi (piksel)
MORTAR = 1.6          # derz kalinligi (F2 - F1 esigi)
STONES = [(88, 87, 92), (81, 80, 86), (94, 92, 96), (77, 76, 82), (90, 85, 84), (84, 83, 88)]
MORTAR_COLOR = (36, 34, 38)
DIRT = (56, 50, 47)
MOSS = (60, 74, 54)


def wrap(d):
    return d - SIZE * round(d / SIZE)


def smooth_noise(rnd, cells):
    # Torus uzerinde kesintisiz dusuk frekansli gurultu: rastgele degerler izgarasi + kosinus aradegerleme.
    grid = [[rnd.random() for _ in range(cells)] for _ in range(cells)]
    step = SIZE / cells

    def at(x, y):
        gx, gy = x / step, y / step
        x0, y0 = int(gx) % cells, int(gy) % cells
        x1, y1 = (x0 + 1) % cells, (y0 + 1) % cells
        tx, ty = gx - int(gx), gy - int(gy)
        tx, ty = (1 - math.cos(tx * math.pi)) / 2, (1 - math.cos(ty * math.pi)) / 2
        a = grid[y0][x0] * (1 - tx) + grid[y0][x1] * tx
        b = grid[y1][x0] * (1 - tx) + grid[y1][x1] * tx
        return a * (1 - ty) + b * ty
    return at


def build(seed):
    rnd = random.Random(seed)
    n = SIZE // STONE
    cell = SIZE / n
    points = []
    for gy in range(n):
        for gx in range(n):
            points.append(((gx + 0.15 + 0.7 * rnd.random()) * cell, (gy + 0.15 + 0.7 * rnd.random()) * cell))
    colors = [rnd.choice(STONES) for _ in points]
    tint = [rnd.uniform(-5, 5) for _ in points]
    big = smooth_noise(rnd, 6)      # genis aydinlik/karanlik lekeler
    moss = smooth_noise(rnd, 8)
    dirt = smooth_noise(rnd, 10)
    # Hizli arama: her piksel icin yalnizca yakin hucrelerdeki noktalar.
    buckets = {}
    for i, (px_, py_) in enumerate(points):
        buckets.setdefault((int(px_ // cell) % n, int(py_ // cell) % n), []).append(i)

    # Bazi taslarda ince zikzak catlak.
    cracks = set()
    for i, (sx, sy) in enumerate(points):
        if rnd.random() < 0.25:
            x, y = sx, sy
            dx, dy = rnd.choice([(1, 0), (-1, 0), (0, 1), (0, -1)])
            for _ in range(rnd.randint(4, 9)):
                cracks.add((int(x) % SIZE, int(y) % SIZE))
                x += dx
                y += dy
                if rnd.random() < 0.4:
                    x += rnd.choice((-1, 1)) * abs(dy)
                    y += rnd.choice((-1, 1)) * abs(dx)

    out = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            cx, cy = int(x // cell), int(y // cell)
            best = [(1e9, -1, 0, 0), (1e9, -1, 0, 0)]
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    for i in buckets.get(((cx + dx) % n, (cy + dy) % n), ()):
                        ddx, ddy = wrap(x - points[i][0]), wrap(y - points[i][1])
                        d = math.hypot(ddx, ddy)
                        if d < best[0][0]:
                            best = [(d, i, ddx, ddy), best[0]]
                        elif d < best[1][0]:
                            best[1] = (d, i, ddx, ddy)
            (d1, i1, ox, oy), (d2, _, _, _) = best
            edge = d2 - d1
            b = big(x, y)
            if edge < MORTAR:
                c = DIRT if dirt(x, y) > 0.55 else MORTAR_COLOR
                if moss(x, y) > 0.76:
                    c = MOSS
            else:
                r, g, bl = colors[i1]
                k = tint[i1]
                # Tasin sol ustu aydinlik, sag alti golgeli (ust soldan isik).
                if edge < MORTAR + 2.2:
                    lean = (-ox - oy) / max(1.0, d1)
                    k += 14 * lean
                k += (b - 0.5) * 22
                if rnd.random() < 0.06:
                    k -= 9
                elif rnd.random() < 0.02:
                    k += 8
                c = (r + k, g + k, bl + k)
                if (x, y) in cracks:
                    c = MORTAR_COLOR
                if moss(x, y) > 0.8 and edge < MORTAR + 2:
                    c = MOSS
            row.append(tuple(max(0, min(255, int(v))) for v in c) + (255,))
        out.append(row)
    return quantize(out)


def quantize(px, levels=6):
    # Piksel sanati gorunumu: parlakligi birkac kademeye indirger (renk tonu korunur).
    q = []
    for row in px:
        qr = []
        for r, g, b, a in row:
            l = (r + g + b) / 3
            step = 255 / (levels * 8)
            ql = round(l / step) * step
            k = ql - l
            qr.append((int(max(0, min(255, r + k))), int(max(0, min(255, g + k))), int(max(0, min(255, b + k))), a))
        q.append(qr)
    return q


if __name__ == '__main__':
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 7
    write_png(sys.argv[1], SIZE, SIZE, build(seed))
