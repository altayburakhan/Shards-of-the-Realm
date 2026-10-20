# Gizli gecit duvarindaki cok hafif catlak ipucu (16x16, duvar karosunun ustune binen yari saydam katman).
# Kullanim: python3 secret_crack.py <cikti.png>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

T = (0, 0, 0, 0)
DARK = (42, 34, 48, 150)    # catlagin kendisi (duvar morundan koyu, yari saydam)
LIGHT = (140, 122, 153, 90)  # catlagin isik alan kenari, zar zor secilir

# Zikzak catlak ve kucuk bir kol (x, y), y asagi dogru.
CRACK = [(6, 5), (7, 6), (7, 7), (8, 8), (8, 9), (7, 10), (8, 11), (9, 9), (10, 10)]
EDGE = [(8, 6), (9, 8), (8, 10)]

def crack():
    px = [[T] * 16 for _ in range(16)]
    for x, y in EDGE:
        px[y][x] = LIGHT
    for x, y in CRACK:
        px[y][x] = DARK
    return 16, 16, px

if __name__ == '__main__':
    write_png(sys.argv[1], *crack())
