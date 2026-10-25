# Kesintisiz kaya kutlesi dokusu (duvar ustleri, derindeki kaya, kose dolgulari): iri, yastik gibi golgelenmis kaya
# yumrulari, aralarinda derin catlaklar; ustten soldan isik. Kenarlardan kendine baglanir (torus). Oyunda RockFill
# shader'i duvar karolarindaki anahtar renkli pikselleri dunya konumuna gore bu dokudan boyar: karo siniri gorunmez.
# Kullanim: python3 dungeon_rock.py <cikti.png> [seed]
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from png import write_png
from dungeon_floor import SIZE, wrap, smooth_noise, quantize

LUMP = 46                     # ortalama kaya yumrusu araligi (piksel)
CREVICE = 2.2                 # catlak kalinligi
# Zeminden belirgin koyu ve hafif kahverengi: yurunebilir alanla karismasin.
ROCKS = [(36, 32, 32), (39, 35, 34), (33, 30, 31), (37, 34, 36)]
CREVICE_COLOR = (13, 12, 14)


def build(seed):
    rnd = random.Random(seed)
    n = SIZE // LUMP
    cell = SIZE / n
    points = [((gx + 0.1 + 0.8 * rnd.random()) * cell, (gy + 0.1 + 0.8 * rnd.random()) * cell)
              for gy in range(n) for gx in range(n)]
    colors = [rnd.choice(ROCKS) for _ in points]
    big = smooth_noise(rnd, 5)
    buckets = {}
    for i, (px_, py_) in enumerate(points):
        buckets.setdefault((int(px_ // cell) % n, int(py_ // cell) % n), []).append(i)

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
            if edge < CREVICE:
                c = CREVICE_COLOR
            else:
                r, g, b = colors[i1]
                # Yastik: kenara yaklastikca koyulasir; isik ustten soldan (sol ust yari aydinlik).
                k = -min(8.0, 18.0 / (edge + 0.5))
                k += 7 * (-ox - oy) / max(1.0, d1) * min(1.0, edge / 6)
                k += (big(x, y) - 0.5) * 10
                if rnd.random() < 0.05:
                    k -= 7
                c = (r + k, g + k, b + k)
            row.append(tuple(max(0, min(255, int(v))) for v in c) + (255,))
        out.append(row)
    return quantize(out, 5)


if __name__ == '__main__':
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 11
    write_png(sys.argv[1], SIZE, SIZE, build(seed))
