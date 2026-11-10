# "Kirik Hilal" HUD cizimleri (1 piksel = 1 panel birimi). Bicimler isaretli uzaklik alanlariyla (SDF) tanimlanir,
# kabartma isigi sol ustten hesaplanir ve sinirli renk rampalarina indirilir: elle golgelenmis metal gibi durur.
# Kullanim: python3 hud_shard_art.py <Art/UI/Hud klasoru> (menu cizimleri yanindaki Menu/Resources/MenuArt'a yazilir)
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

def hx(s): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), 255)
T = (0, 0, 0, 0)
OUT = hx('#0a0712')
# Soguk gumus: golgeler civide, isiklar lavantaya kayar.
METAL = [hx(c) for c in ('#191428', '#2a2340', '#3f3759', '#5a5178', '#7d7499', '#a59dbe', '#cfcae0', '#f2effa')]
STONE = [hx(c) for c in ('#120d20', '#181229', '#1f1834', '#272040')]
CRYSTAL = [hx(c) for c in ('#23164a', '#38246e', '#5436a0', '#7a55d0', '#a789ec', '#d9ccfa')]
GOLD = [hx(c) for c in ('#5a3d1e', '#94682c', '#d0a044', '#f6dc8c')]
RECESS = [hx(c) for c in ('#07050d', '#0c0917', '#120e21')]
GLOW = [hx(c) for c in ('#6f52c8', '#a68af0', '#dcd0ff')]
BLOOD = [hx(c) for c in ('#3c0a22', '#6a1030', '#a01a3c', '#d03048', '#f0606a', '#ffb0a8')]

# Panelin olculeri ve yuvalarin yerleri (SkillBar.cs ile ayni; y yukari, x ortadan).
# Genislik 520: iki yanda HUD'a yaslanan sinif susune yer (SHA-17; govde 436). Her sey ortadan ve alttan olculur.
W, H = 520, 112
ORB_Y, ORB_R = 58, 39
LARGE, SMALL = 52, 44
SOCKETS = [(-78, 34, LARGE), (-126, 60, SMALL), (-172, 34, SMALL), (78, 34, LARGE), (126, 60, SMALL), (172, 34, SMALL)]

def canvas(w, h, c=T): return [[c] * w for _ in range(h)]
def clamp(v, a=0.0, b=1.0): return a if v < a else b if v > b else v
def ramp(r, t): return r[int(clamp(t) * (len(r) - 1) + 0.5)]
def put(px, x, y, c):
    if 0 <= y < len(px) and 0 <= x < len(px[0]): px[y][x] = c

# ---- Uzaklik alanlari (eksi = icerisi) ----
def circle(x, y, cx, cy, r): return math.hypot(x - cx, y - cy) - r
def smin(a, b, k):
    h = clamp(0.5 + 0.5 * (b - a) / k)
    return b + (a - b) * h - k * h * (1 - h)
def segment(x, y, ax, ay, bx, by, ra, rb):
    # Uclari farkli kalinlikta kapsul.
    dx, dy = bx - ax, by - ay
    t = clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))
    return math.hypot(x - ax - dx * t, y - ay - dy * t) - (ra + (rb - ra) * t)
def polygon(x, y, pts):
    d = float('inf'); s = 1
    n = len(pts)
    for i in range(n):
        ax, ay = pts[i]; bx, by = pts[i - 1]
        ex, ey = bx - ax, by - ay
        wx, wy = x - ax, y - ay
        t = clamp((wx * ex + wy * ey) / (ex * ex + ey * ey))
        d = min(d, math.hypot(wx - ex * t, wy - ey * t))
        if (ay <= y < by) or (by <= y < ay):
            if ax + (y - ay) / (by - ay) * (bx - ax) > x: s = -s
    return s * d

def wing_field(x, y):
    # Govde simetrik: tek kanat hesaplanir, x aynalanir.
    x = abs(x)
    d = circle(x, y, 0, ORB_Y, ORB_R + 14)
    tri = polygon(x, y, [(78, 34), (126, 60), (172, 34)]) - 13
    d = smin(d, tri, 12)
    for cx, cy, size in SOCKETS[:3]:
        d = smin(d, circle(x, y, -cx, cy, size / 2 + 5), 9)
    # Uclarda yukari kivrilan hilal boynuzu.
    d = smin(d, segment(x, y, 176, 40, 200, 52, 15, 7), 8)
    d = smin(d, segment(x, y, 200, 52, 216, 76, 7, 0.4), 4)
    return d

def field_grad(f, x, y):
    gx = f(x + 0.7, y) - f(x - 0.7, y)
    gy = f(x, y + 0.7) - f(x, y - 0.7)
    n = math.hypot(gx, gy) or 1.0
    return gx / n, gy / n

LIGHT = (-0.62, 0.78)

def bevel_light(gx, gy, t, width):
    # t: kenardan iceri uzaklik. Kenarda egim en fazla, bandin icinde sifira iner.
    slope = math.cos(clamp(t / width) * math.pi / 2)
    return 0.46 + 0.62 * slope * (gx * LIGHT[0] + gy * LIGHT[1])

