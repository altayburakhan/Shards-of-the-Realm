# Okçu goblinin oku (16x5, sağa bakar; oyunda uçuş yönüne döndürülür).
# Kullanim: python3 arrow.py <cikti.png>
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import write_png

T = (0, 0, 0, 0)
O = (20, 14, 18, 255)      # dış çizgi
SHAFT = (150, 96, 52, 255) # tahta gövde
TIP = (196, 204, 214, 255) # demir uç
TIPD = (120, 128, 140, 255)
FEATH = (214, 208, 196, 255)

ROWS = [
    "OO...........OO.",
    "FFO.........OTTO",
    "OFFSSSSSSSSSSDTTO"[:16],
    "FFO.........OTTO",
    "OO...........OO.",
]
COLORS = {'.': T, 'O': O, 'S': SHAFT, 'T': TIP, 'D': TIPD, 'F': FEATH}

def arrow():
    return 16, 5, [[COLORS[c] for c in row] for row in ROWS]

if __name__ == '__main__':
    write_png(sys.argv[1], *arrow())
