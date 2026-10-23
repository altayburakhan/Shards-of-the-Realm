# Saçın her gövde karesindeki yeri. Takla dışında: o yönün bekleme karesindeki (body_idle_<yön>_0) kafa şablonu karede
# kaydırılarak aranır; en çok pikselin aynı renkte örtüştüğü kayma saçın kaymasıdır. Takla: hair_roll_fit.py (kel kafanın
# biçimi döndürülüp kaydırılarak oturtulur; çaprazlar yan taklayı kullanır, doğu yönleri aynadır).
#   çıktı: Assets/_Project/Data/Characters/hair_anchors.json
#          {kare adı: [saçın yönü, merkez x, merkez y (kare pikseli, y aşağı), açı (derece, saat yönünün tersi)]}
#          ya da null (kafa görünmüyor: saç gizlenir). Saç katmanı 64x64; bekleme karesinde merkezi (43, 32), doğu yönlerinde (41, 32).
# Kullanim: python3 hair_anchors.py <Body klasörü> <çıktı json>
import json, math, os, re, sys
sys.path.insert(0, os.path.dirname(__file__))
from png import read_png

HEAD_ROWS = 30      # şablon: en üst opak satırdan bu kadar satır (kafa)
SEARCH = 14         # en fazla bu kadar piksel kayma aranır
NAME = re.compile(r'body_[a-z]+_((?:north|south)(?:-east|-west)?|east|west)_')


def opaque(px):
    return [(x, y) for y, row in enumerate(px) for x, p in enumerate(row) if p[3] > 0]


def template(px):
    pts = opaque(px)
    top = min(y for _, y in pts)
    return [(x, y, px[y][x][:3]) for x, y in pts if y < top + HEAD_ROWS]


def match(tpl, px, w, h):
    best = (-1.0, 0, 0)
    for dy in range(-SEARCH, SEARCH + 1):
        for dx in range(-SEARCH, SEARCH + 1):
            hit = 0
            for x, y, c in tpl:
                X, Y = x + dx, y + dy
                if 0 <= X < w and 0 <= Y < h and px[Y][X][3] > 0 and px[Y][X][:3] == c:
                    hit += 1
            score = hit / len(tpl)
            if score > best[0] or (score == best[0] and abs(dx) + abs(dy) < abs(best[1]) + abs(best[2])):
                best = (score, dx, dy)
    return best


HAIR_CENTER = (43.0, 32.0)
FRAME = 84
MIRROR = {'south-east': 'south-west', 'east': 'west', 'north-east': 'north-west'}
MIRROR_NAME = {'west': 'east', 'south-west': 'south-east', 'north-west': 'north-east', 'north': 'north', 'south': 'south'}
# Taklada çaprazlar yan taklayı kullanır.
ROLL_SOURCE = {'south': 'south', 'north': 'north', 'south-west': 'south-west', 'west': 'south-west',
               'north-west': 'south-west'}


def roll_anchor(fit, direction):
    import hair_roll_fit as rf
    source, dx, dy, angle, _ = fit
    if angle is None:
        return None
    head = rf.head_mask(rf.read_png(f'{FOLDER}/body_idle_{source}_0.png')[2], rf.HEAD_ROWS)
    cx = sum(x for x, _ in head) / len(head)
    cy = sum(y for _, y in head) / len(head)
    # Saç merkezi kafanın ağırlık merkezi çevresinde döner, sonra kayar (y aşağı, açı saat yönünün tersi).
    a = math.radians(angle)
    ux, uy = HAIR_CENTER[0] - cx, -(HAIR_CENTER[1] - cy)
    rx, ry = ux * math.cos(a) - uy * math.sin(a), ux * math.sin(a) + uy * math.cos(a)
    return [source, round(cx + rx + dx, 2), round(cy - ry + dy, 2), angle]


def main():
    global FOLDER
    import hair_roll_fit as rf
    folder, out = sys.argv[1], sys.argv[2]
    FOLDER = folder
    templates = {}
    result = {}
    fits = {}
    for name in sorted(os.listdir(folder)):
        if not name.endswith('.png'):
            continue
        m = NAME.match(name)
        if not m:
            continue
        direction = m.group(1)
        key = name[:-4]
        if key.startswith('body_roll_'):
            frame = int(key.rsplit('_', 1)[1])
            mirrored = direction in MIRROR
            source_dir = ROLL_SOURCE[MIRROR[direction] if mirrored else direction]
            if (source_dir, frame) not in fits:
                _, _, px = read_png(f'{folder}/body_roll_{source_dir}_{frame}.png')
                fits[(source_dir, frame)] = rf.best_fit(px, rf.SOURCES[(source_dir, frame)])
            anchor = roll_anchor(fits[(source_dir, frame)], source_dir)
            if anchor and mirrored:
                anchor = [MIRROR_NAME[anchor[0]], round(FRAME - anchor[1], 2), anchor[2], -anchor[3]]
            result[key] = anchor
            continue
        if direction not in templates:
            templates[direction] = template(read_png(f'{folder}/body_idle_{direction}_0.png')[2])
        w, h, px = read_png(f'{folder}/{name}')
        score, dx, dy = match(templates[direction], px, w, h)
        # Doğu yönlerinin saç katmanı batının aynası: merkezi FRAME - 43 = 41'de.
        center_x = FRAME - HAIR_CENTER[0] if direction in MIRROR else HAIR_CENTER[0]
        result[key] = [direction, center_x + dx, HAIR_CENTER[1] + dy, 0]
    json.dump(result, open(out, 'w'), indent=0)
    print(len(result), 'kare', sum(v is None for v in result.values()), 'gizli')


if __name__ == '__main__':
    main()
