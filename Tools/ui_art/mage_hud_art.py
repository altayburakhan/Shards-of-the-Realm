# Buyucu HUD'u "Yildiz Usturlabi" (gece laciverti, arcane camgobegi, ay gumusu). Bu betik iki is yapar:
#  init <klasor>  : PixelLab'a baslangic (init) olarak verilen geometri cizimleri ve palet resmi
#  build <klasor> <pixellab klasoru> <cikti klasoru> : PixelLab ciktilarindan oyunun HUD parcalarini kurar
#                   (sag sayfa = sol sayfanin aynasi, Yanki halkasi dolgusu, maskeler kodla)
# Olcu: 1 piksel = 1 HUD panel birimi (HudBuilder.PanelSize 520x112, olcek 0.6). Konumlar MageHud.cs ile ayni.
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def hx(s, a=255): return (int(s[1:3], 16), int(s[3:5], 16), int(s[5:7], 16), a)
T = (0, 0, 0, 0)
OUT = hx('#04060f')
NAVY = [hx(c) for c in ('#070b1c', '#0b1230', '#111b44', '#18265a', '#213372', '#2c4290')]
SILVER = [hx(c) for c in ('#2c3550', '#4a5678', '#7886a8', '#aebbd8', '#e4ecff')]
ARC = [hx(c) for c in ('#0c4a5a', '#16808e', '#2fc4cc', '#7af0f0', '#d8ffff')]
STAR = [hx('#fff6d8'), hx('#c8d8ff')]
PALETTE = [OUT] + NAVY + SILVER + ARC + STAR

# ---- Geometri (panel birimi; x ortadan, y alttan yukari) ----
ORB_Y = 58
RING_OUT, TRACK_OUT, TRACK_IN, RING_IN, ORB_R = 52, 49, 42, 38, 31
PAGE_SPINE, PAGE_END = 40, 270
ASTRO = 128          # usturlap cizim boyu (kare)
LEFT_W, LEFT_H = 280, 112

def clamp(v, a=0.0, b=1.0): return a if v < a else b if v > b else v
def ramp(r, t): return r[int(clamp(t) * (len(r) - 1) + 0.5)]
def blend(d, s):
    a = s[3] / 255
    if a <= 0: return d
    da = d[3] / 255; oa = a + da * (1 - a)
    return tuple(int((s[i] * a + d[i] * da * (1 - a)) / oa + .5) for i in range(3)) + (int(oa * 255 + .5),)
def canvas(w, h): return [[T] * w for _ in range(h)]

# Sol sayfa (sirttan disa). u: ortadan uzaklik, v: alttan yukseklik.
def page_sdf(u, v):
    if u < PAGE_SPINE - 8: return 1
    t = (u - PAGE_SPINE) / (PAGE_END - PAGE_SPINE)
    top = 74 + 24 * t - 6 * math.sin(clamp(t) * math.pi)
    bot = 4 + 9 * t
    outer = PAGE_END + 3 * math.sin((v - 10) / 90 * math.pi)
    return max(v - top, bot - v, u - outer, (PAGE_SPINE - 8) - u)

def draw_left_page(px):
    for y in range(LEFT_H):
        for x in range(LEFT_W):
            u, v = LEFT_W - x - 0.5, LEFT_H - y - 0.5
            d = page_sdf(u, v)
            if d > 0: continue
            t = (u - PAGE_SPINE) / (PAGE_END - PAGE_SPINE)
            if d > -1.2: c = OUT
            elif d > -3.6: c = SILVER[3] if v > 40 else SILVER[2]
            elif d > -4.6: c = SILVER[1]
            elif d > -5.6: c = OUT
            else:
                g = 0.35 + 0.35 * (1 - abs(t - 0.45) * 1.5) + 0.12 * (v / 100)
                c = ramp(NAVY, g)
                # sayfa yaprak cizgileri (alt kenarda)
                if d > -9 and v < 30 and int(u) % 3 == 0: c = NAVY[1]
            px[y][x] = c
    # Takimyildiz (soluk, sayfa ustu)
    stars = [(250, 74), (226, 86), (196, 80), (170, 92), (120, 84), (96, 70)]
    for (a, b), (c2, d2) in zip(stars, stars[1:]):
        n = int(math.hypot(c2 - a, d2 - b))
        for k in range(0, n, 2):
            u, v = a + (c2 - a) * k / n, b + (d2 - b) * k / n
            x, y = int(LEFT_W - u), int(LEFT_H - v)
            px[y][x] = blend(px[y][x], ARC[1][:3] + (150,))
    for u, v in stars:
        x, y = int(LEFT_W - u), int(LEFT_H - v)
        for dx, dy, c in ((0, 0, STAR[0]), (1, 0, STAR[1]), (-1, 0, STAR[1]), (0, 1, STAR[1]), (0, -1, STAR[1])):
            px[y + dy][x + dx] = c
    # Sirtin yarisi: gumus cilt
    for y in range(LEFT_H):
        for x in range(LEFT_W - PAGE_SPINE - 6, LEFT_W):
            u, v = LEFT_W - x - 0.5, LEFT_H - y - 0.5
            if v < 2 or v > 92 - 0.012 * u * u: continue
            c = ramp(SILVER, 0.25 + 0.2 * math.cos(u / (PAGE_SPINE + 6) * math.pi / 2))
            if u > PAGE_SPINE: c = OUT
            px[y][x] = c