def stone_at(x, y):
    # Ince faset dokusu: capraz kirik cizgiler, cok hafif.
    a = (x + y) % 22; b = (x - y) % 22
    if a == 0 or b == 0: return STONE[0]
    if a == 1 and (x // 5) % 2 == 0: return STONE[3]
    return STONE[2] if (x * 7 + y * 3) % 29 else STONE[1]

def to_px(px, x, y, h, c): put(px, int(x + W / 2), h - 1 - int(y), c)

def shard(px, cx, cy, angle, length, width, h=H, ox=None):
    # Tabani govdeye gomulu kristal: uc uzunlamasina yuzlu, ucu egik kesik, disi koyu cizgi.
    ox = W / 2 if ox is None else ox
    ca, sa = math.cos(angle), math.sin(angle)
    span = int(length + width) + 2
    for py in range(int(cy - span), int(cy + span) + 1):
        for pxx in range(int(cx - span), int(cx + span) + 1):
            dx, dy = pxx + 0.5 - cx, py + 0.5 - cy
            u = dx * ca + dy * sa
            v = -dx * sa + dy * ca
            if u < -6 or u > length + 1: continue
            # Govde neredeyse paralel, son ucte bir sivrilir.
            k = 0.72 * length
            half = width * (0.8 + 0.2 * clamp(u / k)) if u < k else width * (length - u) / (length - k)
            if abs(v) > half + 1.0 or u > length: 
                if abs(v) <= half + 1.0 or (u <= length + 1 and abs(v) < 1): put(px, int(pxx + ox), h - 1 - py, OUT)
                continue
            X, Y = int(pxx + ox), h - 1 - py
            if abs(v) > half: put(px, X, Y, OUT); continue
            # Yuz: isiga bakan kenar aydinlik, orta yuz orta, oburu koyu.
            face = (-sa * LIGHT[0] + ca * LIGHT[1]) * (1 if v > 0 else -1)
            t = 0.34 if abs(v) < half * 0.38 else 0.34 + 0.3 * (1 if face > 0 else -1)
            if u > k: t += 0.22 * (1 if face > 0 else 0.4)
            t += 0.16 * (u / length - 0.5)
            if abs(abs(v) - half * 0.38) < 0.5 and face > 0: t += 0.28
            put(px, X, Y, ramp(CRYSTAL, t))

# Kanat kristalleri (x, y, derece, boy, yari genislik), sag kanat; sol aynalanir. Taban govdenin icinde.
SHARDS = ((54, 74, 44, 24, 5), (40, 88, 58, 20, 4), (100, 58, 122, 30, 6), (112, 66, 104, 40, 7), (138, 66, 78, 30, 6),
          (152, 56, 58, 34, 6), (186, 44, 72, 22, 4))

def shards(px):
    for sx in (-1, 1):
        for cx, cy, deg, ln, wd in sorted(SHARDS, key=lambda s: -s[3]):
            a = math.radians(deg)
            shard(px, sx * cx, cy, a if sx > 0 else math.pi - a, ln, wd)

# ---- Sinif susu: kanatlarin arkasinda sinifi gosteren parcalar (savasci: kilic ve kalkan) ----
LEATHER = [hx(c) for c in ('#24140c', '#3e2414', '#5e3820', '#80542e')]
STEEL = METAL[2:]

def stamp(px, layer, h=H, ox=None):
    # Katmani dis cizgisiyle panele basar (koordinatlar panel birimi, y yukari).
    ox = W / 2 if ox is None else ox
    cells = {(int(x + ox), h - 1 - int(y)): c for (x, y), c in layer.items()}
    for (X, Y) in list(cells):
        for dX, dY in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (X + dX, Y + dY) not in cells: put(px, X + dX, Y + dY, OUT)
    for (X, Y), c in cells.items(): put(px, X, Y, c)

def sword(bx, by, deg, blade=34, guard=7):
    # HUD dilinde kilic: gumus celik bicak (ortasi oluklu, isiga bakan agzi parlak), bicaga dogru kivrilan gumus balcak,
    # balcagin ortasinda ve topuzda mor kristal, koyu mor sarili sap.
    a = math.radians(deg); ca, sa = math.cos(a), math.sin(a)
    end = 12 + blade
    bend = 0.09  # balcak kanatlarinin bicaga dogru kivrimi
    layer = {}
    span = int(end + guard) + 3
    for py in range(int(by - span), int(by + span) + 1):
        for pxx in range(int(bx - span), int(bx + span) + 1):
            dx, dy = pxx + 0.5 - bx, py + 0.5 - by
            u = dx * ca + dy * sa; v = -dx * sa + dy * ca
            lit = 1 if v * (-sa * LIGHT[0] + ca * LIGHT[1]) > 0 else -1
            c = None
            g0 = 9.2 + bend * v * v
            if abs(v) <= guard and g0 <= u < g0 + 2.4:
                if abs(u - 10.4) + abs(v) < 1.7:
                    c = CRYSTAL[4] if lit > 0 and u < 10.4 else CRYSTAL[2]
                elif abs(v) > guard - 1.2:
                    c = METAL[6] if lit > 0 else METAL[4]
                else:
                    c = ramp(METAL, 0.62 + 0.3 * lit if u < g0 + 1.2 else 0.38)
            elif 12 <= u <= end:
                k = 0.8 * blade
                half = 3.1 if u - 12 < k else 3.1 * (end - u) / (blade - k)
                if abs(v) <= half:
                    if abs(v) < 0.7 and u - 12 < k - 2:
                        c = METAL[3] if (int(u) % 7) else METAL[5]
                    elif abs(v) > half - 1:
                        c = METAL[7] if lit > 0 else METAL[3]
                    else:
                        c = ramp(METAL, 0.62 + 0.22 * lit + 0.1 * (u - 12) / blade)
            elif 3.2 <= u < g0 and abs(v) <= 1.3:
                c = METAL[2] if (int(u * 1.5) % 2) else STONE[3]
            elif abs(u - 1.8) + abs(v) <= 2.4:
                c = CRYSTAL[4] if lit > 0 and u < 1.8 else CRYSTAL[1] if u > 2.6 else CRYSTAL[3]
            if c: layer[(pxx, py)] = c
    return layer

def heater_pts(w, h):
    # Kalkan cizgisi: hafif kavisli ust, dik yanlar, sivri alt (merkez 0,0).
    pts = []
    for i in range(9):
        x = -w / 2 + w * i / 8
        pts.append((x, h / 2 - 1.6 * (abs(x) / (w / 2)) ** 2))
    for i in range(1, 12):
        t = i / 12
        pts.append((w / 2 * (1 - t ** 1.8), h / 2 - 0.35 * h - 0.65 * h * t ** 1.15))
    pts.append((0, -h / 2))
    right = pts[9:-1]
    pts += [(-x, y) for x, y in reversed(right)]
    return pts

def shield(cx, cy, deg, w=30, h=36):
    # HUD dilinde kalkan: kanatlarla ayni kabartma gumus kenar, icinde ince mor kristal cizgi, alani govdenin tas
    # dokusu; ortasinda parcanin kendisi (ucgen mor kristal, gumus yuvada).
    a = math.radians(deg); ca, sa = math.cos(a), math.sin(a)
    pts = heater_pts(w, h)
    f = lambda u, v: polygon(u, v, pts)
    gem_c = (0, h * 0.1)
    gem_r = w * 0.23
    gem = [(gem_c[0], gem_c[1] + gem_r), (gem_c[0] - gem_r * 0.92, gem_c[1] - gem_r * 0.62),
           (gem_c[0] + gem_r * 0.92, gem_c[1] - gem_r * 0.62)]
    layer = {}
    span = int(max(w, h)) + 2
    for py in range(int(cy - span), int(cy + span) + 1):
        for pxx in range(int(cx - span), int(cx + span) + 1):
            dx, dy = pxx + 0.5 - cx, py + 0.5 - cy
            u, v = dx * ca + dy * sa, -dx * sa + dy * ca
            d = f(u, v)
            if d > 0: continue
            t = -d
            gx = f(u + 0.7, v) - f(u - 0.7, v); gy = f(u, v + 0.7) - f(u, v - 0.7)
            n = math.hypot(gx, gy) or 1
            gx, gy = (gx * ca - gy * sa) / n, (gx * sa + gy * ca) / n
            facing = gx * LIGHT[0] + gy * LIGHT[1]
            if t < 3.5:
                c = ramp(METAL, bevel_light(gx, gy, t, 3.5))
            elif t < 4.5:
                c = OUT
            elif t < 5.5:
                c = CRYSTAL[3] if facing > 0 else CRYSTAL[0]
            else:
                c = stone_at(int(pxx), int(-py))
                # Tas alan hafif cukur: isiktan uzak kenarda golge.
                if t < 7.5 and facing < 0: c = STONE[0]
            g = polygon(u, v, gem)
            if g < 3.4:
                if g > 2.4: c = OUT
                elif g > 0.6:
                    ggx = polygon(u + 0.7, v, gem) - polygon(u - 0.7, v, gem)
                    ggy = polygon(u, v + 0.7, gem) - polygon(u, v - 0.7, gem)
                    m = math.hypot(ggx, ggy) or 1
                    c = ramp(METAL, 0.55 + 0.42 * (ggx * LIGHT[0] + ggy * LIGHT[1]) / m)
                elif g > -0.4: c = OUT
                else:
                    ex, ey = u - gem_c[0], v - gem_c[1]
                    face = 0.85 if ex < 0 and ey > -gem_r * 0.2 else 0.55 if ey > -gem_r * 0.2 else 0.3
                    if abs(ex) + abs(ey) < 1.6: face = 1.0
                    c = ramp(CRYSTAL, face)
            layer[(pxx, py)] = c
    return layer

SOURCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'source')

