# Gizli gecit duvarindaki catlak ipucu (16x16, duvar karosunun ustune binen yari saydam katman). Dikkatli bakan gorur:
# kapiyi yukaridan asagi kateden zikzak, iki kol ve dibinde dokulmus taş kirintilari.
# Kullanim: python3 secret_crack.py <cikti.png>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

T = (0, 0, 0, 0)
DARK = (30, 22, 36, 225)     # catlagin kendisi (duvar morundan koyu)
LIGHT = (158, 138, 170, 150) # catlagin isik alan kenari
DUST = (120, 104, 128, 170)  # dibe dokulmus kirintilar

# Zikzak catlak ve iki kol (x, y), y asagi dogru.
CRACK = [(7, 2), (7, 3), (6, 4), (7, 5), (7, 6), (8, 7), (8, 8), (7, 9), (8, 10), (8, 11), (9, 12),
         (5, 5), (4, 6), (4, 7),          # sol kol
         (9, 8), (10, 9), (11, 9)]        # sag kol
EDGE = [(8, 3), (8, 5), (9, 7), (9, 10), (5, 4), (11, 8)]
CRUMBS = [(6, 14), (9, 14), (10, 13), (7, 15)]

def crack():
    px = [[T] * 16 for _ in range(16)]
    for x, y in EDGE:
        px[y][x] = LIGHT
    for x, y in CRUMBS:
        px[y][x] = DUST
    for x, y in CRACK:
        px[y][x] = DARK
    return 16, 16, px

if __name__ == '__main__':
    write_png(sys.argv[1], *crack())
