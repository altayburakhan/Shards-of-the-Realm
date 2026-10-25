import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from png import *
# Doğu yönlerinin saldırı, kalkan ve kalkan vuruşu kareleri: variants/ içindeki batı koordinatlı '~m' kaynaklarının
# aynası (aynalama eli değiştirir; kaynaklar öbür elle çizildiği için doğu yönünde kılıç sağ, kalkan sol elde olur).
# Bekleme ve koşu kareleri eller boş olduğundan doğrudan batı karelerinin aynasıdır (bunlara dokunulmaz).
# Kullanım: mirror_east.py <Body klasörü>
B = sys.argv[1]
# VARIANTS ortam değişkeni başka bir ~m klasörü verir (ör. zırhlı kareler için).
V = os.environ.get('VARIANTS') or os.path.join(os.path.dirname(os.path.abspath(__file__)), 'variants')
EAST = {'west': 'east', 'south-west': 'south-east', 'north-west': 'north-east'}
n = 0
for anim in ('attack', 'block', 'bash'):
    for w, e in EAST.items():
        for i in range(4):
            src = f'{V}/body_{anim}_{w}~m_{i}.png'
            if not os.path.exists(src):
                continue
            width, height, px = read_png(src)
            write_png(f'{B}/body_{anim}_{e}_{i}.png', width, height, [row[::-1] for row in px]); n += 1
print('doğu kareleri:', n)