def paste(px, path, left, bottom, flip=False, h=H, ox=None):
    # PixelLab cizimini panele basar: sol kenari 'left' (ortadan), alt kenari 'bottom' (alttan). Govdeden once
    # cagrilinca govdenin arkasinda kalir (yaslanmis gorunur).
    from png import read_png
    ox = W / 2 if ox is None else ox
    w, ih, img = read_png(os.path.join(SOURCE, path))
    for row in range(ih):
        for col in range(w):
            c = img[row][w - 1 - col if flip else col]
            if c[3] < 128: continue
            put(px, int(left + col + ox), h - 1 - int(bottom + ih - 1 - row), (c[0], c[1], c[2], 255))

def warrior_arms(px):
    # HUD'a yaslanmis savasci takimi (PixelLab, HUD paletiyle): solda (kilic hatti) kabzasi kanadin ucuna dayali, ucu
    # yerde kilic; sagda (kalkan hatti) kanadin kenarina dayali kalkan.
    paste(px, 'warrior_sword.png', -254, 0)
    paste(px, 'warrior_shield.png', 195, 0)

def mage_arms(px):
    # HUD'a yaslanmis buyucu takimi (PixelLab, HUD paletiyle; SHA-40): solda (kilic hatti yerine) kanadin ucuna dayali
    # kristal asa, sagda (kalkan hatti yerine) kanadin kenarina dayali buyu kitabi.
    paste(px, 'mage_staff.png', -254, 0)
    paste(px, 'mage_tome.png', 195, 0)

HUD_CLASS = 'warrior'
# Govdenin arkasindaki sus ve onundeki sus (sinifa gore).
HUD_DECOR = {'warrior': lambda px: None, 'mage': lambda px: None, 'crystal': shards}
HUD_FRONT = {'warrior': warrior_arms, 'mage': mage_arms}

def class_wings(hud_class):
    # Sinifin govdesi. Not: buyucu artik kendi HUD'unu kullanir (MageHud, mage_hud_art.py); 'mage' kanadi kullanilmiyor.
    global HUD_CLASS
    previous, HUD_CLASS = HUD_CLASS, hud_class
    try:
        return wings()
    finally:
        HUD_CLASS = previous

def wings():
    px = canvas(W, H)
    # Govdenin arkasinda sinif susu (savasci: kilic ve kalkan).
    HUD_DECOR[HUD_CLASS](px)
    for row in range(H):
        y = H - 1 - row + 0.5
        for col in range(W):
            x = col - W / 2 + 0.5
            d = wing_field(x, y)
            if d > 1.2: continue
            if d > 0: px[row][col] = OUT; continue
            t = -d
            gx, gy = field_grad(wing_field, x, y)
            if t < 5:
                px[row][col] = ramp(METAL, bevel_light(gx, gy, t, 5))
            elif t < 6:
                px[row][col] = OUT
            elif t < 7:
                px[row][col] = CRYSTAL[3] if gx * LIGHT[0] + gy * LIGHT[1] > 0 else CRYSTAL[0]
            else:
                px[row][col] = stone_at(col, row)
    # Yuva oturaklari: yuvanin altinda koyu golge halkasi (govde yuvaya sarilmis gorunsun).
    for cx, cy, size in SOCKETS:
        for row in range(H):
            y = H - 1 - row + 0.5
            for col in range(W):
                x = col - W / 2 + 0.5
                d = circle(x, y, cx, cy, size / 2 + 1.5)
                if -2 < d < 1 and px[row][col][3] and px[row][col] != OUT and d > -1:
                    px[row][col] = OUT
    for (name, gx) in WING_GLYPHS:
        glyph(px, name, int(gx + W / 2 - GLYPH / 2), GLYPH_ROW, GLYPH, METAL[2])
    # Govdenin onunde duran sus (yaslanmis kilic ve kalkan).
    HUD_FRONT.get(HUD_CLASS, lambda _: None)(px)
    return W, H, px

