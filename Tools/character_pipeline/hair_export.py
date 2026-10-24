# Saç katmanları (karakter yaratma): PixelLab bölgesel boyamasının (inpaint) kel kafa kırpıntısından farkı.
#   kaynak: <src>/crop_<yön>.png  (body_idle_<yön>_0.png'nin x 11..75, y 0..64 kırpıntısı, 64x64)
#           <src>/<stil>/<yön>.png (aynı kırpıntı, maskelenen kafa bölgesine saç çizilmiş)
#   hedef : <dst>/hair_<stil>_<yön>.png (8 yön; doğu yönleri batının aynası)
# Ten renginde kalan (alnın yeniden çizilmesi; çevresi saç olan açık parıltılar saç sayılır), göz mavisi ve 6 pikselden küçük kopuk parçalar atılır. Saç tonları
# her yönde kendi parlaklık çeyreklerine göre 4 gri seviyeye indirilir (AppearancePalette.HairBase); çok koyu pikseller
# gövdenin dış çizgi rengine çekilir. Unity bu grileri seçilen saç rengine boyar.
# Kullanim: python3 hair_export.py <src> <dst> <stil> [stil ...]
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from png import read_png, write_png

DIRS = ['south', 'south-west', 'west', 'north-west', 'north']
MIRRORS = {'south-east': 'south-west', 'east': 'west', 'north-east': 'north-west'}
SKIN = [(0xfb, 0xe0, 0xc8), (0xf2, 0xb9, 0x94), (0xd9, 0x8b, 0x6c), (0xa8, 0x5a, 0x4a), (0xc9, 0x73, 0x4f)]
EYE = [(0x5b, 0x8f, 0xd1), (0x2f, 0x4f, 0x86)]
OUTLINE = (0x1a, 0x12, 0x20)
LEVELS = [(0x40, 0x40, 0x40), (0x70, 0x70, 0x70), (0xa0, 0xa0, 0xa0), (0xd0, 0xd0, 0xd0)]
OUTLINE_LUMA = 28
MIN_PIECE = 6
# Elle düzeltmeler: (stil, yön) -> 'forehead': saç çizgisi öne çekilir, kafanın göz hizasının üstündeki kel kısmı saçla
# dolar (topuzun yan görünümünde PixelLab saçı kafanın arkasına çizmişti; önden bakışla uyuşmuyordu).
FIXES = {('topknot', 'west'): 'forehead'}
# Topuzun yan görünümünde alnın üstündeki saç yatay düz bir çizgiyle bitiyordu (dümdüz kâkül): alt kenar sivri tutamlara
# çevrilir (jag_fringe). Değerler batı kırpıntısının koordinatlarında; doğu bunun aynası.
FRINGES = {('topknot', 'west'): {
    'top': 23,
    # Sütun -> tutamın bittiği satır: üç sivri tutam (23, 27, 32), aralarında kısa kalan yerlerden alın görünür.
    'bottoms': {21: 26, 22: 28, 23: 30, 24: 29, 25: 27, 26: 29, 27: 31, 28: 30, 29: 28, 30: 26, 31: 28, 32: 30, 33: 29},
    # Alnın önüne taşan kâkül (yüz çizgisi x 20'de dümdüz duruyordu): kafanın yuvarlak üst hattı öne doğru sürer, satır
    # 23-25'te en öne (x 17) çıkar, iki sivri tutamla öne-aşağı biter. Satır -> (x, ton) listesi; ton 'o' dış çizgi,
    # 1-4 saç tonları (LEVELS, 4 en açık).
    'front': {
        20: [(19, 'o'), (20, 4)],
        21: [(18, 'o'), (19, 4), (20, 4)],
        22: [(18, 'o'), (19, 3), (20, 4)],
        23: [(17, 'o'), (18, 3), (19, 3), (20, 3)],
        24: [(17, 'o'), (18, 3), (19, 2), (20, 3)],
        25: [(17, 'o'), (18, 2), (19, 2), (20, 2)],
        26: [(17, 'o'), (18, 1), (19, 2), (20, 1)],
        27: [(17, 'o'), (18, 1), (19, 'o'), (20, 1)],
        28: [(17, 'o'), (20, 'o')],
    },
}}


def near(c, colors, limit):
    return min(sum((a - b) ** 2 for a, b in zip(c, s)) for s in colors) < limit ** 2


