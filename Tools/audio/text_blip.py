# Hikaye yazisinin "piksel yazi" sesi: kisa 8-bit kare dalga bipleri (her harfte biri, perde hafif degisir).
# Kullanim: python3 text_blip.py <cikis_klasoru>   -> storytype_1..4.wav (22050 Hz, mono, 16 bit)
import math, os, struct, sys, wave

RATE = 22050

def blip(path, freq, seconds=0.035, duty=0.5, volume=0.35):
    n = int(RATE * seconds)
    frames = bytearray()
    for i in range(n):
        t = i / RATE
        phase = (t * freq) % 1.0
        sample = 1.0 if phase < duty else -1.0
        # Hizli atak, ussel sonme: tik degil yumusak bip.
        env = min(1.0, i / (RATE * 0.002)) * math.exp(-t / (seconds * 0.45))
        frames += struct.pack('<h', int(sample * env * volume * 32767))
    with wave.open(path, 'wb') as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(bytes(frames))

if __name__ == '__main__':
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    for i, (freq, duty) in enumerate(((523.25, 0.5), (587.33, 0.5), (659.25, 0.25), (493.88, 0.25)), 1):
        blip(os.path.join(folder, f'storytype_{i}.wav'), freq, duty=duty)
    print('ok')