def socket(size, rim=5, gold=False):
    # Yuvarlak yetenek yuvasi: kabartma gumus halka, ust solda isik, icerisi gomuk oyuk, tepede kucuk kristal tas.
    r = size / 2
    c = (size - 1) / 2
    px = canvas(size, size)
    for row in range(size):
        for col in range(size):
            dx, dy = col - c, c - row
            d = math.hypot(dx, dy) - r + 0.5
            if d > 0: continue
            n = math.hypot(dx, dy) or 1
            gx, gy = dx / n, dy / n
            t = -d
            if t < 1: px[row][col] = OUT
            elif t < rim:
                # Halka: disa ve ice egimli, ortasi tepe.
                m = (t - 1) / (rim - 1)
                side = 1 if m < 0.5 else -1
                l = 0.5 + 0.55 * side * (1 - abs(m - 0.5) * 2 * 0.2) * (gx * LIGHT[0] + gy * LIGHT[1])
                px[row][col] = ramp(METAL[1:], l)
                # Halka boyunca 12 centik.
                ang = (math.atan2(dy, dx) / (2 * math.pi) * 12) % 1
                if 0.3 < m < 0.7 and ang < 0.14:
                    px[row][col] = (GOLD[2] if gx * LIGHT[0] + gy * LIGHT[1] > 0 else GOLD[1]) if gold else METAL[1]
            elif t < rim + 1:
                px[row][col] = OUT
            else:
                # Oyuk: alttan hafif mor isik sizar, ust kenar golgeli.
                k = (dy / r + 1) / 2
                px[row][col] = RECESS[2] if k < 0.35 else RECESS[1] if k < 0.8 else RECESS[0]
                # Alt kenarda ince mor yansima.
                if t < rim + 2.2 and k < 0.3: px[row][col] = CRYSTAL[0]
    return size, size, px

def disc_mask(size, rim=6):
    r = size / 2 - rim
    c = (size - 1) / 2
    px = canvas(size, size)
    for row in range(size):
        for col in range(size):
            if math.hypot(col - c, row - c) <= r: px[row][col] = (255, 255, 255, 255)
    return size, size, px

ORB_D = 78  # kure cercevesinin capi
ORB_IN = 62  # ic cam capi

def orb_back():
    n = ORB_IN; c = (n - 1) / 2
    px = canvas(n, n)
    for row in range(n):
        for col in range(n):
            dx, dy = col - c, c - row
            if math.hypot(dx, dy) > n / 2: continue
            k = math.hypot(dx + 8, dy - 8) / n
            px[row][col] = RECESS[2] if k < 0.4 else RECESS[1] if k < 0.7 else RECESS[0]
    return n, n, px

def orb_fill():
    # Kan kirmizisi sivi: ortasi aydinlik, kenarlari koyu; kirik faset bicimli parlak yuzeyler.
    n = ORB_IN; c = (n - 1) / 2
    px = canvas(n, n)
    for row in range(n):
        for col in range(n):
            dx, dy = col - c, c - row
            q = math.hypot(dx, dy) / (n / 2)
            if q > 1: continue
            l = 0.72 - 0.55 * q * q + 0.25 * (dx * LIGHT[0] + dy * LIGHT[1]) / (n / 2)
            # Faset: uc dogru merkezden yayilir, yuzeyler biraz farkli parlar.
            a = (math.atan2(dy, dx) + 0.4) % (2 * math.pi)
            l += (0.06, -0.05, 0.1, -0.08, 0.03, -0.03)[int(a / (2 * math.pi) * 6)]
            px[row][col] = ramp(BLOOD, l)
    return n, n, px

def orb_glass():
    # Yari saydam cam parlamasi: sol ustte hilal isik, sag altta ince yansima.
    n = ORB_IN; c = (n - 1) / 2
    px = canvas(n, n)
    for row in range(n):
        for col in range(n):
            dx, dy = col - c, c - row
            q = math.hypot(dx, dy)
            if q > n / 2: continue
            hi = math.hypot(dx + 7, dy - 8)
            if 19 < hi < 22.5 and dx < 6 and dy > -4 and q > 14:
                px[row][col] = (255, 255, 255, 120)
            elif q > n / 2 - 3 and dx > 2 and dy < -2:
                px[row][col] = (255, 190, 200, 50)
            elif q > n / 2 - 2:
                px[row][col] = (6, 3, 12, 150)
    for x, y in ((-14, 17), (-13, 17), (-14, 16), (-15, 16)):
        px[int(c - y)][int(c + x)] = (255, 255, 255, 230)
    return n, n, px

FRAME_W, FRAME_H = 92, 100
FRAME_CY = 42  # cerceve gorseli icinde kurenin merkezi (alttan)

def triangle_gem(px, cx, cy, r, h):
    # Parcanin kendisi: ucu yukari ucgen mor kristal, gumus yuvada.
    pts = [(cx, cy + r), (cx - r * 0.92, cy - r * 0.62), (cx + r * 0.92, cy - r * 0.62)]
    for row in range(h):
        for col in range(len(px[0])):
            x, y = col + 0.5, h - row - 0.5
            d = polygon(x, y, pts)
            if d > 3.4: continue
            if d > 2.4: px[row][col] = OUT
            elif d > 0.6:
                gx = (polygon(x + 0.7, y, pts) - polygon(x - 0.7, y, pts))
                gy = (polygon(x, y + 0.7, pts) - polygon(x, y - 0.7, pts))
                n = math.hypot(gx, gy) or 1
                px[row][col] = ramp(METAL, 0.55 + 0.42 * (gx * LIGHT[0] + gy * LIGHT[1]) / n)
            elif d > -0.4: px[row][col] = OUT
            else:
                # Uc yuz: sol aydinlik, sag orta, alt koyu; merkezde parlak nokta.
                dx, dy = x - cx, y - cy
                face = 0.85 if dx < 0 and dy > -r * 0.2 else 0.55 if dy > -r * 0.2 else 0.3
                if abs(dx) + abs(dy) < 1.6: face = 1.0
                px[row][col] = ramp(CRYSTAL, face)

