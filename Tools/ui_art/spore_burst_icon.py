# Spor Patlamasi yetenek simgesi (32x32): yarilmis, altin-yesil bir spor kesesi; tepesinden spor bulutu ve
# disari sacilan parlak spor taneleri. Koyu kontur, sol ustten isik (oteki yetenek simgeleriyle ayni dil).
# Kullanim: python3 spore_burst_icon.py  -> Assets/_Project/Art/UI/Upgrades/upgrade_spore_burst.png
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Art', 'UI', 'Upgrades',
                   'upgrade_spore_burst.png')
N = 32
INK = (24, 30, 22, 255)
POD = [(58, 92, 38), (92, 136, 52), (138, 178, 70), (190, 214, 104)]     # gölge -> ışık
GILL = (96, 58, 40)
CLOUD = [(168, 150, 60), (214, 196, 92), (248, 236, 164)]
SPORE = [(236, 214, 110), (255, 244, 180)]


def main():
    img = [[(0, 0, 0, 0)] * N for _ in range(N)]

    def put(x, y, c):
        if 0 <= x < N and 0 <= y < N:
            img[y][x] = c if len(c) == 4 else c + (255,)

    # Kese: alt yarida yassi daire, ustu yarilmis (tirtikli agiz).
    cx, cy, rx, ry = 15.5, 21.5, 9.5, 7.5
    for y in range(N):
        for x in range(N):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d > 1:
                continue
            mouth = y < cy - ry + 3 + (1 if (x % 3 == 0) else 0)
            if mouth and abs(x - cx) < 5:
                continue
            light = (-(x - cx) / rx - (y - cy) / ry) * 0.6 + (1 - d) * 0.8
            shade = 0 if light < 0.15 else 1 if light < 0.55 else 2 if light < 0.95 else 3
            put(x, y, POD[shade])
    # Agzin ici: koyu kahve lameller.
    for x in range(11, 21):
        for y in range(14, 17):
            if img[y][x][3] == 0 and ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.05:
                put(x, y, GILL)
    # Benekler.
    for x, y in ((10, 22), (13, 25), (19, 24), (21, 20), (16, 27)):
        put(x, y, POD[3] if x < 15 else POD[2])
    # Spor bulutu: agizdan yukari kabaran uc yuvarlak.
    for bx, by, r in ((15, 10, 4.2), (10.5, 7.5, 3.2), (20, 6.5, 3.4), (15.5, 4, 2.6)):
        for y in range(N):
            for x in range(N):
                d = math.hypot(x - bx, y - by)
                if d <= r and img[y][x][3] == 0 or (d <= r and img[y][x][:3] in [c for c in CLOUD]):
                    k = (bx - x) * 0.25 + (by - y) * 0.35 + (r - d) * 0.4
                    put(x, y, CLOUD[2] if k > 1.4 else CLOUD[1] if k > 0.3 else CLOUD[0])
    # Kontur.
    solid = [[img[y][x][3] > 0 for x in range(N)] for y in range(N)]
    for y in range(N):
        for x in range(N):
            if solid[y][x]:
                continue
            if any(0 <= x + dx < N and 0 <= y + dy < N and solid[y + dy][x + dx]
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                put(x, y, INK)
    # Sacilan sporlar: disarida parlak tanecikler (konturdan sonra, ustte).
    for x, y, big in ((3, 12, 1), (27, 11, 1), (5, 4, 0), (26, 3, 0), (2, 20, 0), (29, 19, 0), (8, 1, 0),
                      (23, 13, 0), (6, 16, 0)):
        put(x, y, SPORE[1])
        if big:
            for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1)):
                if img[y + dy][x + dx][3] == 0:
                    put(x + dx, y + dy, SPORE[0])
    write_png(OUT, N, N, img)


if __name__ == '__main__':
    main()