def luma(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def layer_of(base, painted):
    w, h, a = base
    _, _, b = painted
    pixels, skinlike = {}, {}
    for y in range(h):
        for x in range(w):
            pb = b[y][x]
            if pb[3] == 0 or a[y][x] == pb:
                continue
            c = pb[:3]
            if near(c, EYE, 30):
                continue
            (skinlike if near(c, SKIN, 40) else pixels)[(x, y)] = c
    # Ten rengine benzeyen piksel, çevresinin çoğu saçsa saçın parıltısıdır (yoksa yeniden çizilen alın, atılır).
    for _ in range(3):
        grown = {}
        for (x, y), c in skinlike.items():
            around = sum((x + dx, y + dy) in pixels for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy)
            if around >= 4:
                grown[(x, y)] = c
        if not grown:
            break
        pixels.update(grown)
        for q in grown:
            del skinlike[q]
    # Küçük kopuk parçaları at (fırça artıkları).
    seen, keep = set(), {}
    for start in pixels:
        if start in seen:
            continue
        piece, stack = [], [start]
        seen.add(start)
        while stack:
            x, y = stack.pop()
            piece.append((x, y))
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q in pixels and q not in seen:
                    seen.add(q)
                    stack.append(q)
        if len(piece) >= MIN_PIECE:
            for p in piece:
                keep[p] = pixels[p]
    return keep


def fill_holes(base, px, back_view=False):
    """
    Saçın içinde kalan boyanmamış (altından kel kafanın teni, kafadaki mavi parıltı ya da zemin görünen) pikselleri doldurur:
    böyle bir piksel 8 komşusundan en az 5'i saçsa delik sayılır, komşularındaki en yaygın saç tonunu alır; içe doğru
    tekrarlanır. Arka bakışta kafanın üst kısmında 4 komşu yeter (yüz yok). Kâkülün altındaki alın ve kulaklar (çevresi
    saçla sarılı değil) olduğu gibi kalır.
    """
    opaque = [y for y, row in enumerate(base) for p in row if p[3]]
    crown = min(opaque) + 15
    for _ in range(6):
        filled = []
        for y in range(1, 63):
            for x in range(1, 63):
                b = base[y][x]
                # Saçın içindeki saydam boşluk da (arkadan zemin görünür) delik sayılır.
                if px[y][x][3] or (b[3] and not (near(b[:3], SKIN, 10) or b[:3] in EYE)):
                    continue
                tones = [px[y + dy][x + dx][:3] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                         if (dx or dy) and px[y + dy][x + dx][3]]
                # Saydam boşluklar fill_enclosed'da (kenardaki girintiler, dikenli uçlar dolmasın diye).
                if not b[3]:
                    continue
                need = 4 if back_view and y < crown else 5
                if len(tones) < need:
                    continue
                inner = [t for t in tones if t != OUTLINE] or tones
                filled.append((x, y, max(set(inner), key=inner.count)))
        if not filled:
            return
        for x, y, tone in filled:
            px[y][x] = tone + (255,)


def fill_enclosed(px):
    """Saçın tamamen çevrelediği (tuvalin kenarına açılmayan) boşlukları komşularındaki en yaygın saç tonuyla doldurur."""
    h, w = len(px), len(px[0])
    outside = set()
    stack = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    stack = [p for p in stack if px[p[1]][p[0]][3] == 0]
    outside.update(stack)
    while stack:
        x, y = stack.pop()
        for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            qx, qy = q
            if 0 <= qx < w and 0 <= qy < h and q not in outside and px[qy][qx][3] == 0:
                outside.add(q)
                stack.append(q)
    holes = [(x, y) for y in range(h) for x in range(w) if px[y][x][3] == 0 and (x, y) not in outside]
    for _ in range(4):
        left = []
        for x, y in holes:
            tones = [px[y + dy][x + dx][:3] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                     if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h and px[y + dy][x + dx][3]]
            inner = [t for t in tones if t != OUTLINE] or tones
            if inner:
                px[y][x] = max(set(inner), key=inner.count) + (255,)
            else:
                left.append((x, y))
        holes = left
        if not holes:
            return


def fill_forehead(base, px):
    """
    Kafanın göz hizasının üstündeki kel (ten) kısmını saçla doldurur, önden bakıştaki kâkül gibi: alt kenar tutam tutam
    dişli (bazı tutamlar bir piksel uzun), tonlar dikey tutam çizgileriyle değişir, uçlar koyu.
    """
    eyes = [y for y, row in enumerate(base) for x, p in enumerate(row) if p[3] and p[:3] in EYE]
    limit = min(eyes) - 2
    skull = {(x, y) for y, row in enumerate(base) for x, p in enumerate(row)
             if y < limit + 1 and p[3] and near(p[:3], SKIN, 10) and px[y][x][3] == 0}
    if not skull:
        return
    top = min(y for _, y in skull)
    # Tutam uzunlukları (sütuna göre tekrar eden): 0 = göz hizasının 2 üstü, 1 = bir piksel daha aşağı.
    teeth = [1, 0, 0, 1, 1, 0, 1, 0, 0]
    for x, y in skull:
        bottom = limit - 1 + teeth[x % len(teeth)]
        if y > bottom:
            continue
        if y >= bottom - 1:
            tone = LEVELS[0]
        else:
            depth = (y - top) / max(1, bottom - top)
            level = 3 - min(2, int(depth * 3))
            # Her üçüncü sütun bir ton koyu: tutam çizgisi.
            if x % 3 == 0:
                level -= 1
            tone = LEVELS[max(1, level)]
        px[y][x] = tone + (255,)


def jag_fringe(px, fringe):
    """Kâkülün alt kenarını sivri tutamlara çevirir: her sütun 'top' satırından kendi bitiş satırına kadar saç, altı
    açılır (alın görünür); tonlar aşağı doğru koyulaşır, uç en koyu, tutam araları (çevresinden kısa sütunlar) koyu.
    'front' verilmişse alnın önüne taşan kâkül de çizilir."""
    top, bottoms = fringe['top'], fringe['bottoms']
    for x, bottom in bottoms.items():
        valley = bottom < bottoms.get(x - 1, bottom) and bottom < bottoms.get(x + 1, bottom)
        lowest = max(bottoms.values())
        for y in range(top, lowest + 1):
            if y > bottom:
                # Eskiden saçla kaplı alt kısım açılır (yüz görünür).
                if y <= lowest and px[y][x][3] and px[y][x][:3] != OUTLINE:
                    px[y][x] = (0, 0, 0, 0)
                continue
            depth = (y - top) / max(1, bottom - top)
            level = 0 if y == bottom else 2 - min(1, int(depth * 2))
            if valley and y > top:
                level = max(0, level - 1)
            px[y][x] = LEVELS[level] + (255,)
    for y, cells in fringe.get('front', {}).items():
        for x, tone in cells:
            px[y][x] = (OUTLINE if tone == 'o' else LEVELS[tone - 1]) + (255,)


def export(src, dst, style):
    layers = {d: layer_of(read_png(f'{src}/crop_{d}.png'), read_png(f'{src}/{style}/{d}.png')) for d in DIRS}
    os.makedirs(dst, exist_ok=True)
    images = {}
    for d, layer in layers.items():
        # Eşikler her yönde ayrı: PixelLab her yönü farklı ışıkla çizebiliyor, yönler aynı ton dağılımını alsın.
        lumas = sorted(luma(c) for c in layer.values() if luma(c) >= OUTLINE_LUMA)
        cuts = [lumas[len(lumas) * k // 4] for k in (1, 2, 3)]
        px = [[(0, 0, 0, 0)] * 64 for _ in range(64)]
        for (x, y), c in layer.items():
            l = luma(c)
            tone = OUTLINE if l < OUTLINE_LUMA else LEVELS[sum(l >= cut for cut in cuts)]
            px[y][x] = tone + (255,)
        base = read_png(f'{src}/crop_{d}.png')[2]
        if FIXES.get((style, d)) == 'forehead':
            fill_forehead(base, px)
        fill_holes(base, px, back_view=d in ('north', 'north-west'))
        fill_enclosed(px)
        # Delik doldurma tutam aralarını yeniden kapatmasın diye en sonda.
        if (style, d) in FRINGES:
            jag_fringe(px, FRINGES[(style, d)])
        images[d] = px
    for east, west in MIRRORS.items():
        images[east] = [list(reversed(row)) for row in images[west]]
    for d, px in images.items():
        write_png(f'{dst}/hair_{style}_{d}.png', 64, 64, px)
    print(style, {d: len(l) for d, l in layers.items()})


if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    for style in sys.argv[3:]:
        export(src, dst, style)