def orb_frame():
    w, h = FRAME_W, FRAME_H
    cx, cy = w / 2, FRAME_CY
    px = canvas(w, h)
    R = ORB_D / 2
    rin = ORB_IN / 2
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5, h - row - 0.5
            q = math.hypot(x - cx, y - cy)
            if q > R + 1 or q < rin - 0.5: continue
            if q > R or q < rin + 0.5: px[row][col] = OUT; continue
            gx, gy = (x - cx) / q, (y - cy) / q
            m = (q - rin) / (R - rin)
            side = 1 if m > 0.5 else -1
            l = 0.5 + 0.6 * side * (gx * LIGHT[0] + gy * LIGHT[1])
            px[row][col] = ramp(METAL[1:], l)
            if 0.42 < m < 0.58:
                px[row][col] = METAL[1]
            ang = (math.atan2(y - cy, x - cx) / (2 * math.pi) * 24) % 1
            if 0.4 < m < 0.6 and ang < 0.22:
                px[row][col] = GOLD[2] if gx * LIGHT[0] + gy * LIGHT[1] > 0 else GOLD[1]
    triangle_gem(px, cx, cy + R + 8, 10, h)
    return w, h, px

GRIT_W, GRIT_H = 112, 100

def grit_field(x, y, grow=0.0):
    # Kurenin iki yanini saran hilal: uclari 65 derecede sivrilir, ekvatorda 10 piksel kalin.
    ax = abs(x)
    inner = ORB_D / 2 + 3
    return max(circle(ax, y, 13.8, 0, 38.2), -circle(ax, y, 0, 0, inner)) - grow

def grit_frame():
    w, h = GRIT_W, GRIT_H
    cx, cy = w / 2, 42
    px = canvas(w, h)
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5 - cx, h - row - 0.5 - cy
            d = grit_field(x, y, 2.0)
            if d > 1: continue
            if d > 0: px[row][col] = OUT
            elif d > -2:
                gx, gy = field_grad(lambda a, b: grit_field(a, b, 2.0), x, y)
                px[row][col] = ramp(METAL, 0.5 + 0.5 * (gx * LIGHT[0] + gy * LIGHT[1]))
            else: px[row][col] = RECESS[1]
    return w, h, px

def grit_mask():
    w, h = GRIT_W, GRIT_H
    cx, cy = w / 2, 42
    px = canvas(w, h)
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5 - cx, h - row - 0.5 - cy
            if grit_field(x, y) <= 0:
                # Beyaz maske PlayerHud'un rengiyle boyanir; gri tonlar yuz gibi durur (ic kenar ve kirik cizgileri parlak).
                t = -grit_field(x, y)
                seg = int((y + 60 + abs(x) * 0.5) // 11) % 3
                v = (255, 205, 165)[seg]
                if t < 1.4: v = 255
                px[row][col] = (v, v, v, 255)
    return w, h, px

# Gerilim hazir isiklari (beyaz, yumusak; PlayerHud boyar ve nabiz gibi yakar). Kure merkezi alttan GRIT_GLOW_W/2-8'de
# degil: hilal cizimiyle ayni ortada durmasi icin merkez alttan 50'de, gorselin ortasi 58'de (OrbArtRise 8).
GRIT_GLOW_W, GRIT_GLOW_H = 128, 116
GLOW_REACH = 7.0

def grit_glow():
    w, h = GRIT_GLOW_W, GRIT_GLOW_H
    cx, cy = w / 2, 50
    px = canvas(w, h)
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5 - cx, h - row - 0.5 - cy
            d = grit_field(x, y, 2.0)
            if 0 < d < GLOW_REACH:
                a = int(230 * (1 - d / GLOW_REACH) ** 1.6)
                if a > 0: px[row][col] = (255, 255, 255, a)
    return w, h, px

def socket_glow(size, reach=8.0):
    # Yuvanin disinda halka parlamasi (kalkan yuvasi: Kalkan Darbesi hazir).
    n = int(size + 2 * reach)
    px = canvas(n, n)
    c = n / 2
    r = size / 2
    for row in range(n):
        for col in range(n):
            d = math.hypot(col + 0.5 - c, row + 0.5 - c) - r
            if -2 < d < reach:
                a = int(240 * (1 - max(d, 0) / reach) ** 1.5)
                if a > 0: px[row][col] = (255, 255, 255, a)
    return n, n, px

def plate(w=84, h=15):
    # Can yazisinin levhasi: iki ucu sivri, gumus kenar.
    px = canvas(w, h)
    my = h / 2
    def f(x, y):
        return polygon(x, y, [(0.5, my), (9, h - 0.5), (w - 9, h - 0.5), (w - 0.5, my), (w - 9, 0.5), (9, 0.5)])
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5, h - row - 0.5
            d = f(x, y)
            if d > 0: continue
            t = -d
            if t < 1: px[row][col] = OUT
            elif t < 2.6:
                gx, gy = field_grad(f, x, y)
                px[row][col] = ramp(METAL, 0.52 + 0.46 * (gx * LIGHT[0] + gy * LIGHT[1]))
            elif t < 3.4: px[row][col] = OUT
            else: px[row][col] = RECESS[2]
    return w, h, px

# ---- Parca glifleri: ucgenden turetilmis kirik cizgiler (birim kare icinde parcalar) ----
GLYPHS = {
    'sever': [(0.5, 0, 0, 1), (0.5, 0, 1, 1), (0, 1, 1, 1), (0.5, 0, 0.5, 0.6)],
    'ward': [(0.5, 0, 0.05, 0.5), (0.5, 0, 0.95, 0.5), (0.05, 0.5, 0.5, 1), (0.95, 0.5, 0.5, 1), (0.5, 0.3, 0.5, 0.7)],
    'fang': [(0, 0, 0.5, 1), (1, 0, 0.5, 1), (0.25, 0, 0.5, 0.5), (0.75, 0, 0.5, 0.5)],
    'veil': [(0, 0.2, 1, 0.2), (0.15, 0.2, 0.5, 1), (0.85, 0.2, 0.5, 1), (0.5, 0, 0.5, 0.2)],
    'rift': [(0.5, 0, 0.2, 0.45), (0.2, 0.45, 0.7, 0.55), (0.7, 0.55, 0.4, 1), (0.1, 0.1, 0.1, 0.4), (0.9, 0.6, 0.9, 0.9)],
    'crown': [(0, 1, 0, 0.3), (1, 1, 1, 0.3), (0, 0.3, 0.5, 0.7), (1, 0.3, 0.5, 0.7), (0.5, 0.7, 0.5, 0), (0, 1, 1, 1)],
}

def line(px, x0, y0, x1, y1, c):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) or 1
    for i in range(n + 1):
        put(px, int(round(x0 + (x1 - x0) * i / n)), int(round(y0 + (y1 - y0) * i / n)), c)

