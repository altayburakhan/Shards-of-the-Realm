# Duvar mesalesi (5 kare alev animasyonu), saydam arka plan: tugla yuzun iki sirasinin (32x64) ustune biner.
# Demir duvar plakasi ve kelepce, tahta sap, ucunda demir kase ve titreyen alev (kare kare boyu ve salinimi degisir), arada kivilcim.
# Kullanim: python3 wall_torch.py <cikti klasoru>   -> torch_0.png .. torch_4.png
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import write_png

W, H = 32, 64
FRAMES = 5
CLEAR = (0, 0, 0, 0)
IRON_DARK = (22, 22, 26, 255)
IRON = (52, 52, 60, 255)
IRON_LIGHT = (86, 86, 96, 255)
WOOD_DARK = (58, 36, 22, 255)
WOOD = (92, 58, 32, 255)
WOOD_LIGHT = (124, 82, 46, 255)
CHAR = (34, 24, 20, 255)          # yanmis sap ucu
FLAME = [(150, 34, 18, 255), (224, 86, 24, 255), (252, 160, 40, 255), (255, 222, 110, 255), (255, 250, 214, 255)]
CX = 16                           # sapin ortasi
STICK_TOP, STICK_BOTTOM = 34, 49  # sap (y asagi dogru)
PLATE_TOP, PLATE_BOTTOM = 40, 51
CLAMP = 43                        # kelepcenin ust satiri


def frame(index):
    rnd = random.Random(100 + index)
    px = [[CLEAR] * W for _ in range(H)]

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            px[y][x] = c

    # Duvar plakasi (sapin arkasinda) ve iki civi.
    for y in range(PLATE_TOP, PLATE_BOTTOM):
        for x in range(CX - 4, CX + 4):
            edge = x in (CX - 4, CX + 3) or y in (PLATE_TOP, PLATE_BOTTOM - 1)
            put(x, y, IRON_DARK if edge else IRON)
    put(CX - 3, PLATE_TOP + 1, IRON_LIGHT)
    put(CX - 2, PLATE_TOP + 2, IRON_LIGHT)
    put(CX + 2, PLATE_BOTTOM - 3, IRON_LIGHT)
    # Tahta sap (alttan uste hafif genisler), sol yani aydinlik.
    for y in range(STICK_TOP, STICK_BOTTOM):
        half = 1 if y > STICK_TOP + 9 else 2
        for x in range(CX - half, CX + half + 1):
            c = WOOD_LIGHT if x == CX - half else WOOD_DARK if x == CX + half else WOOD
            put(x, y, c)
        put(CX - half - 1, y, IRON_DARK)
        put(CX + half + 1, y, IRON_DARK)
    for x in range(CX - 2, CX + 3):
        put(x, STICK_TOP, CHAR)
    # Sapin ucunda alevi tutan demir kase.
    for i, y in enumerate(range(STICK_TOP, STICK_TOP + 4)):
        half = 4 - i // 2
        for x in range(CX - half, CX + half + 1):
            edge = x in (CX - half, CX + half) or y == STICK_TOP + 3
            put(x, y, IRON_DARK if edge else (IRON_LIGHT if x < CX - 1 else IRON))
    # Kelepce: plakanin ustunde sapi saran demir halka.
    for x in range(CX - 3, CX + 4):
        put(x, CLAMP, IRON_DARK)
        put(x, CLAMP + 1, IRON_LIGHT if x < CX else IRON)
        put(x, CLAMP + 2, IRON_DARK)

    # Alev: tabandan yukari daralan damla; her kare boyu ve salinimi farkli.
    height = 18 + (2, 0, 3, 1, -1)[index]
    sway = (0.0, 0.8, -0.6, 0.4, -1.0)[index]
    base = STICK_TOP
    for y in range(base - height, base + 1):
        t = (base - y) / height                     # 0 taban, 1 uc
        width = 6.0 * math.sin(math.pi * min(1.0, 0.15 + t * 0.95)) * (1 - 0.35 * t)
        center = CX + 0.5 + sway * t * t * 3
        for x in range(W):
            d = abs(x + 0.5 - center) / max(0.6, width)
            if d > 1:
                continue
            level = 4 - int(d * 3.2 + t * 2.2)
            if rnd.random() < 0.12:
                level -= 1
            put(x, y, FLAME[max(0, min(4, level))])
    # Kivilcimlar.
    for _ in range(2):
        if rnd.random() < 0.7:
            put(CX + rnd.randint(-3, 3), base - height - rnd.randint(1, 5), FLAME[3])
    return px


def main(out):
    os.makedirs(out, exist_ok=True)
    for i in range(FRAMES):
        write_png(os.path.join(out, f'torch_{i}.png'), W, H, frame(i))


if __name__ == '__main__':
    main(sys.argv[1])