def draw_astrolabe(px):
    c0 = ASTRO / 2
    for y in range(ASTRO):
        for x in range(ASTRO):
            dx, dy = x + .5 - c0, y + .5 - c0
            d = math.hypot(dx, dy)
            ang = (math.degrees(math.atan2(dx, -dy)) + 360) % 360
            l = clamp(0.5 - 0.4 * (dx + dy) / (RING_OUT * 1.414))
            c = None
            if d > RING_OUT + .5:
                # Dort yonde kucuk sivri cikinti (pusula), tepede tac
                for a0 in (90, 270, 180):
                    da = min(abs(ang - a0), 360 - abs(ang - a0))
                    if d < RING_OUT + 8 - da * 0.9:
                        c = OUT if d > RING_OUT + 6.5 - da * 0.9 else ramp(SILVER, l)
            elif d > RING_OUT - 1: c = OUT
            elif d > TRACK_OUT: c = ramp(SILVER, l + 0.1)
            elif d > TRACK_OUT - 1: c = OUT
            elif d > TRACK_IN:
                c = NAVY[1]
                if (ang % 30) < 2.4: c = SILVER[1]
            elif d > TRACK_IN - 1: c = OUT
            elif d > RING_IN: c = ramp(SILVER, l)
            elif d > RING_IN - 1: c = OUT
            elif d > ORB_R:
                c = ramp(NAVY, 0.25 + 0.25 * l)
                if int(ang) % 45 in (21, 22, 23) and abs(d - (RING_IN - 3.5)) < 1.6: c = ARC[2]
            elif d > ORB_R - 1: c = OUT
            if c: px[y][x] = c

def diamond(px, cx, cy, r):
    for y in range(len(px)):
        for x in range(len(px[0])):
            d = (abs(x + .5 - cx) + abs(y + .5 - cy)) / 1.414 - r
            if d > 0: continue
            l = clamp(0.5 - 0.35 * ((x + .5 - cx) + (y + .5 - cy)) / r)
            if d > -1.2: c = OUT
            elif d > -4: c = ramp(SILVER, l)
            elif d > -5: c = OUT
            else: c = ramp(NAVY, 0.1 + 0.25 * (1 + d / r))
            px[y][x] = c

def hexagon(px, cx, cy, r):
    for y in range(len(px)):
        for x in range(len(px[0])):
            dx, dy = x + .5 - cx, y + .5 - cy
            q = max(abs(dx) * 0.866 + abs(dy) * 0.5, abs(dy)) - r
            if q > 0: continue
            if q > -1.2: c = OUT
            elif q > -3.4: c = ramp(SILVER, clamp(0.55 - 0.4 * (dx + dy) / r))
            elif q > -4.4: c = OUT
            else: c = NAVY[1]
            px[y][x] = c

# Parca sayfasi (128x128): buyuk baklava 56, kucuk baklava 46, altigen 30, tus plakasi 22x12.
PARTS = {'socket_l': (0, 0, 56), 'socket_s': (60, 0, 46), 'gem': (60, 50, 30), 'key': (96, 50, 24)}

def draw_parts(px):
    x, y, s = PARTS['socket_l']; diamond(px, x + s / 2, y + s / 2, s / 2 / 1.414 * 1.414 * 0.70)
    x, y, s = PARTS['socket_s']; diamond(px, x + s / 2, y + s / 2, s / 2 * 0.70)
    x, y, s = PARTS['gem']; hexagon(px, x + s / 2, y + s / 2, s / 2 - 1)
    x, y, s = PARTS['key']
    for yy in range(y + 6, y + 18):
        for xx in range(x, x + s):
            edge = yy in (y + 6, y + 17) or xx in (x, x + s - 1)
            px[yy][xx] = OUT if edge else (SILVER[2] if yy < y + 9 else NAVY[2])