def glyph(px, name, x, y, size, c):
    for a, b, e, f in GLYPHS[name]:
        line(px, x + a * (size - 1), y + b * (size - 1), x + e * (size - 1), y + f * (size - 1), c)

GLYPH = 15
GLYPH_ROW = H - 1 - 26 - GLYPH // 2
WING_GLYPHS = (('sever', -125), ('veil', 125))

def glyphs_layer():
    # Isik katmani: kazinan glifler ve kristaller; HudGlyphGlow saydamligini Gerilim'e gore degistirir.
    crystal = canvas(W, H)
    HUD_DECOR[HUD_CLASS](crystal)
    px = canvas(W, H)
    for row in range(H):
        for col in range(W):
            c = crystal[row][col]
            x, y = col - W / 2 + 0.5, H - 1 - row + 0.5
            if not c[3] or c == OUT or wing_field(x, y) <= 1.2: continue
            if c in CRYSTAL:
                px[row][col] = (GLOW[2][0], GLOW[2][1], GLOW[2][2], 110 if c in CRYSTAL[:3] else 170)
            elif c in STEEL[2:]:
                # Savasci: yalniz celik agizlar parlar; kalkan ve balcak rengini korur.
                px[row][col] = (GLOW[2][0], GLOW[2][1], GLOW[2][2], 150)
    # Onde duran susun mor taslari da parlar (kilic ve kalkandaki kristaller).
    front = canvas(W, H)
    HUD_FRONT.get(HUD_CLASS, lambda _: None)(front)
    for row in range(H):
        for col in range(W):
            c = front[row][col]
            if c[3] and c in CRYSTAL[2:]:
                px[row][col] = (GLOW[2][0], GLOW[2][1], GLOW[2][2], 120 if c == CRYSTAL[2] else 170)
    for name, gx in WING_GLYPHS:
        glyph(px, name, int(gx + W / 2 - GLYPH / 2), GLYPH_ROW, GLYPH, GLOW[2])
    return W, H, px

def empty_glyph(name, size=22):
    px = canvas(size, size)
    glyph(px, name, 0, 0, size, hx('#40355f'))
    return size, size, px

def keycap(w=15, h=13, mark=None):
    # Tus isareti: yuvanin alt kenarina oturan kucuk koseli tas.
    px = canvas(w, h)
    def f(x, y):
        return polygon(x, y, [(0.5, 3.5), (3.5, 0.5), (w - 3.5, 0.5), (w - 0.5, 3.5), (w - 0.5, h - 3.5), (w - 3.5, h - 0.5),
                              (3.5, h - 0.5), (0.5, h - 3.5)])
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5, h - row - 0.5
            d = f(x, y)
            if d > 0: continue
            if d > -1: px[row][col] = OUT
            elif d > -2:
                gx, gy = field_grad(f, x, y)
                px[row][col] = ramp(METAL, 0.6 + 0.4 * (gx * LIGHT[0] + gy * LIGHT[1]))
            else: px[row][col] = RECESS[2]
    if mark: mark(px, w, h)
    return w, h, px

def mouse_mark(left):
    def draw(px, w, h):
        body, lit = METAL[5], GLOW[1]
        x0, y0 = w // 2 - 3, 2
        rows = ('.#####.', '#..#..#', '#..#..#', '#######', '#.....#', '#.....#', '#.....#', '.#####.')
        for j, r in enumerate(rows[:9]):
            for i, ch in enumerate(r):
                if ch == '#': px[y0 + j][x0 + i] = body
        for j in (1, 2):
            for i in ((1, 2) if left else (4, 5)):
                px[y0 + j][x0 + i] = lit
    return draw

def space_mark(px, w, h):
    y = h - 5
    for x in range(4, w - 4): px[y][x] = METAL[5]
    px[y - 1][4] = px[y - 2][4] = METAL[5]
    px[y - 1][w - 5] = px[y - 2][w - 5] = METAL[5]

MENU_W, MENU_H = 208, 84
MENU_SOCKETS = [(36, 26), (78, 48), (120, 26), (162, 48)]  # sol alttan, yuva merkezleri

def menu_field(x, y):
    d = float('inf')
    for i, (cx, cy) in enumerate(MENU_SOCKETS):
        d = smin(d, circle(x, y, cx, cy, 27), 9) if d != float('inf') else circle(x, y, cx, cy, 27)
    d = smin(d, polygon(x, y, [(36, 26), (78, 48), (120, 26), (162, 48), (162, 26)]) - 8, 8)
    d = smin(d, segment(x, y, 22, 32, 6, 60, 10, 0.4), 6)
    d = smin(d, segment(x, y, 178, 42, 202, 70, 10, 0.4), 6)
    return d

def menu_wing():
    w, h = MENU_W, MENU_H
    px = canvas(w, h)
    for cx, cy, deg, ln, wd in ((56, 46, 112, 28, 5), (102, 46, 66, 28, 5), (134, 62, 110, 18, 4)):
        shard(px, cx, cy, math.radians(deg), ln, wd, h=h, ox=0)
    for row in range(h):
        y = h - row - 0.5
        for col in range(w):
            x = col + 0.5
            d = menu_field(x, y)
            if d > 1.2: continue
            if d > 0: px[row][col] = OUT; continue
            t = -d
            gx, gy = field_grad(menu_field, x, y)
            if t < 4: px[row][col] = ramp(METAL, bevel_light(gx, gy, t, 4))
            elif t < 5: px[row][col] = OUT
            elif t < 6: px[row][col] = CRYSTAL[3] if gx * LIGHT[0] + gy * LIGHT[1] > 0 else CRYSTAL[0]
            else: px[row][col] = stone_at(col, row)
    return w, h, px

