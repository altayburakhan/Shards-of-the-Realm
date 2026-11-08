import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from png import *
# Büyücü cübbesi: PixelLab'siz, savaşçının zırhlı karelerinden türetilir. Her gövde karesi için (takla hariç):
#  1) zırhlı tam kare kurulur (gövde + WarriorArmor katmanı),
#  2) kafanın altındaki kıyafet pikselleri (ten, göz ve dış çizgi değil) parlaklığa göre koyu mavi cübbe rampasına
#     boyanır; her sütunun en alttaki 3 pikseli (ayakkabı) kahverengi kalır,
#  3) bacak bölgesinde bacaklar arasındaki dar boşluklar doldurulur (etek),
#  4) eteğin alt kenarı altın şerit olur,
#  5) gövdeden farklı her piksel katmana yazılır (oyunda ten/göz boyamasından sonra gövdeye yapıştırılır).
# Renkler PixelLab'de çizdirilen tasarım karesinden (Desktop/PixelLab Onizleme/Buyucu/cubbe_tasarim.png).
# Kullanım: mage_robe.py <Body klasörü> <WarriorArmor klasörü> <çıktı klasörü>
BODY, ARMOR, OUT = sys.argv[1:4]
OUTLINE = (26, 18, 32)
SKIN = {(251, 224, 200), (242, 185, 148), (217, 139, 108), (168, 90, 74), (201, 115, 79)}
RAMP = [(33, 28, 49), (30, 45, 79), (39, 64, 110), (58, 92, 150), (84, 131, 193)]
GOLD, GOLD_DARK = (245, 170, 55), (216, 127, 39)
HEAD_PART = 0.47    # karakterin üst bu kadarı kafa (dokunulmaz)
LEG_PART = 0.30     # alt bu kadarı bacak bölgesi (etek)
SHOE_ROWS = 3
MAX_GAP = 9

def lum(c): return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]

def robe(c):
    # Az ton: zırhın plaka/ped ayrıntısı kumaş gibi düz görünsün.
    l = lum(c)
    if l < 34: return RAMP[0]
    if l < 70: return RAMP[1]
    if l < 120: return RAMP[2]
    return RAMP[3]

def runs(row):
    out = []; x = 0; n = len(row)
    while x < n:
        if row[x]:
            s = x
            while x < n and row[x]: x += 1
            out.append((s, x - 1))
        else: x += 1
    return out

def convert(w, h, base, armor, front=False):
    global FRONT, ARMS_WIDE
    FRONT, ARMS_WIDE = front, False
    img = [[(armor[y][x] if armor and armor[y][x][3] >= 128 else base[y][x]) for x in range(w)] for y in range(h)]
    solid = [[img[y][x][3] >= 128 for x in range(w)] for y in range(h)]
    ys = [y for y in range(h) if any(solid[y])]
    if not ys: return None
    top, bottom = min(ys), max(ys)
    head_end = top + (bottom - top) * HEAD_PART
    leg_top = bottom - (bottom - top) * LEG_PART
    col_bottom = {}
    for x in range(w):
        for y in range(h - 1, -1, -1):
            if solid[y][x]: col_bottom[x] = y; break
    out = [row[:] for row in img]
    robe_px = set()
    for y in range(h):
        if y < head_end: continue
        for x in range(w):
            if not solid[y][x]: continue
            c = tuple(img[y][x][:3])
            if c in SKIN or c == OUTLINE: continue
            if y >= leg_top and y > col_bottom[x] - SHOE_ROWS: continue
            out[y][x] = robe(c) + (255,); robe_px.add((x, y))
    hem = bottom - SHOE_ROWS
    for y in range(int(leg_top), hem + 1):
        for (a0, a1), (b0, b1) in zip(runs(solid[y]), runs(solid[y])[1:]):
            if b0 - a1 - 1 <= MAX_GAP:
                for x in range(a1 + 1, b0):
                    out[y][x] = RAMP[1] + (255,); robe_px.add((x, y))
    # altın şerit: etek ucu (ayakkabının hemen üstü), kol uçları (elin üstü) ve önden bakan yönlerde ön açıklık
    def gold(x, y):
        out[y][x] = (GOLD if out[y][x][:3] != RAMP[0] else GOLD_DARK) + (255,)
    for x in range(w):
        for y in range(hem, int(leg_top) - 1, -1):
            if (x, y) in robe_px:
                if y >= hem - 3:
                    gold(x, y)
                break
    for (x, y) in list(robe_px):
        if y + 1 < h and tuple(img[y + 1][x][:3]) in SKIN and y + 1 >= head_end + 3:
            gold(x, y)
    if FRONT:
        rows = sorted({y for (_, y) in robe_px if y >= head_end + 2})
        for y in rows:
            xs = [x for (x, yy) in robe_px if yy == y]
            mid = (min(xs) + max(xs)) // 2 if not ARMS_WIDE else None
            if mid is not None and (mid, y) in robe_px:
                gold(mid, y)

    layer = [[(0, 0, 0, 0)] * w for _ in range(h)]; any_px = False
    for y in range(h):
        for x in range(w):
            if out[y][x][3] >= 128 and out[y][x] != base[y][x]:
                layer[y][x] = out[y][x]; any_px = True
    return layer if any_px else None

os.makedirs(OUT, exist_ok=True)
n = 0
for f in sorted(os.listdir(BODY)):
    if not f.endswith('.png') or not f.startswith('body_') or '_roll_' in f: continue
    w, h, base = read_png(os.path.join(BODY, f))
    a = os.path.join(ARMOR, f)
    armor = read_png(a)[2] if os.path.exists(a) else None
    front = ('_south_' in f or '_south-' in f) and '_attack_' not in f and '_bash_' not in f
    layer = convert(w, h, base, armor, front)
    if layer is None: continue
    write_png(os.path.join(OUT, f), w, h, layer); n += 1
print('cübbe katmanı:', n)
