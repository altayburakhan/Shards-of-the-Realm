import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from png import *
# Takla (yuvarlanma) kareleri, yön başına 4 kare (sk_<yön>_<i>.png, bekleme karesinden üretildiği için zaten 84x84,
# karakterle aynı boy ve hizada):
#   aşağı ve sol: PixelLab pixminimax (bekleme karesinden başlar: çömel/eğil, dal, top ol, in);
#   yukarı: roll_skeleton.py iskeletleriyle animate_with_skeleton_v3.
# Çapraz yönler yan (sol) taklayı kullanır, doğu yönleri solun aynası. Kopuk küçük parçalar (üretim artıkları)
# silinir, yalnızca karakter kalır. Takla karelerinde soket yoktur: kılıç ve kalkan gizlenir. Sonra eyefix.py.
# Kullanım: roll_body.py <Body klasörü> <kareler klasörü: sk_south_0..3.png, sk_north_*, sk_west_*>
B, SRC = sys.argv[1], sys.argv[2]
FRAMES = 4

def keep_largest(px, w, h):
    seen = set(); comps = []
    for y in range(h):
        for x in range(w):
            if not px[y][x][3] or (x, y) in seen:
                continue
            comp = [(x, y)]; seen.add((x, y)); k = 0
            while k < len(comp):
                cx, cy = comp[k]; k += 1
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        n = (cx + dx, cy + dy)
                        if 0 <= n[0] < w and 0 <= n[1] < h and n not in seen and px[n[1]][n[0]][3]:
                            seen.add(n); comp.append(n)
            comps.append(comp)
    biggest = max(map(len, comps)) if comps else 0
    for comp in comps:
        if len(comp) < biggest:
            for cx, cy in comp:
                px[cy][cx] = (0, 0, 0, 0)
    return px

def frames(direction):
    result = []
    for i in range(FRAMES):
        w, h, px = read_png(f'{SRC}/sk_{direction}_{i}.png')
        result.append((w, h, keep_largest([[tuple(p) for p in row] for row in px], w, h)))
    return result

south, north, west = frames('south'), frames('north'), frames('west')
mirror = lambda f: (f[0], f[1], [row[::-1] for row in f[2]])
plan = {'south': south, 'north': north, 'west': west, 'south-west': west, 'north-west': west,
        'east': [mirror(f) for f in west], 'south-east': [mirror(f) for f in west], 'north-east': [mirror(f) for f in west]}
for direction, fs in plan.items():
    for i, (w, h, px) in enumerate(fs):
        write_png(f'{B}/body_roll_{direction}_{i}.png', w, h, px)
print('takla kareleri:', sum(len(fs) for fs in plan.values()))