def crest():
    # Bolum ve altin levhasi (9-dilim: sol/sag 22, alt/ust 9): iki ucu ucgen tasli, govdesi kabartma gumus.
    w, h = 64, 26
    my = h / 2
    def f(x, y):
        return min(polygon(x, y, [(13, 2.5), (w - 13, 2.5), (w - 13, h - 2.5), (13, h - 2.5)]),
                   circle(x, y, 12.5, my, 11), circle(x, y, w - 12.5, my, 11))
    px = canvas(w, h)
    for row in range(h):
        for col in range(w):
            x, y = col + 0.5, h - row - 0.5
            d = f(x, y)
            if d > 1: continue
            if d > 0: px[row][col] = OUT; continue
            gx, gy = field_grad(f, x, y)
            if -d < 3: px[row][col] = ramp(METAL, bevel_light(gx, gy, -d, 3))
            elif -d < 4: px[row][col] = OUT
            else: px[row][col] = stone_at(col, row)
    triangle_gem(px, 11, my, 5, h)
    triangle_gem(px, w - 11, my, 5, h)
    return w, h, px

def tip_frame():
    # Aciklama kutusu (9-dilim 8): koyu cam, ince gumus kenar, koselerde kirpik kristal.
    n = 24
    px = canvas(n, n, (10, 7, 20, 240))
    for i in range(n):
        for a, b in ((i, 0), (i, n - 1), (0, i), (n - 1, i)): px[b][a] = OUT
        px[1][i] = METAL[5]; px[i][1] = METAL[4]; px[n - 2][i] = METAL[2]; px[i][n - 2] = METAL[2]
    for cx, cy in ((2, 2), (n - 3, 2), (2, n - 3), (n - 3, n - 3)):
        for dx in range(-2, 3):
            for dy in range(-2, 3):
                if abs(dx) + abs(dy) <= 2: put(px, cx + dx, cy + dy, CRYSTAL[4] if dx + dy < 0 else CRYSTAL[2])
    for x, y in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)): px[y][x] = T
    return n, n, px

ASSETS = (
    ('hud_wings', wings), ('hud_socket_l', lambda: socket(LARGE, gold=True)), ('hud_socket_s', lambda: socket(SMALL)),
    ('hud_socket_l_mask', lambda: disc_mask(LARGE)), ('hud_socket_s_mask', lambda: disc_mask(SMALL)),
    ('hud_orb_back', orb_back), ('hud_orb_fill', orb_fill), ('hud_orb_glass', orb_glass), ('hud_orb_frame', orb_frame),
    ('hud_grit_frame', grit_frame), ('hud_grit_fill', grit_mask), ('hud_grit_glow', grit_glow),
    ('hud_socket_glow_l', lambda: socket_glow(LARGE)), ('hud_plate', plate), ('hud_glyphs', glyphs_layer),
    ('hud_glyph_z', lambda: empty_glyph('fang')), ('hud_glyph_r', lambda: empty_glyph('ward')),
    ('hud_key', keycap), ('hud_key_lmb', lambda: keycap(mark=mouse_mark(True))), ('hud_key_rmb', lambda: keycap(mark=mouse_mark(False))),
    ('hud_key_space', lambda: keycap(w=25, mark=space_mark)), ('hud_status_ring', lambda: socket(24, rim=3)),
    ('hud_menu_wing', menu_wing), ('hud_crest', crest), ('hud_tip', tip_frame),
)

# ---- Oyun menusu (envanter): HUD'la ayni tas, gumus ve kristal. Cikti Art/UI/Menu/Resources/MenuArt (Resources.Load) ----

def chamfer_field(w, h, c):
    pts = [(c, 0), (w - c, 0), (w, c), (w, h - c), (w - c, h), (c, h), (0, h - c), (0, c)]
    return lambda x, y: polygon(x, y, pts)