# Simge sayfasi (128x32): ileri buyu, cevre buyu, isinlanma, tarif runu.
def draw_icons(px):
    def disc(cx, cy, r, c):
        for y in range(32):
            for x in range(cx - r - 1, cx + r + 2):
                if math.hypot(x + .5 - cx, y + .5 - cy) <= r: px[y][x] = c
    # 1 ileri: camgobegi mermi + kuyruk
    for i in range(12):
        disc(6 + i, 22 - i, 1 + i // 4, ARC[1 + min(3, i // 3)])
    disc(21, 10, 5, ARC[3]); disc(20, 9, 2, ARC[4])
    # 2 cevre: halka
    for y in range(32):
        for x in range(32, 64):
            d = math.hypot(x + .5 - 48, y + .5 - 16)
            if 9 < d < 13: px[y][x] = ARC[3] if d < 11 else ARC[2]
            elif d < 4: px[y][x] = ARC[4]
    # 3 isinlanma: iki siluet (soluk ve parlak)
    for y in range(32):
        for x in range(64, 96):
            for ox, col in ((72, ARC[1]), (86, ARC[3])):
                if math.hypot(x + .5 - ox, y + .5 - 10) < 3.2 or (abs(x + .5 - ox) < 4 - (y - 14) * 0.1 and 13 < y < 26):
                    px[y][x] = col
    # 4 tarif: rulo parsomen + run
    for y in range(6, 26):
        for x in range(100, 124):
            px[y][x] = SILVER[3] if y in (6, 7, 24, 25) else NAVY[4]
    for y in range(10, 22):
        px[y][112] = ARC[3]
    for x in range(108, 117):
        px[16][x] = ARC[3]

def cmd_init(folder):
    os.makedirs(folder, exist_ok=True)
    p = canvas(LEFT_W, LEFT_H); draw_left_page(p); write_png(os.path.join(folder, 'init_page.png'), LEFT_W, LEFT_H, p)
    p = canvas(ASTRO, ASTRO); draw_astrolabe(p); write_png(os.path.join(folder, 'init_astrolabe.png'), ASTRO, ASTRO, p)
    p = canvas(128, 128); draw_parts(p); write_png(os.path.join(folder, 'init_parts.png'), 128, 128, p)
    p = canvas(128, 32); draw_icons(p); write_png(os.path.join(folder, 'init_icons.png'), 128, 32, p)
    pal = [[PALETTE[i % len(PALETTE)] for i in range(len(PALETTE))] for _ in range(4)]
    write_png(os.path.join(folder, 'palette.png'), len(PALETTE), 4, pal)

# ---- Kurulum: PixelLab ciktilarindan oyun parcalari ----
BODY_W, BODY_H = 560, 128
SPINE_CUT = 47
BODY_BOTTOM = -6          # govdenin alt kenari panelin altindan bu kadar asagida (usturlap tasar)
ECHO_IN, ECHO_OUT = 42.0, 48.6   # PixelLab usturlabinin koyu kanali (olculdu)
CROPS = {'socket_l': (1, 1, 54, 54), 'socket_s': (61, 1, 44, 44), 'gem': (60, 51, 30, 28)}

def crop(src, x, y, w, h): return [row[x:x + w] for row in src[y:y + h]]

def paste(dst, src, ox, oy):
    for y, row in enumerate(src):
        for x, c in enumerate(row):
            if c[3] and 0 <= oy + y < len(dst) and 0 <= ox + x < len(dst[0]):
                dst[oy + y][ox + x] = blend(dst[oy + y][ox + x], c)

def inner_mask(src):
    # Yuvanin ici: ortadan koyu piksellere yayilan alan (gumus kenarda durur).
    h, w = len(src), len(src[0])
    m = [[T] * w for _ in range(h)]
    st = [(w // 2, h // 2)]; seen = set(st)
    while st:
        x, y = st.pop()
        m[y][x] = (255, 255, 255, 255)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            u, v = x + dx, y + dy
            if (u, v) in seen or not (0 <= u < w and 0 <= v < h): continue
            c = src[v][u]
            if c[3] and (c[0] + c[1] + c[2]) / 3 < 70:
                seen.add((u, v)); st.append((u, v))
    return m

def echo_ring(glow=False):
    px = canvas(ASTRO, ASTRO); c0 = ASTRO / 2
    for y in range(ASTRO):
        for x in range(ASTRO):
            d = math.hypot(x + .5 - c0, y + .5 - c0)
            if glow:
                k = 1 - abs(d - (ECHO_IN + ECHO_OUT) / 2) / 9
                if k > 0: px[y][x] = ARC[3][:3] + (int(170 * k * k),)
            elif ECHO_IN <= d <= ECHO_OUT:
                t = (d - ECHO_IN) / (ECHO_OUT - ECHO_IN)
                c = ARC[4] if t > 0.82 else ARC[3] if t > 0.55 else ARC[2] if t > 0.2 else ARC[1]
                px[y][x] = c[:3] + (215,)
    return px

def cmd_build(src_dir, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    def load(n): return read_png(os.path.join(src_dir, n))[2]
    page, astro, parts, icons = load('px_page.png'), load('px_astrolabe.png'), load('px_parts.png'), load('px_icons.png')
    # PixelLab sayfaya sirt (gumus silindir) cizdi: usturlabin altinda kalan kismi kesilir, kure deligi temiz kalsin.
    page = [[c if (LEFT_W - x) > SPINE_CUT else T for x, c in enumerate(row)] for row in page]
    # Kesilen ic kenara gumus cerceve: dista koyu cizgi, iki gumus, icte koyu cizgi (sayfanin oteki kenarlari gibi).
    edge = LEFT_W - SPINE_CUT - 1
    for row in page:
        if not row[edge - 4][3]: continue
        for k, c in enumerate((OUT, SILVER[3], SILVER[2], OUT)):
            row[edge - k] = c
    body = canvas(BODY_W, BODY_H)
    top = BODY_H - 1 + BODY_BOTTOM - (LEFT_H - 1)   # sayfanin ust satiri
    paste(body, page, BODY_W // 2 - LEFT_W, top)
    paste(body, [list(reversed(r)) for r in page], BODY_W // 2, top)
    paste(body, astro, BODY_W // 2 - ASTRO // 2, BODY_H + BODY_BOTTOM - ORB_Y - ASTRO // 2)
    def save(name, px): write_png(os.path.join(out_dir, name + '.png'), len(px[0]), len(px), px)
    save('mage_hud_body', body)
    # Telefonda sayfalar gizli: yalniz usturlap (govdenin ortasindaki kareyle ayni, SHA-84).
    save('mage_hud_astrolabe', astro)
    save('mage_echo_fill', echo_ring())
    save('mage_echo_glow', echo_ring(True))
    for key, (x, y, w, h) in CROPS.items():
        part = crop(parts, x, y, w, h)
        save('mage_' + key, part)
        if key.startswith('socket'): save('mage_' + key + '_mask', inner_mask(part))
    for i, name in enumerate(('cast', 'around', 'blink', 'recipe')):
        save('mage_icon_' + name, crop(icons, i * 32, 0, 32, 32))
    # Cevre ve isinlanma ikinci uretimden (ilk ciktida isinlanma ikinci bir mermiye benziyordu).
    icons2 = load('px_icons2.png')
    save('mage_icon_around', crop(icons2, 0, 0, 32, 32))
    save('mage_icon_blink', crop(icons2, 32, 0, 32, 32))

# Menu kanadi ve dugmeleri (savascinin mor-gumus cizimi) buyucu renklerine: mor tonlar laciverte, kristaller camgobegine.
import colorsys
def recolor(px):
    out = []
    for row in px:
        r2 = []
        for c in row:
            if not c[3]:
                r2.append(c); continue
            h, s, v = colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)
            if s > 0.12:
                # mor (0.68-0.85) -> lacivert/camgobegi; parlak olanlar camgobegine, koyular laciverte
                h = 0.52 if v > 0.7 else 0.62
                s = min(1.0, s * 1.15)
            else:
                # gumus: hafif soguk mavi
                h, s = 0.6, max(s, 0.08)
            r, g, b = colorsys.hsv_to_rgb(h, s, v)
            r2.append((int(r * 255 + .5), int(g * 255 + .5), int(b * 255 + .5), c[3]))
        out.append(r2)
    return out

def cmd_menu(hud_dir, out_dir):
    for src, dst in (('hud_menu_wing.png', 'mage_menu_wing.png'), ('hud_socket_s.png', 'mage_menu_socket.png')):
        w, h, px = read_png(os.path.join(hud_dir, src))
        write_png(os.path.join(out_dir, dst), w, h, recolor(px))

if __name__ == '__main__':
    if sys.argv[1] == 'init':
        cmd_init(sys.argv[2])
    elif sys.argv[1] == 'build':
        cmd_build(sys.argv[2], sys.argv[3])
    elif sys.argv[1] == 'menu':
        cmd_menu(sys.argv[2], sys.argv[3])
