import sys, os, json, shutil, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from png import *
# Zırh katmanı: PixelLab transfer_outfit ile zırh giydirilmiş kaynak karelerden (64x64 kırpıntılar, plan.json'daki
# yerleriyle) gövdenin bütün karelerinin zırh katmanını çıkarır. Önce zırhlı tam kareler kurulur (orijinal kare + yalnızca
# değişen pikseller; kafa, ten ve gözler orijinal kalır), doğu yönleri ve koşarken saldırı/kalkan kareleri gövdeyle aynı
# betiklerle (mirror_east.py, runattack_body.py) türetilir; sonra her kare için zırhlı ile orijinal arasındaki fark
# katman olarak yazılır (takla karelerinde zırh yok). Oyunda katman, ten/göz boyamasından sonra gövdeye yapıştırılır.
# Kullanım: armor_frames.py <plan.json> <transfer çıktıları klasörü> <Body klasörü> <çıktı klasörü> <iş klasörü>
PLAN, TR, BODY, OUT, WORK = sys.argv[1:6]
HERE = os.path.dirname(os.path.abspath(__file__))
VAR = os.path.join(HERE, 'variants')
THRESHOLD = 48       # renk farkı (r+g+b) bundan büyükse piksel zırhtır
MIN_PART = 4         # bundan küçük kopuk zırh parçaları gürültüdür

def dist(a, b): return abs(a[0]-b[0]) + abs(a[1]-b[1]) + abs(a[2]-b[2])

def clean(mask):
    seen = set(); keep = set()
    for p in mask:
        if p in seen: continue
        part = [p]; stack = [p]; seen.add(p)
        while stack:
            x, y = stack.pop()
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    q = (x+dx, y+dy)
                    if q in mask and q not in seen: seen.add(q); part.append(q); stack.append(q)
        if len(part) >= MIN_PART: keep.update(part)
    return keep

body_work = os.path.join(WORK, 'Body'); var_work = os.path.join(WORK, 'variants')
for d in (body_work, var_work, OUT): os.makedirs(d, exist_ok=True)
# 1) zırhlı kaynak kareler
plan = json.load(open(PLAN))
for items in plan.values():
    for it in items:
        name = it['name']; x0, y0 = it['x0'], it['y0']
        w, h, base = read_png(it['src'])
        _, _, t = read_png(os.path.join(TR, name))
        mask = set()
        for y in range(64):
            for x in range(64):
                c = t[y][x]
                if c[3] < 128: continue
                o = base[y0+y][x0+x]
                if o[3] < 128 or dist(c, o) > THRESHOLD: mask.add((x, y))
        img = [row[:] for row in base]
        for x, y in clean(mask):
            img[y0+y][x0+x] = t[y][x][:3] + (255,)
        write_png(os.path.join(var_work if '~m' in name else body_work, name), w, h, img)
# 2) doğu yönleri: bekleme/koşu batının aynası, saldırı/kalkan/vuruş ~m kaynaklarının aynası
EAST = {'west': 'east', 'south-west': 'south-east', 'north-west': 'north-east'}
for anim in ('idle', 'run'):
    for wdir, edir in EAST.items():
        for i in range(4):
            w, h, p = read_png(os.path.join(body_work, f'body_{anim}_{wdir}_{i}.png'))
            write_png(os.path.join(body_work, f'body_{anim}_{edir}_{i}.png'), w, h, [r[::-1] for r in p])
env = dict(os.environ, VARIANTS=var_work)
subprocess.run([sys.executable, '-I', os.path.join(HERE, 'mirror_east.py'), body_work], check=True, env=env)
# 3) koşarken saldırı / kalkan
dirs = 'south,south-west,west,north-west,north,west~m,south-west~m,north-west~m'
for upper in ('attack', 'block'):
    subprocess.run([sys.executable, '-I', os.path.join(HERE, 'runattack_body.py'), body_work, body_work, dirs, upper],
                   check=True, env=env)
# 4) her gövde karesi için fark = zırh katmanı
n = 0
for f in sorted(os.listdir(BODY)):
    if not f.endswith('.png') or not f.startswith('body_') or '_roll_' in f: continue
    armored = os.path.join(body_work, f)
    if not os.path.exists(armored): continue
    w, h, base = read_png(os.path.join(BODY, f)); _, _, a = read_png(armored)
    layer = [[(0, 0, 0, 0)] * w for _ in range(h)]; any_px = False
    for y in range(h):
        for x in range(w):
            if a[y][x][3] >= 128 and (base[y][x][3] < 128 or dist(a[y][x], base[y][x]) > 0):
                layer[y][x] = a[y][x]; any_px = True
    if any_px:
        write_png(os.path.join(OUT, f), w, h, layer); n += 1
print('zırh katmanı:', n)