def seamless_stone(x, y, period=22):
    # stone_at'in dosenebilen hali: butun desenler period'a bolunur.
    a = (x + y) % period; b = (x - y) % period
    if a == 0 or b == 0: return STONE[0]
    if a == 1 and ((x % period) // 5) % 2 == 0: return STONE[3]
    return STONE[2] if ((x % period) * 7 + (y % period) * 3) % 11 else STONE[1]

def menu_window():
    # Pencere (9-dilim 24, orta 44 dosenir): kesik koseli kalin gumus kabartma, koyu cizgi, mor ic cizgi, faset tas.
    n, border = 92, 24
    f = chamfer_field(n, n, 12)
    px = canvas(n, n)
    for row in range(n):
        for col in range(n):
            x, y = col + 0.5, n - row - 0.5
            d = f(x, y)
            if d > 0: continue
            t = -d
            gx, gy = field_grad(f, x, y)
            if t < 1: px[row][col] = OUT
            elif t < 6: px[row][col] = ramp(METAL, bevel_light(gx, gy, t - 1, 5))
            elif t < 7: px[row][col] = OUT
            elif t < 8: px[row][col] = CRYSTAL[3] if gx * LIGHT[0] + gy * LIGHT[1] > 0 else CRYSTAL[0]
            else: px[row][col] = seamless_stone(col - border, row - border)
    return n, n, px

def menu_corner():
    # Pencere kosesi (sol ust; digerleri aynalanir): gumus topuz, ucgen tas ve disa uzanan kristal kumesi.
    n = 48
    px = canvas(n, n)
    c = 21
    for deg, ln, wd in ((135, 20, 5), (168, 16, 4), (102, 16, 4)):
        shard(px, c, n - c, math.radians(deg), ln, wd, h=n, ox=0)
    def f(x, y):
        return smin(circle(x, y, c, c, 12), min(segment(x, y, c, c, n, c, 7, 3), segment(x, y, c, c, c, 0, 7, 3)), 5)
    for row in range(n):
        for col in range(n):
            x, y = col + 0.5, n - row - 0.5
            # Tuval y'si alttan: kose tuvalin sol ustunde dursun diye y aynalanir.
            yy = n - y
            d = f(x, yy)
            if d > 1: continue
            if d > 0: px[row][col] = OUT; continue
            gx, gy = field_grad(f, x, yy)
            px[row][col] = ramp(METAL, bevel_light(gx, -gy, -d, 4)) if -d < 4 else (OUT if -d < 5 else stone_at(col, row))
    triangle_gem(px, c, n - c, 6, n)
    return n, n, px

def menu_panel():
    # Icerik paneli (9-dilim 12, orta 12 dosenir): ince gumus kenar, koyu cam zemin.
    n, border = 36, 12
    f = chamfer_field(n, n, 5)
    px = canvas(n, n)
    fill, dot = hx('#141026'), hx('#191430')
    for row in range(n):
        for col in range(n):
            x, y = col + 0.5, n - row - 0.5
            d = f(x, y)
            if d > 0: continue
            t = -d
            gx, gy = field_grad(f, x, y)
            if t < 1: px[row][col] = OUT
            elif t < 3: px[row][col] = ramp(METAL[:6], bevel_light(gx, gy, t - 1, 2))
            elif t < 4: px[row][col] = OUT
            else: px[row][col] = dot if (col - row) % 12 == 0 else fill
    return n, n, px

def white_shape(w, h, f):
    px = canvas(w, h)
    for row in range(h):
        for col in range(w):
            if f(col + 0.5, h - row - 0.5) <= 0: px[row][col] = (255, 255, 255, 255)
    return w, h, px

def menu_chamfer():
    # Duz beyaz kesik koseli sekil (9-dilim 6): dugme ve hucre zemini, rengi Image.color'dan.
    return white_shape(18, 18, chamfer_field(18, 18, 4))

def menu_gloss():
    # Dugmenin kabartmasi (9-dilim 6): ust kenarda isik, alt kenarda golge, orta saydam.
    n = 18
    f = chamfer_field(n, n, 4)
    px = canvas(n, n)
    for row in range(n):
        for col in range(n):
            x, y = col + 0.5, n - row - 0.5
            t = -f(x, y)
            if t < 0 or t > 2: continue
            gx, gy = field_grad(f, x, y)
            lit = gx * LIGHT[0] + gy * LIGHT[1]
            px[row][col] = (255, 255, 255, 60) if lit > 0 else (0, 0, 0, 110)
    return n, n, px

def cell_frame():
    # Canta hucresinin cercevesi (9-dilim 6): acik gumus, Image.color ile boyanir; icerisi saydam, ust ic kenarda golge.
    n = 18
    f = chamfer_field(n, n, 4)
    px = canvas(n, n)
    ramp_light = METAL[3:6]
    for row in range(n):
        for col in range(n):
            x, y = col + 0.5, n - row - 0.5
            d = f(x, y)
            if d > 0: continue
            t = -d
            gx, gy = field_grad(f, x, y)
            lit = gx * LIGHT[0] + gy * LIGHT[1]
            if t < 1: px[row][col] = OUT
            elif t < 3: px[row][col] = ramp(ramp_light, 0.5 + 0.5 * lit)
            elif t < 4 and lit > 0: px[row][col] = (0, 0, 0, 130)
    return n, n, px

def inv_ring(size, rim):
    # Yuvarlak yuvanin halkasi: acik gumus (Image.color ile boyanir), icerisi saydam, ust ic kenarda golge.
    px = canvas(size, size)
    c = (size - 1) / 2
    r = size / 2
    ramp_light = METAL[3:]
    for row in range(size):
        for col in range(size):
            dx, dy = col - c, c - row
            q = math.hypot(dx, dy)
            t = r - 0.5 - q
            if t < 0: continue
            lit = (dx * LIGHT[0] + dy * LIGHT[1]) / (q or 1)
            if t < 1: px[row][col] = OUT
            elif t < rim:
                m = (t - 1) / max(rim - 1, 1)
                px[row][col] = ramp(ramp_light, 0.5 + 0.5 * lit * (1 if m < 0.5 else -1))
            elif t < rim + 1: px[row][col] = OUT
            elif t < rim + 3 and lit > 0.2: px[row][col] = (0, 0, 0, 120)
    return size, size, px

def inv_disc(size, inset=1):
    c = (size - 1) / 2
    return white_shape(size, size, lambda x, y: math.hypot(x - 0.5 - c, y - 0.5 - c) - (size / 2 - inset))

def inv_glow(size, inset=2):
    # Tier rengi: yuvanin icinde alttan yukari sonen beyaz.
    w, h, px = inv_disc(size, inset)
    for row in range(h):
        k = (row + 0.5) / h
        a = int(255 * k ** 2.2)
        for col in range(w):
            if px[row][col][3]: px[row][col] = (255, 255, 255, a)
    return w, h, px

def accessory_glyph(kind):
    # Kucuk yuvalarin isareti (16x16): yazi sigmaz, yuzuk ve kolye cizimi durur.
    n = 16
    px = canvas(n, n)
    c = hx('#ffffff')
    if kind == 'ring':
        for row in range(n):
            for col in range(n):
                q = math.hypot(col - 7.5, row - 9)
                if 3.6 <= q <= 5.4: px[row][col] = c
        for x, y in ((6, 3), (7, 2), (8, 2), (9, 3), (7, 3), (8, 3), (7, 4), (8, 4)): px[y][x] = c
    else:
        pts = [(7.5 + 6 * math.cos(math.pi * i / 10), 1 + 6.5 * math.sin(math.pi * i / 10)) for i in range(11)]
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            line(px, ax, ay, bx, by, c)
        for x, y in ((7, 8), (8, 8), (6, 9), (9, 9), (5, 10), (10, 10), (6, 11), (9, 11), (7, 12), (8, 12), (7, 13), (8, 13)):
            px[y][x] = c
        for x in range(6, 10): px[10][x] = c
    return n, n, px

MENU_ASSETS = (
    ('menu_window', menu_window), ('menu_corner', menu_corner), ('menu_panel', menu_panel), ('menu_chamfer', menu_chamfer),
    ('menu_gloss', menu_gloss), ('menu_crest', crest), ('inv_cell_frame', cell_frame),
    ('inv_ring_l', lambda: inv_ring(48, 4)), ('inv_ring_s', lambda: inv_ring(30, 3)),
    ('inv_disc_l', lambda: inv_disc(48)), ('inv_disc_s', lambda: inv_disc(30)),
    ('inv_glow_l', lambda: inv_glow(48)), ('inv_glow_s', lambda: inv_glow(30)),
    ('inv_glyph_ring', lambda: accessory_glyph('ring')), ('inv_glyph_necklace', lambda: accessory_glyph('necklace')),
)

if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, fn in ASSETS:
        write_png(os.path.join(out, name + '.png'), *fn())
    menu = os.path.join(out, '..', 'Menu', 'Resources', 'MenuArt')
    os.makedirs(menu, exist_ok=True)
    for name, fn in MENU_ASSETS:
        write_png(os.path.join(menu, name + '.png'), *fn())
