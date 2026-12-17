# Diken Sarmaşığının attığı diken (14x5, sağa bakar; oyunda uçuş yönüne döndürülür; SHA-275): kemik rengi sivri uç,
# yeşil sap, arkada küçük yaprak.
# Kullanim: python3 thorn.py <cikti.png>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

T = (0, 0, 0, 0)
O = (18, 22, 14, 255)       # dış çizgi
STEM = (62, 104, 48, 255)   # yeşil sap
STEML = (96, 146, 70, 255)
TIP = (226, 214, 176, 255)  # kemik rengi diken
TIPD = (168, 150, 112, 255)

ROWS = [
    "OO.......OO...",
    "LLOOOOOOODTO..",
    "OLSSSSSSSDTTTO",
    "LLOOOOOOODTO..",
    "OO.......OO...",
]
COLORS = {'.': T, 'O': O, 'S': STEM, 'L': STEML, 'T': TIP, 'D': TIPD}


def thorn():
    return 14, 5, [[COLORS[c] for c in row] for row in ROWS]


if __name__ == '__main__':
    write_png(sys.argv[1], *thorn())
