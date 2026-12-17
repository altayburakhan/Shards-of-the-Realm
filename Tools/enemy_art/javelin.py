# Kertenkele Ciritçinin ciriti (24x5, sağa bakar; oyunda uçuş yönüne döndürülür; SHA-274): bronz uç, sarmaşık sarılı
# tahta sap, arkada yeşil tüy.
# Kullanim: python3 javelin.py <cikti.png>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

T = (0, 0, 0, 0)
O = (20, 16, 14, 255)       # dış çizgi
SHAFT = (138, 98, 58, 255)  # tahta sap
WRAP = (74, 112, 58, 255)   # sarmaşık sargı
TIP = (214, 162, 80, 255)   # bronz uç
TIPD = (150, 104, 48, 255)
FEATH = (96, 156, 82, 255)  # yeşil tüy

ROWS = [
    "OO..................OO..",
    "FFO................OTTO.",
    "OFFSSWSSSSSSSWSSSSSDTTTO",
    "FFO................OTTO.",
    "OO..................OO..",
]
COLORS = {'.': T, 'O': O, 'S': SHAFT, 'W': WRAP, 'T': TIP, 'D': TIPD, 'F': FEATH}


def javelin():
    return 24, 5, [[COLORS[c] for c in row] for row in ROWS]


if __name__ == '__main__':
    write_png(sys.argv[1], *javelin())
