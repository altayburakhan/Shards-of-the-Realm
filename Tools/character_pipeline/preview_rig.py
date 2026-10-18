import sys, os, json, math; sys.path.insert(0, os.path.dirname(__file__)); from png import *
# Unity açmadan soket önizlemesi: gövde karelerine kılıç ve kalkanı EquipmentRig'in kurallarıyla oturtur.
# Kullanım: preview_rig.py <Assets/_Project klasörü> <çıktı.png> <anim> [anim ...]
#   anim: idle, run, attack, block ya da koşarken birleşik kareler için runblock3 / runattack1 (klip karesi x 4 koşu karesi)
# Satırlar animasyonlar, sütunlar 8 yön x 4 kare. Kılıç: tahta; kalkan: tahta.
A = sys.argv[1]; out = sys.argv[2]; anims = sys.argv[3:]
B = f'{A}/Art/Characters/Body'
DIRS = ['south', 'south-west', 'west', 'north-west', 'north', 'north-east', 'east', 'south-east']
VIEWS = ['south', 'south-west', 'west', 'north-west', 'north']
S = {f['sprite']: f for f in json.load(open(f'{A}/Data/Characters/body_sockets.json'))['frames']}
sw, sh, spx = read_png(f'{A}/Art/Characters/Weapons/wooden_sword.png'); GRIP = (4, 25)
shields = [read_png(f'{A}/Art/Characters/Shields/wooden_shield_{v}.png') for v in VIEWS]
F = 84; SC = 2; GAP = 4

def blit(canvas, ox, oy, sample):
    for y in range(F):
        for x in range(F):
            p = sample(x + 0.5, y + 0.5)
            if p and p[3] > 0:
                canvas[oy + y][ox + x] = p

def sword(f):
    ang = math.radians(f['wa'] - 90); c, s = math.cos(-ang), math.sin(-ang)
    px, py = f['wx'] + 0.5, f['wy'] + 0.5
    def at(x, y):
        vx, vy = x - px, -(y - py)
        rx, ry = vx * c - vy * s, vx * s + vy * c
        u, v = int(math.floor(GRIP[0] + 0.5 + rx)), int(math.floor(GRIP[1] + 0.5 - ry))
        return spx[v][u] if 0 <= u < sw and 0 <= v < sh else None
    return at

def shield(f):
    w, h, px = shields[f['view']]
    cx, cy = f['sx'] + 0.5, f['sy'] + 0.5
    def at(x, y):
        u = int(math.floor(x - cx + w / 2)); v = int(math.floor(y - cy + h / 2))
        if f['flip']: u = w - 1 - u
        return px[v][u] if 0 <= u < w and 0 <= v < h else None
    return at

cols = len(DIRS) * 4
W = cols * (F + GAP); H = len(anims) * (F + GAP)
canvas = [[(90, 90, 102, 255)] * W for _ in range(H)]
for r, a in enumerate(anims):
    for d, name in enumerate(DIRS):
        for i in range(4):
            key = f'body_{a[:-1]}_{name}_{a[-1]}_{i}' if a[-1].isdigit() else f'body_{a}_{name}_{i}'; f = S[key]
            _, _, body = read_png(f'{B}/{key}.png')
            ox, oy = (d * 4 + i) * (F + GAP), r * (F + GAP)
            layers = []
            layers.append((f['sf'], shield(f)))
            if f['wv']: layers.append((f['wf'], sword(f)))      # kılıç kalkanın üstünde (rig ile aynı)
            for front, s in layers:
                if not front: blit(canvas, ox, oy, s)
            mx = f.get('mirror', False)
            blit(canvas, ox, oy, lambda x, y: body[int(y)][F - 1 - int(x) if mx else int(x)])
            for front, s in layers:
                if front: blit(canvas, ox, oy, s)
big = [[p for p in row for _ in range(SC)] for row in canvas for _ in range(SC)]
write_png(out, W * SC, H * SC, big)
print(out)
