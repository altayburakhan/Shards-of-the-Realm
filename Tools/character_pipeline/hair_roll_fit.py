# Takla karelerinde saçın yeri: bekleme karesindeki kel kafanın biçimi (ten bölgesi) döndürülüp kaydırılarak takla
# karesindeki kafanın üstüne oturtulur; en iyi örtüşen (IoU) kaynak yön, açı ve kayma saça uygulanır.
# Kaynak yönler: önden çömelmede ön, top olunca arka (yukarıdan kafanın arkası görünür), yan taklada yan, yukarıda arka.
#   çıktı: {kare adı: [kaynak yön, dx, dy, açı(derece, saat yönünün tersi), skor]}; doğu kareleri yan karelerin aynası
#   (Unity'de x ve açı ters çevrilir). Örtüşme zayıfsa (kafa görünmüyor) açı yerine null yazılır: saç gizlenir.
# Kullanim: python3 hair_roll_fit.py <Body klasörü> <çıktı json>
import json, math, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from png import read_png
from roll_hair_masks import SKIN, components

HEAD_ROWS = 30
ANGLES = range(-180, 180, 15)
SEARCH = 40
MIN_SCORE = 0.35
# Karede yüz görünüyorsa ön/yan saç (arka saç yüzü örter), top olunca kafanın arkası: arka saç.
SOURCES = {('south', 0): ['south'], ('south', 1): ['north'], ('south', 2): ['north'], ('south', 3): ['south'],
           ('south-west', 0): ['west', 'south-west'], ('south-west', 1): ['west', 'south-west'],
           ('south-west', 2): ['north-west', 'north'], ('south-west', 3): ['west', 'south-west'],
           ('north', 0): ['north'], ('north', 1): ['north'], ('north', 2): ['north'], ('north', 3): ['north']}


def head_mask(px, limit_rows=None):
    h, w = len(px), len(px[0])
    skin = {(x, y) for y in range(h) for x in range(w) if px[y][x][3] and px[y][x][:3] in SKIN}
    head = max(components(skin), key=len)
    if limit_rows:
        top = min(y for _, y in head)
        head = [(x, y) for x, y in head if y < top + limit_rows]
    return set(head)


def rotate(points, angle, cx, cy):
    a = math.radians(angle)
    c, s = math.cos(a), math.sin(a)
    out = set()
    for x, y in points:
        # y aşağı: ekranda saat yönünün tersine dönsün diye y'yi ters çevirip döndür.
        dx, dy = x - cx, -(y - cy)
        rx, ry = dx * c - dy * s, dx * s + dy * c
        out.add((round(cx + rx), round(cy - ry)))
    return out


def fit(template, target, cx, cy):
    best = (0.0, 0, 0, 0)
    tx = sum(x for x, _ in target) / len(target)
    ty = sum(y for _, y in target) / len(target)
    for angle in ANGLES:
        rotated = rotate(template, angle, cx, cy)
        rx = sum(x for x, _ in rotated) / len(rotated)
        ry = sum(y for _, y in rotated) / len(rotated)
        # Ağırlık merkezlerini hizalayıp çevresinde ara.
        base_dx, base_dy = round(tx - rx), round(ty - ry)
        for ddx in range(-4, 5):
            for ddy in range(-4, 5):
                dx, dy = base_dx + ddx, base_dy + ddy
                if abs(dx) > SEARCH or abs(dy) > SEARCH:
                    continue
                moved = {(x + dx, y + dy) for x, y in rotated}
                inter = len(moved & target)
                score = inter / len(moved | target)
                if score > best[0]:
                    best = (score, dx, dy, angle)
    return best


BODY = 'Assets/_Project/Art/Characters/Body'
_templates = {}


def best_fit(px, sources, body=None):
    """[kaynak yön, dx, dy, açı ya da None, skor]: takla karesine en iyi oturan kel kafa dönüşümü."""
    body = body or BODY
    target = head_mask(px)
    best = None
    for source in sources:
        if source not in _templates:
            _templates[source] = head_mask(read_png(f'{body}/body_idle_{source}_0.png')[2], HEAD_ROWS)
        # Dönme merkezi: kaynak kafanın ağırlık merkezi.
        t = _templates[source]
        cx = sum(x for x, _ in t) / len(t)
        cy = sum(y for _, y in t) / len(t)
        score, dx, dy, angle = fit(t, target, cx, cy)
        if best is None or score > best[4]:
            best = [source, dx, dy, angle, round(score, 3)]
    if best[4] < MIN_SCORE:
        best[3] = None
    return best


def main():
    global BODY
    BODY, out = sys.argv[1], sys.argv[2]
    result = {}
    for (direction, frame), sources in SOURCES.items():
        _, _, px = read_png(f'{BODY}/body_roll_{direction}_{frame}.png')
        result[f'body_roll_{direction}_{frame}'] = best = best_fit(px, sources)
        print(direction, frame, best)
    json.dump(result, open(out, 'w'), indent=0)


if __name__ == '__main__':
    main()
