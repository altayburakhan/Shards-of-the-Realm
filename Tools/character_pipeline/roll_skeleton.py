import sys, json, os; sys.path.insert(0, os.path.dirname(__file__)); import attack_skeleton
# Aşağı ve yukarı takla (4 kare) için PixelLab iskeletleri (animate_with_skeleton_v3). Hazır 'front-flip' şablonu havada
# salto attığı ve karelerde yön değiştirdiği için yukarı/aşağıda takla gibi okunmuyordu. Burada karakter kameraya göre
# yönünü korur: 0 çömelir, 1 öne kapanır (yüz dizlere, başın üstü/arkası görünür), 2 top olur (kollar dizleri sarar),
# 3 yeniden çömelir. Koordinatlar 84x84 gövde karesinde piksel; ayaklar bekleme karesindeki gibi y=68'de.
# Kullanım: roll_skeleton.py <south|north>  -> {"first": [...], "frames": [[...] x4]}
F = attack_skeleton.F
CROUCH = {
  'south': {'NOSE': (43.5, 46), 'RIGHT EYE': (37, 44), 'LEFT EYE': (50, 44), 'RIGHT EAR': (31, 43), 'LEFT EAR': (56, 43),
            'NECK': (43.5, 51), 'RIGHT SHOULDER': (35, 53), 'LEFT SHOULDER': (52, 53),
            'RIGHT ELBOW': (31, 59), 'RIGHT ARM': (34, 64), 'LEFT ELBOW': (56, 59), 'LEFT ARM': (53, 64),
            'RIGHT HIP': (38, 61), 'LEFT HIP': (49, 61), 'RIGHT KNEE': (33, 65), 'LEFT KNEE': (54, 65),
            'RIGHT LEG': (36, 68), 'LEFT LEG': (51, 68)},
  'north': {'NOSE': (43.5, 42), 'RIGHT EYE': (50, 40), 'LEFT EYE': (37, 40), 'RIGHT EAR': (57, 42), 'LEFT EAR': (30, 42),
            'NECK': (43.5, 49), 'RIGHT SHOULDER': (52, 52), 'LEFT SHOULDER': (35, 52),
            'RIGHT ELBOW': (56, 58), 'RIGHT ARM': (53, 63), 'LEFT ELBOW': (31, 58), 'LEFT ARM': (34, 63),
            'RIGHT HIP': (48, 61), 'LEFT HIP': (39, 61), 'RIGHT KNEE': (53, 65), 'LEFT KNEE': (34, 65),
            'RIGHT LEG': (49, 68), 'LEFT LEG': (38, 68)},
}
# Öne kapanma: baş omuzların altına iner (yüz gizli), kalçalar yükselir, dizler başın yanına gelir. Yukarısı aşağının aynası.
TUCK = {
  'south': {'NOSE': (43.5, 60), 'RIGHT EYE': (38, 58), 'LEFT EYE': (49, 58), 'RIGHT EAR': (32, 55), 'LEFT EAR': (55, 55),
            'NECK': (43.5, 52), 'RIGHT SHOULDER': (35, 52), 'LEFT SHOULDER': (52, 52),
            'RIGHT ELBOW': (31, 60), 'RIGHT ARM': (37, 65), 'LEFT ELBOW': (56, 60), 'LEFT ARM': (50, 65),
            'RIGHT HIP': (39, 49), 'LEFT HIP': (48, 49), 'RIGHT KNEE': (35, 59), 'LEFT KNEE': (52, 59),
            'RIGHT LEG': (37, 66), 'LEFT LEG': (50, 66)},
}
# Top: daha da sıkışır; ayaklar yukarı toplanır, kollar dizleri sarar.
BALL = {
  'south': {'NOSE': (43.5, 63), 'RIGHT EYE': (38, 61), 'LEFT EYE': (49, 61), 'RIGHT EAR': (32, 58), 'LEFT EAR': (55, 58),
            'NECK': (43.5, 55), 'RIGHT SHOULDER': (35, 54), 'LEFT SHOULDER': (52, 54),
            'RIGHT ELBOW': (31, 62), 'RIGHT ARM': (39, 66), 'LEFT ELBOW': (56, 62), 'LEFT ARM': (48, 66),
            'RIGHT HIP': (40, 49), 'LEFT HIP': (47, 49), 'RIGHT KNEE': (37, 55), 'LEFT KNEE': (50, 55),
            'RIGHT LEG': (38, 60), 'LEFT LEG': (49, 60)},
}
FACE = ('NOSE', 'RIGHT EYE', 'LEFT EYE')

def mirrored(points):
    # Yukarıda karakter sırtı dönük: aşağı pozunun aynası (sağ uzuvlar ekranın sağında).
    swap = lambda k: k.replace('RIGHT', 'L#').replace('LEFT', 'RIGHT').replace('L#', 'LEFT')
    return {swap(k): (87 - x, y) for k, (x, y) in points.items()}

# Yukarı: kameradan uzaklaşan takla, aşağının aynası; yüz hep gizli, kapanınca dizler ve kollar başın arkasında kalır.
TUCK['north'] = mirrored(TUCK['south'])
BALL['north'] = mirrored(BALL['south'])

def skeleton(points, hidden=(), front=(), behind=()):
    return [{'label': k, 'x': round(x / F, 4), 'y': round(y / F, 4),
             'z_index': 0 if k in hidden else 9 if k in front else 2 if k in behind else 5} for k, (x, y) in points.items()]

def frames(d):
    back = attack_skeleton.POSE[d].get('hidden', ())
    # Aşağıda kapanınca yüz gizlenir, dizler ve kollar başın önündedir; yukarıda zaten sırt dönük.
    tucked = FACE if d == 'south' else back
    limbs = ('RIGHT KNEE', 'LEFT KNEE', 'RIGHT ARM', 'LEFT ARM', 'RIGHT ELBOW', 'LEFT ELBOW')
    front = limbs if d == 'south' else ()
    behind = limbs if d == 'north' else ()
    return [skeleton(CROUCH[d], back), skeleton(TUCK[d], tucked, front, behind), skeleton(BALL[d], tucked, front, behind),
            skeleton(CROUCH[d], back)]

def first(d):
    P = attack_skeleton.POSE[d]
    return skeleton(P['idle'], P.get('hidden', ()))

if __name__ == '__main__':
    d = sys.argv[1]
    json.dump({'first': first(d), 'frames': frames(d)}, sys.stdout, separators=(',', ':'))
