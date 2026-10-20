# Karelerdeki gövdeye bağlı olmayan küçük piksel adacıklarını (toz, kıvılcım kalıntısı) siler.
# Kullanim: python3 despeckle.py <en_az_piksel> <kare.png> [kare.png ...]  (dosyalarin ustune yazar)
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

def islands(w, h, px):
    seen = [[False] * w for _ in range(h)]
    for sy in range(h):
        for sx in range(w):
            if seen[sy][sx] or px[sy][sx][3] == 0:
                continue
            stack, cells = [(sx, sy)], []
            seen[sy][sx] = True
            while stack:
                x, y = stack.pop()
                cells.append((x, y))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[ny][nx][3] > 0:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            yield cells

def despeckle(path, min_size):
    w, h, px = read_png(path)
    removed = 0
    for cells in islands(w, h, px):
        if len(cells) < min_size:
            for x, y in cells:
                px[y][x] = (0, 0, 0, 0)
            removed += len(cells)
    write_png(path, w, h, px)
    return removed

if __name__ == '__main__':
    min_size = int(sys.argv[1])
    for path in sys.argv[2:]:
        print(path, despeckle(path, min_size))
